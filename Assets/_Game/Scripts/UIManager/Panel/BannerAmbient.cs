using UnityEngine;
using UnityEngine.UI;

// The small life around the banner: bubbles drifting up through it and sparkles twinkling.
// Everything is a pure function of time, so it needs no state and replays cleanly.
public sealed class BannerAmbient : MonoBehaviour
{
    [SerializeField] private Image[] bubbles;
    [SerializeField] private Image[] sparkles;
    [SerializeField, Min(0f)] private float riseDistance = 260f;
    [SerializeField, Min(0f)] private float swayPixels = 14f;
    [SerializeField, Min(0.01f)] private float riseSeconds = 2.2f;
    [SerializeField, Min(0.01f)] private float twinkleSeconds = 0.9f;
    private Vector2[] bubbleStart;
    private Vector2[] sparkleScale;

    void Awake()
    {
        bubbleStart = new Vector2[bubbles.Length];
        for (int i = 0; i < bubbles.Length; i++) bubbleStart[i] = bubbles[i].rectTransform.anchoredPosition;
        sparkleScale = new Vector2[sparkles.Length];
        for (int i = 0; i < sparkles.Length; i++) sparkleScale[i] = sparkles[i].rectTransform.localScale;
    }

    public void Animate(float time)
    {
        for (int i = 0; i < bubbles.Length; i++) AnimateBubble(i, time);
        for (int i = 0; i < sparkles.Length; i++) AnimateSparkle(i, time);
    }

    private void AnimateBubble(int index, float time)
    {
        float cycle = time / (riseSeconds * (0.8f + 0.1f * (index % 4))) + index * 0.37f;
        float phase = cycle - Mathf.Floor(cycle);
        Vector2 position = bubbleStart[index];
        position.y += phase * riseDistance;
        position.x += Mathf.Sin(cycle * 6.28f) * swayPixels;
        Image bubble = bubbles[index];
        bubble.rectTransform.anchoredPosition = position;
        bubble.color = new Color(1f, 1f, 1f, Mathf.Sin(phase * Mathf.PI) * 0.7f);
    }

    private void AnimateSparkle(int index, float time)
    {
        float cycle = time / twinkleSeconds + index * 0.29f;
        float twinkle = Mathf.Max(0f, Mathf.Sin(cycle * 6.28f));
        Image sparkle = sparkles[index];
        sparkle.rectTransform.localScale = new Vector3(sparkleScale[index].x, sparkleScale[index].y, 1f) * twinkle;
        sparkle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, cycle * 40f);
        sparkle.color = new Color(1f, 1f, 1f, twinkle);
    }
}
