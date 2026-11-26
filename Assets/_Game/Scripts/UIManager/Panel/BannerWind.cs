using UnityEngine;
using UnityEngine.UI;

// Thin streaks of wind that rush across the inside of the banner to make the moment feel
// tense. Position and fade are pure functions of time.
public sealed class BannerWind : MonoBehaviour
{
    [SerializeField] private Image[] streaks;
    [SerializeField, Min(0.01f)] private float crossSeconds = 0.9f;
    [SerializeField, Min(0f)] private float wavePixels = 7f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.5f;
    private float[] baseY;
    private RectTransform area;

    void Awake()
    {
        area = (RectTransform)transform;
        baseY = new float[streaks.Length];
        for (int i = 0; i < streaks.Length; i++) baseY[i] = streaks[i].rectTransform.anchoredPosition.y;
    }

    // strength fades the whole wind in and out (0 to 1).
    public void Animate(float time, float strength)
    {
        for (int i = 0; i < streaks.Length; i++) AnimateStreak(i, time, strength);
    }

    private void AnimateStreak(int index, float time, float strength)
    {
        Image streak = streaks[index];
        float seconds = crossSeconds * (0.7f + 0.15f * (index % 4));
        float cycle = time / seconds + index * 0.41f;
        float phase = cycle - Mathf.Floor(cycle);
        float length = streak.rectTransform.rect.width;
        float x = Mathf.Lerp(-length, area.rect.width, phase);
        float y = baseY[index] + Mathf.Sin(cycle * 6.28f * 1.5f + index) * wavePixels;
        streak.rectTransform.anchoredPosition = new Vector2(x, y);
        float alpha = Mathf.Sin(phase * Mathf.PI) * maxAlpha * strength;
        streak.color = new Color(1f, 1f, 1f, alpha);
    }
}
