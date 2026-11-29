using UnityEngine;

// The lose screen arrives in beats: the title drops in and settles, the sad mother shark sinks
// into place and keeps swaying, and the button pops up last.
// Runs on unscaled time so it also works while the game is paused.
public sealed class LoseMotion : MonoBehaviour
{
    [SerializeField] private RectTransform title;
    [SerializeField] private RectTransform shark;
    [SerializeField] private RectTransform button;
    [SerializeField, Min(0.01f)] private float titleSeconds = 0.45f;
    [SerializeField, Min(0f)] private float sharkDelay = 0.25f;
    [SerializeField, Min(0.01f)] private float sharkSeconds = 0.8f;
    [SerializeField, Min(0f)] private float sharkDropPixels = 220f;
    [SerializeField, Min(0f)] private float swayDegrees = 4f;
    [SerializeField, Min(0f)] private float bobPixels = 12f;
    [SerializeField, Min(0f)] private float buttonDelay = 0.95f;
    [SerializeField, Min(0.01f)] private float buttonSeconds = 0.35f;
    private Vector2 sharkRest;
    private float elapsed;
    private bool entering;

    void Awake()
    {
        sharkRest = shark.anchoredPosition;
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        ApplyTitle();
        ApplyShark();
        if (entering) ApplyButton();
    }

    // Starts the entrance again from the first beat.
    public void Play()
    {
        elapsed = 0f;
        entering = true;
        ApplyTitle();
        ApplyShark();
        ApplyButton();
    }

    private void ApplyTitle()
    {
        float progress = Mathf.Clamp01(elapsed / titleSeconds);
        title.localScale = Vector3.one * Mathf.LerpUnclamped(1.7f, 1f, EaseOutBack(progress));
    }

    // Sinks down slowly, then drifts and tilts as if too sad to hold still.
    private void ApplyShark()
    {
        float progress = Mathf.Clamp01((elapsed - sharkDelay) / sharkSeconds);
        float sink = 1f - (1f - progress) * (1f - progress);
        float bob = Mathf.Sin(elapsed * 1.7f) * bobPixels * progress;
        shark.anchoredPosition = sharkRest + new Vector2(0f, sharkDropPixels * (1f - sink) + bob);
        shark.localScale = Vector3.one * Mathf.Lerp(0f, 1f, Mathf.Clamp01(progress * 3f));
        shark.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 1.2f) * swayDegrees);
    }

    // The button belongs to its press feedback once it has popped up.
    private void ApplyButton()
    {
        float progress = Mathf.Clamp01((elapsed - buttonDelay) / buttonSeconds);
        button.localScale = Vector3.one * (progress <= 0f ? 0f : EaseOutBack(progress));
        if (progress >= 1f) entering = false;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
