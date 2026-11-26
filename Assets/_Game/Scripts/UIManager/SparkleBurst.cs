using UnityEngine;
using UnityEngine.UI;

// Sparkles that fly out of a point, turn and fade. A pure function of the time since the
// burst, so any effect can replay it without keeping state.
public static class SparkleBurst
{
    private const float DURATION = 0.9f;
    private const float SINK_PIXELS = 80f;

    public static void Apply(Image[] sparkles, float secondsSinceBurst, float distance, Vector2 origin)
    {
        float progress = Mathf.Clamp01(secondsSinceBurst / DURATION);
        float spread = 1f - (1f - progress) * (1f - progress);
        for (int i = 0; i < sparkles.Length; i++)
        {
            float angle = i / (float)sparkles.Length * Mathf.PI * 2f;
            float reach = distance * (0.7f + 0.15f * (i % 3)) * spread;
            RectTransform sparkle = sparkles[i].rectTransform;
            sparkle.anchoredPosition = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach
                + Vector2.down * (SINK_PIXELS * progress);
            sparkle.localRotation = Quaternion.Euler(0f, 0f, progress * 220f);
            sparkles[i].color = new Color(1f, 1f, 1f, secondsSinceBurst < 0f ? 0f : 1f - progress);
        }
    }
}
