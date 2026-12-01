using System;
using AssetKits.ParticleImage;
using UnityEngine;

// The celebration on the all-levels-complete screen: its parts pop in one after another, the
// babies swim in from the sides, and confetti bursts with firework bangs. Unscaled time.
public sealed class AllClearShow : MonoBehaviour
{
    [Serializable]
    private struct Entrance
    {
        public RectTransform target;
        public float delay;
        public float seconds;
    }

    [SerializeField] private Entrance[] entrances;
    [Header("Drifting")]
    [SerializeField] private RectTransform mother;
    [SerializeField] private RectTransform[] babies;
    // 1 for a baby swimming in from the left, -1 from the right.
    [SerializeField] private float[] babySides = { 1f, -1f, -1f };
    [SerializeField, Min(0f)] private float babyDistance = 260f;
    [SerializeField, Min(0.01f)] private float babySeconds = 0.7f;
    [SerializeField, Min(0f)] private float bobPixels = 18f;
    [Header("Fireworks")]
    [SerializeField] private ParticleImage[] confetti;
    [SerializeField] private float[] bangTimes = { 0.35f, 0.65f, 0.95f, 1.3f, 1.85f, 2.4f };
    [SerializeField] private float[] bangPitches = { 1f, 1.04f, 0.96f, 1.07f, 0.93f, 1.02f };
    [SerializeField, Min(0f)] private float soundLead = 0.05f;
    [SerializeField, Range(0f, 1f)] private float bangVolume = 0.5f;
    private Vector2 motherHome;
    private Vector2[] babyHomes;
    private float elapsed;

    void Awake()
    {
        motherHome = mother.anchoredPosition;
        babyHomes = new Vector2[babies.Length];
        for (int i = 0; i < babies.Length; i++) babyHomes[i] = babies[i].anchoredPosition;
    }

    // Starts the celebration from the first beat.
    public void Play()
    {
        elapsed = 0f;
        foreach (ParticleImage effect in confetti) effect.Stop(true);
        SoundManager.Ins.PlaySound(GameConstants.WIN_SOUND);
        foreach (Entrance entrance in entrances) entrance.target.localScale = Vector3.zero;
        Drift();
    }

    void Update()
    {
        float before = elapsed;
        elapsed += Time.unscaledDeltaTime;
        foreach (Entrance entrance in entrances) PopIn(entrance, before);
        Drift();
        for (int i = 0; i < bangTimes.Length; i++) PlayDue(i, before);
    }

    // A part is left alone once it has arrived, so the button's press feedback owns its scale.
    private void PopIn(Entrance entrance, float before)
    {
        if (before > entrance.delay + entrance.seconds) return;
        float progress = Mathf.Clamp01((elapsed - entrance.delay) / entrance.seconds);
        float scale = progress <= 0f ? 0f : EaseOutBack(progress);
        entrance.target.localScale = Vector3.one * scale;
    }

    private void Drift()
    {
        mother.anchoredPosition = motherHome + Vector2.up * (Mathf.Sin(elapsed * 1.8f) * 10f);
        for (int i = 0; i < babies.Length; i++)
        {
            float progress = Mathf.Clamp01((elapsed - 0.5f - i * 0.18f) / babySeconds);
            float sway = Mathf.Sin(elapsed * 1.3f + i) * 14f;
            float away = -babySides[i] * babyDistance * (1f - progress);
            float bob = Mathf.Sin(elapsed * 2f + i * 2f) * bobPixels;
            babies[i].anchoredPosition = babyHomes[i] + new Vector2(away + sway, bob);
            babies[i].localScale = new Vector3(babySides[i], 1f, 1f) * Mathf.Min(1f, progress * 2f);
        }
    }

    private void PlayDue(int bang, float before)
    {
        float sound = bangTimes[bang] - soundLead;
        if (before < sound && elapsed >= sound)
            SoundManager.Ins.PlaySound(GameConstants.FIREWORK_SOUND,
                bangPitches[bang % bangPitches.Length], bangVolume);
        if (before < bangTimes[bang] && elapsed >= bangTimes[bang])
            confetti[bang % confetti.Length].Play();
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
