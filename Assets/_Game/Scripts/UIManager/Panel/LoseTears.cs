using UnityEngine;
using UnityEngine.UI;

// Tears that swell under the mother shark's eyes, drop and fade. They are children of her
// picture, so they sink and sway with her. Unscaled time, restarted on each opening.
public sealed class LoseTears : MonoBehaviour
{
    [SerializeField] private Image[] tears;
    // When each tear starts inside the shared cycle, in seconds.
    [SerializeField] private float[] offsets = { 0f, 0.62f };
    [SerializeField, Min(0f)] private float startDelay = 1.1f;
    [SerializeField, Min(0.1f)] private float cycleSeconds = 1.25f;
    [SerializeField, Min(0.01f)] private float swellSeconds = 0.3f;
    [SerializeField, Min(0.01f)] private float fallSeconds = 0.55f;
    [SerializeField, Min(0f)] private float fallPixels = 100f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.15f;
    private Vector2[] eyes;
    private float elapsed;

    void Awake()
    {
        eyes = new Vector2[tears.Length];
        for (int i = 0; i < tears.Length; i++) eyes[i] = tears[i].rectTransform.anchoredPosition;
    }

    void OnEnable()
    {
        elapsed = 0f;
        Apply();
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        for (int i = 0; i < tears.Length; i++) ApplyTear(i);
    }

    private void ApplyTear(int index)
    {
        float time = elapsed - startDelay + offsets[index];
        float phase = Mathf.Repeat(time, cycleSeconds);
        float end = swellSeconds + fallSeconds;
        bool showing = elapsed >= startDelay && phase < end;
        Image tear = tears[index];
        tear.enabled = showing;
        if (!showing) return;
        float fall = Mathf.Clamp01((phase - swellSeconds) / fallSeconds);
        tear.rectTransform.anchoredPosition = eyes[index] + Vector2.down * (fallPixels * fall * fall);
        tear.rectTransform.localScale = Vector3.one * Mathf.Clamp01(phase / swellSeconds);
        Color color = tear.color;
        color.a = Mathf.Clamp01((end - phase) / fadeSeconds);
        tear.color = color;
    }
}
