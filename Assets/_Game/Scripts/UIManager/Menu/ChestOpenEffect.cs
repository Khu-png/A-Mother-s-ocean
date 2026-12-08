using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Opening one chest or several, the same way: they shake and burst together and the rewards
// rain down; skin chests stay behind and open together; then everything won waits on screen
// for Collect. A tap skips to that. Runs on unscaled time.
public sealed class ChestOpenEffect : MonoBehaviour
{
    private const float DIM_SECONDS = 0.3f;
    private const float COLLECT_DELAY = 0.35f;
    private const float TENSION_AFTER_OPEN = 0.75f;
    private const float TICK_SECONDS = 0.14f;
    // The recording peaks about this long after it starts, so it starts this early.
    private const float OPEN_SOUND_LEAD = 0.08f;

    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Button skipButton;
    [SerializeField] private Button collectButton;
    [SerializeField] private TMP_Text title;
    [SerializeField] private Color titleColor = Color.white;
    [SerializeField] private Color specialColor = new Color(1f, 0.86f, 0.35f, 1f);
    [SerializeField] private Image flash;
    [SerializeField] private ChestRowView row;
    [SerializeField] private ChestRewardRain rain;
    [SerializeField] private ChestSkinShowcase showcase;
    [SerializeField] private ChestSkinCards cards;
    private ChestHaul haul;
    private ChestOpenTimeline timeline;
    private float elapsed;
    private float previous;
    private int lastTick;

    public bool IsPlaying { get; private set; }

    void OnEnable()
    {
        skipButton.onClick.AddListener(Skip);
        collectButton.onClick.AddListener(Collect);
    }

    void OnDisable()
    {
        skipButton.onClick.RemoveListener(Skip);
        collectButton.onClick.RemoveListener(Collect);
        IsPlaying = false;
    }

    void Update()
    {
        if (!IsPlaying) return;
        previous = elapsed;
        elapsed += Time.unscaledDeltaTime;
        Apply();
        PlaySounds();
    }

    // The rewards are already kept; this only shows them.
    public void Play(ChestHaul chestHaul, MenuCatalog catalog)
    {
        haul = chestHaul;
        timeline = new ChestOpenTimeline(haul.OrdinaryCount, haul.SkinCount);
        elapsed = 0f;
        previous = 0f;
        lastTick = -1;
        IsPlaying = true;
        gameObject.SetActive(true);
        row.Show(haul);
        rain.Show(haul, catalog);
        showcase.Show(haul, catalog);
        cards.Show(haul, catalog);
        Apply();
    }

    // Jumps to the summary; no sound is owed for what was skipped.
    private void Skip()
    {
        elapsed = Mathf.Max(elapsed, timeline.Summary);
        previous = elapsed;
    }

    private void Collect()
    {
        SoundManager.Ins.PlayButtonSound();
        IsPlaying = false;
        gameObject.SetActive(false);
    }

    private void Apply()
    {
        bool summary = elapsed >= timeline.Summary;
        bool revealed = timeline.HasSkins && elapsed >= timeline.Reveal;
        rootGroup.alpha = Mathf.Clamp01(elapsed / DIM_SECONDS);
        ApplyTitle(revealed, summary);
        row.gameObject.SetActive(!revealed && !summary);
        row.Animate(elapsed, timeline);
        rain.gameObject.SetActive(!revealed || summary);
        if (rain.Animate(elapsed, elapsed - timeline.Summary) && !summary) PlayPop();
        showcase.gameObject.SetActive(revealed && !summary);
        showcase.Animate(elapsed - timeline.Reveal);
        cards.gameObject.SetActive(summary);
        cards.Animate(elapsed - timeline.Summary);
        collectButton.gameObject.SetActive(elapsed >= timeline.Summary + COLLECT_DELAY);
        ApplyFlash(revealed, summary);
    }

    private void ApplyTitle(bool revealed, bool summary)
    {
        float tension = timeline.HasOrdinary ? ChestOpenTimeline.OPEN + TENSION_AFTER_OPEN : timeline.MoveStart;
        bool special = !summary && timeline.HasSkins && elapsed >= tension;
        title.color = special ? specialColor : titleColor;
        if (summary) title.text = "YOU GOT";
        else if (revealed) title.text = haul.SkinCount == 1 ? "NEW SKIN!" : $"{haul.SkinCount} NEW SKINS!";
        else if (special) title.text = "SOMETHING SPECIAL...";
        else title.text = haul.ChestCount == 1 ? "OPENING 1 CHEST" : $"OPENING {haul.ChestCount} CHESTS";
    }

    private void ApplyFlash(bool revealed, bool summary)
    {
        float alpha = 0f;
        float sinceOpen = elapsed - ChestOpenTimeline.OPEN;
        if (!summary && revealed) alpha = Mathf.Exp(-4f * (elapsed - timeline.Reveal));
        else if (!summary && timeline.HasOrdinary && sinceOpen >= 0f) alpha = 0.8f * Mathf.Exp(-9f * sinceOpen);
        flash.color = new Color(1f, 1f, 1f, alpha);
    }

    private void PlaySounds()
    {
        if (elapsed >= timeline.Summary) return;
        if (timeline.HasOrdinary && Passed(ChestOpenTimeline.OPEN - OPEN_SOUND_LEAD)) PlayOpen(1f);
        if (timeline.HasSkins && Passed(timeline.Reveal - OPEN_SOUND_LEAD)) PlayOpen(0.9f);
        Tick(ChestOpenTimeline.SHAKE_START, ChestOpenTimeline.OPEN);
        if (timeline.HasSkins) Tick(timeline.MoveEnd, timeline.Reveal);
    }

    private bool Passed(float moment) => previous < moment && elapsed >= moment;

    // A tick for every beat of a shake, climbing in pitch as it gets wilder.
    private void Tick(float from, float to)
    {
        if (elapsed < from || elapsed >= to) return;
        int tick = Mathf.FloorToInt(elapsed / TICK_SECONDS);
        if (tick <= lastTick) return;
        lastTick = tick;
        float wild = Mathf.InverseLerp(from, to, elapsed);
        SoundManager.Ins.PlaySound(GameConstants.BUTTON_SOUND, 0.8f + 0.8f * wild, 0.5f);
    }

    private static void PlayOpen(float pitch)
    {
        SoundManager.Ins.PlaySound(GameConstants.CHEST_OPEN_SOUND, pitch, 1f);
    }

    private static void PlayPop()
    {
        SoundManager.Ins.PlaySound(GameConstants.REWARD_POP_SOUND, 1f, 1f);
    }
}
