using System.Collections;
using AssetKits.ParticleImage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Win : UICanvas
{
    [SerializeField] private Animator sequenceAnimator;
    [SerializeField] private Button claimButton;
    [SerializeField] private TMP_Text rewardText;
    [SerializeField] private TMP_Text claimText;
    [SerializeField] private TMP_Text walletText;
    [SerializeField] private ParticleImage[] confettiEffects;
    [SerializeField] private ChestReceiveEffect chestReceive;
    [Header("Payout")]
    // Every coin of the reward makes one tick and takes one off the number, from the moment
    // Claim is pressed; the flying coins carry them to the wallet, which goes up as they land.
    [SerializeField, Min(1)] private int maxFlyingCoins = 32;
    // The tick steps up the scale once every this many coins.
    [SerializeField, Min(1)] private int coinsPerTier = 10;
    [SerializeField, Min(0.1f)] private float maxCountSeconds = 2f;
    [SerializeField, Min(0.005f)] private float minTickInterval = 0.02f;
    [SerializeField, Min(0.005f)] private float maxTickInterval = 0.06f;
    [SerializeField, Range(0f, 1f)] private float coinTickVolume = 0.6f;
    [SerializeField, Range(0f, 0.6f)] private float walletPunchSize = 0.25f;
    [SerializeField, Min(0.1f)] private float walletPunchSpeed = 5f;
    // The claim animation holds here (as a share of its length) until the last coin has
    // landed, so the screen never fades out while coins are still being paid.
    [SerializeField, Range(0.1f, 1f)] private float holdNormalizedTime = 0.8f;
    [SerializeField] private WinCoinStream coinStream = new WinCoinStream();
    [Header("Firework Sync")]
    // Attack time of each bang in Win.mp3; the confetti bursts fire on these beats.
    [SerializeField] private float[] fireworkTimes = { 0.19f, 0.44f, 0.69f, 0.94f, 1.45f, 1.9f };
    // The recorded bang is heard this long after its clip starts.
    [SerializeField, Min(0f)] private float fireworkSoundLead = 0.05f;
    [SerializeField, Range(0f, 1f)] private float fireworkVolume = 0.5f;
    // Slightly different pitches, one per bang, so they do not sound copied.
    [SerializeField] private float[] fireworkPitches = { 1f, 1.04f, 0.96f, 1.07f, 0.93f, 1.02f };
    private static readonly int INTRO_STATE = Animator.StringToHash("Intro");
    private static readonly int CLAIM_STATE = Animator.StringToHash("Claim");
    private bool readyToClaim;
    private bool claimed;
    private Coroutine sequence;
    private Coroutine fireworks;
    private int claimStartingCoins;
    private int claimReward;
    private int claimCoinCount;
    private int claimTicked;
    private int claimLanded;
    private int pendingTicks;
    private float tickClock;
    private float tickInterval;
    private float walletPunch;

    void LateUpdate()
    {
        coinStream.Advance(Time.unscaledDeltaTime);
        if (walletPunch <= 0f) return;
        walletPunch = Mathf.MoveTowards(walletPunch, 0f, Time.unscaledDeltaTime * walletPunchSpeed);
        walletText.transform.localScale = Vector3.one * (1f + walletPunchSize * walletPunch);
    }

    void OnDisable()
    {
        coinStream.Reset();
        if (sequence != null) StopCoroutine(sequence);
        if (fireworks != null) StopCoroutine(fireworks);
        sequence = null;
        fireworks = null;
        readyToClaim = false;
    }

    public override void Open()
    {
        base.Open();
        if (sequence != null) StopCoroutine(sequence);
        claimed = false;
        readyToClaim = false;
        foreach (ParticleImage confettiEffect in confettiEffects) confettiEffect.Stop(true);
        claimButton.interactable = false;
        int reward = LevelManager.Ins.PendingWinCoins;
        rewardText.text = $"+{reward}";
        claimText.text = reward > 0 ? $"CLAIM {reward}" : "CONTINUE";
        walletText.text = MenuPlayerProgress.Coins.ToString();
        sequenceAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        sequenceAnimator.speed = 1f;
        coinStream.Reset();
        sequence = StartCoroutine(ShowReward());
        fireworks = StartCoroutine(PlayFireworks());
    }

    // The sound starts with the screen, so each confetti burst is timed to a bang in it.
    private IEnumerator PlayFireworks()
    {
        SoundManager.Ins.PlaySound(GameConstants.WIN_SOUND);
        float started = Time.unscaledTime;
        for (int bang = 0; bang < fireworkTimes.Length; bang++)
        {
            float burst = started + fireworkTimes[bang];
            while (Time.unscaledTime < burst - fireworkSoundLead) yield return null;
            PlayBang(bang);
            while (Time.unscaledTime < burst) yield return null;
            confettiEffects[bang % confettiEffects.Length].Play();
        }
        fireworks = null;
    }

    private void PlayBang(int bang)
    {
        float pitch = fireworkPitches[bang % fireworkPitches.Length];
        SoundManager.Ins.PlaySound(GameConstants.FIREWORK_SOUND, pitch, fireworkVolume);
    }

    private IEnumerator ShowReward()
    {
        sequenceAnimator.Play(INTRO_STATE, 0, 0f);
        sequenceAnimator.Update(0f);
        do { yield return null; }
        while (sequenceAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f);
        if (LevelManager.Ins.PendingWinChest) yield return PlayChestReceive();
        readyToClaim = true;
        claimButton.interactable = true;
        sequence = null;
    }

    public void OnClickNext()
    {
        if (!readyToClaim || claimed) return;
        claimed = true;
        claimButton.interactable = false;
        SoundManager.Ins.PlayButtonSound();
        int startingCoins = MenuPlayerProgress.Coins;
        LevelManager.Ins.ClaimWinReward();
        claimText.text = "CLAIMED!";
        sequence = StartCoroutine(ShowClaim(startingCoins, MenuPlayerProgress.Coins));
    }

    private IEnumerator ShowClaim(int startingCoins, int finalCoins)
    {
        claimStartingCoins = startingCoins;
        claimReward = finalCoins - startingCoins;
        claimTicked = 0;
        claimLanded = 0;
        pendingTicks = 0;
        tickClock = 0f;
        sequenceAnimator.Play(CLAIM_STATE, 0, 0f);
        sequenceAnimator.Update(0f);
        BeginPayout();
        while (IsPaying() || sequenceAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            TickCoins(Time.unscaledDeltaTime);
            bool atHold = sequenceAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime >= holdNormalizedTime;
            sequenceAnimator.speed = IsPaying() && atHold ? 0f : 1f;
            yield return null;
        }
        sequenceAnimator.speed = 1f;
        sequence = null;
        LevelManager.Ins.ContinueAfterWin();
    }

    // A chest dropped by this win lands over the finished win screen like an introduction;
    // Claim stays locked until it has faded.
    private IEnumerator PlayChestReceive()
    {
        chestReceive.Play();
        while (chestReceive.IsPlaying) yield return null;
    }

    // Enough flying coins to carry the reward at the tick pace; each carries an equal share.
    private void BeginPayout()
    {
        if (claimReward <= 0) return;
        tickInterval = Mathf.Clamp(maxCountSeconds / claimReward, minTickInterval, maxTickInterval);
        int wanted = Mathf.CeilToInt(claimReward * tickInterval / coinStream.LaunchGap);
        claimCoinCount = Mathf.Clamp(wanted, 1, Mathf.Min(claimReward, maxFlyingCoins));
        coinStream.Begin(claimCoinCount, LaunchCoin, LandCoin);
    }

    private bool IsPaying()
    {
        return coinStream.IsFlying || pendingTicks > 0;
    }

    // A coin leaves the reward: the ticks it carries are queued, to come one coin at a time.
    private void LaunchCoin(int coinNumber)
    {
        pendingTicks += CoinShare(coinNumber);
    }

    // One tick per coin: the number goes down by one and the tone follows the coins paid, so
    // it climbs once every coinsPerTier coins. The first tick comes as Claim is pressed.
    private void TickCoins(float deltaTime)
    {
        tickClock -= deltaTime;
        while (pendingTicks > 0 && tickClock <= 0f)
        {
            SoundManager.Ins.PlaySound(GameConstants.COIN_SOUND,
                CoinBeatSound.Pitch(claimTicked / coinsPerTier), coinTickVolume);
            claimTicked++;
            pendingTicks--;
            tickClock += tickInterval;
            rewardText.text = $"+{claimReward - claimTicked}";
        }
        if (pendingTicks == 0) tickClock = Mathf.Max(tickClock, 0f);
    }

    // The coin reaches the wallet: the wallet goes up by its share and gives a little bump.
    private void LandCoin(int coinNumber)
    {
        claimLanded += CoinShare(coinNumber);
        walletText.text = (claimStartingCoins + claimLanded).ToString();
        walletPunch = 1f;
    }

    private int CoinShare(int coinNumber)
    {
        return claimReward / claimCoinCount + (coinNumber < claimReward % claimCoinCount ? 1 : 0);
    }

    public void OnClickReplay()
    {
        if (claimed) return;
        SoundManager.Ins.PlayButtonSound();
        LevelManager.Ins.OnReplay();
    }
}
