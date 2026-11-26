using UnityEngine;
using UnityEngine.UI;

// "You found a chest!": the screen dims, a golden halo turns up behind the chest, the chest
// drops in, squashes on landing and bounces, sparkles burst out and the label pops. After a
// short hold everything fades away together under one master alpha.
// Runs on unscaled time so it also works while the game is paused.
public sealed class ChestReceiveEffect : MonoBehaviour
{
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image dim;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.7f;
    [SerializeField] private RectTransform halo;
    [SerializeField] private RectTransform chest;
    [SerializeField] private RectTransform label;
    [SerializeField] private Image[] sparkles;
    [SerializeField, Min(0f)] private float dropHeight = 900f;
    [SerializeField, Min(0f)] private float bounceHeight = 70f;
    [SerializeField, Min(0f)] private float sparkleDistance = 380f;
    [SerializeField, Min(0.01f)] private float dimSeconds = 0.25f;
    [SerializeField, Min(0.01f)] private float dropSeconds = 0.5f;
    [SerializeField, Min(0f)] private float holdSeconds = 1.7f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.5f;
    private float elapsed;
    private bool landed;

    public bool IsPlaying { get; private set; }

    private float Landing => dimSeconds + dropSeconds;
    private float FadeStart => Landing + holdSeconds;

    void Update()
    {
        if (!IsPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        Apply(elapsed);
        if (elapsed >= FadeStart + fadeSeconds) Stop();
    }

    void OnDisable()
    {
        Stop();
    }

    public void Play()
    {
        elapsed = 0f;
        landed = false;
        IsPlaying = true;
        gameObject.SetActive(true);
        Apply(0f);
    }

    public void Stop()
    {
        IsPlaying = false;
        gameObject.SetActive(false);
    }

    private void Apply(float time)
    {
        float afterLanding = time - Landing;
        rootGroup.alpha = 1f - Mathf.Clamp01((time - FadeStart) / fadeSeconds);
        Color color = dim.color;
        color.a = dimAlpha * Mathf.Clamp01(time / dimSeconds);
        dim.color = color;
        ApplyHalo(time);
        ApplyChest(time, afterLanding);
        ApplyLabel(afterLanding - 0.15f);
        ApplySparkles(afterLanding);
        if (!landed && afterLanding >= 0f) Land();
    }

    private void Land()
    {
        landed = true;
        SoundManager.Ins.PlaySound(GameConstants.COLLECT_SOUND, 0.9f, 1f);
    }

    private void ApplyHalo(float time)
    {
        float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - 0.3f) / 0.6f));
        halo.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, grow) * (1f + Mathf.Sin(time * 6f) * 0.04f);
        halo.localRotation = Quaternion.Euler(0f, 0f, -time * 40f);
    }

    // Falls in, squashes flat, springs up and settles; then rocks a little and calms down.
    private void ApplyChest(float time, float afterLanding)
    {
        if (afterLanding < 0f)
        {
            float fall = Mathf.Clamp01((time - dimSeconds) / dropSeconds);
            chest.anchoredPosition = new Vector2(0f, dropHeight * (1f - fall * fall));
            chest.localScale = Vector3.one;
            chest.localRotation = Quaternion.Euler(0f, 0f, -10f * (1f - fall));
            return;
        }
        float bounce = Mathf.Clamp01((afterLanding - 0.1f) / 0.25f);
        float lift = Mathf.Sin(bounce * Mathf.PI) * bounceHeight;
        chest.anchoredPosition = new Vector2(0f, lift);
        chest.localScale = Squash(afterLanding);
        float rock = Mathf.Sin(afterLanding * 9f) * 3f * Mathf.Exp(-(afterLanding - 0.35f) * 2.5f);
        chest.localRotation = Quaternion.Euler(0f, 0f, afterLanding < 0.35f ? 0f : rock);
    }

    private static Vector3 Squash(float afterLanding)
    {
        Vector3 flat = new Vector3(1.18f, 0.8f, 1f);
        Vector3 tall = new Vector3(0.94f, 1.08f, 1f);
        if (afterLanding < 0.1f) return Vector3.Lerp(Vector3.one, flat, afterLanding / 0.1f);
        if (afterLanding < 0.22f) return Vector3.Lerp(flat, tall, (afterLanding - 0.1f) / 0.12f);
        return Vector3.Lerp(tall, Vector3.one, Mathf.Clamp01((afterLanding - 0.22f) / 0.2f));
    }

    private void ApplyLabel(float time)
    {
        float pop = Mathf.Clamp01(time / 0.45f);
        label.localScale = Vector3.one * (time < 0f ? 0f : EaseOutBack(pop));
    }

    private void ApplySparkles(float afterLanding)
    {
        SparkleBurst.Apply(sparkles, afterLanding, sparkleDistance, Vector2.zero);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
