using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Collected coins leap from the babies and arc up into the coin bar, which counts up as they
// land. The coins are already in the wallet; this only shows it. Runs on unscaled time.
public sealed class TankCoinFlight : MonoBehaviour
{
    [SerializeField] private Image[] coins;
    [SerializeField, Min(0.1f)] private float flightSeconds = 0.7f;
    [SerializeField, Min(0f)] private float gapSeconds = 0.055f;
    [SerializeField] private Vector2 arc = new Vector2(180f, 180f);
    private const int COINS_PER_FISH = 3;
    private const int MIN_COINS = 8;
    private Vector3[] starts;
    private Vector3[] controls;
    private RectTransform target;
    private Action<int> showWallet;
    private int count;
    private int landed;
    private int walletBefore;
    private int amount;
    private float elapsed;

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        starts = new Vector3[coins.Length];
        controls = new Vector3[coins.Length];
        for (int i = 0; i < coins.Length; i++) coins[i].gameObject.SetActive(false);
    }

    // Leaving the page mid-flight shows the final wallet at once.
    void OnDisable()
    {
        if (IsPlaying) Finish();
    }

    public void Play(List<Vector3> sources, RectTransform coinTarget, int collected,
        int walletStart, Action<int> wallet)
    {
        target = coinTarget;
        showWallet = wallet;
        amount = collected;
        walletBefore = walletStart;
        count = Mathf.Min(Mathf.Clamp(sources.Count * COINS_PER_FISH, MIN_COINS, coins.Length), collected);
        landed = 0;
        elapsed = 0f;
        IsPlaying = true;
        showWallet(walletBefore);
        for (int i = 0; i < count; i++)
        {
            starts[i] = sources[i % sources.Count];
            Vector3 scatter = new Vector3(UnityEngine.Random.Range(-arc.x, arc.x), arc.y, 0f);
            controls[i] = Vector3.Lerp(starts[i], target.position, 0.4f) + transform.TransformVector(scatter);
        }
    }

    void Update()
    {
        if (!IsPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        for (int i = landed; i < count; i++) Move(i);
        while (landed < count && elapsed >= LandTime(landed)) Land();
        if (landed >= count) Finish();
    }

    private float LandTime(int index) => index * gapSeconds + flightSeconds;

    private void Move(int index)
    {
        float progress = Mathf.Clamp01((elapsed - index * gapSeconds) / flightSeconds);
        Image coin = coins[index];
        coin.gameObject.SetActive(progress > 0f && progress < 1f);
        float eased = progress * progress * (3f - 2f * progress);
        Vector3 a = Vector3.Lerp(starts[index], controls[index], eased);
        Vector3 b = Vector3.Lerp(controls[index], target.position, eased);
        coin.rectTransform.position = Vector3.Lerp(a, b, eased);
        float swell = progress < 0.5f
            ? Mathf.Lerp(0.4f, 1.15f, progress * 2f)
            : Mathf.Lerp(1.15f, 0.7f, progress * 2f - 1f);
        coin.rectTransform.localScale = Vector3.one * swell;
    }

    private void Land()
    {
        coins[landed].gameObject.SetActive(false);
        landed++;
        showWallet(walletBefore + Mathf.RoundToInt(amount * (landed / (float)count)));
        SoundManager.Ins.PlaySound(GameConstants.COIN_SOUND, 1f + 0.02f * landed, 0.6f);
    }

    private void Finish()
    {
        IsPlaying = false;
        for (int i = 0; i < coins.Length; i++) coins[i].gameObject.SetActive(false);
        showWallet(walletBefore + amount);
    }
}
