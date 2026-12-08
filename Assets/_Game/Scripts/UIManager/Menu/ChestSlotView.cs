using UnityEngine;
using UnityEngine.UI;

// One chest on screen with its light and stars. An ordinary one shakes and bursts; a skin one
// stays shut with a turning halo and circling stars, moves to its place, grows and opens.
public sealed class ChestSlotView : MonoBehaviour
{
    private const float ARRIVE_START = 0.3f;
    private const float ARRIVE_GAP = 0.05f;
    private const float ARRIVE_SECONDS = 0.25f;
    private const float BURST_SECONDS = 0.5f;
    private const float VANISH_SECONDS = 0.25f;

    [SerializeField] private RectTransform root;
    [SerializeField] private RectTransform chest;
    [SerializeField] private Image chestImage;
    [SerializeField] private Image halo;
    [SerializeField] private Image[] stars;
    private Vector2 home;
    private float size;
    private int order;

    public void Place(int index, int count)
    {
        order = index;
        home = ChestLayout.Chest(index, count);
        size = ChestLayout.ChestSize(count);
        root.anchoredPosition = home;
    }

    public void AnimateOrdinary(float time)
    {
        float since = time - ChestOpenTimeline.OPEN;
        float vanish = Mathf.Clamp01(since / VANISH_SECONDS);
        SetChest(Arrive(time) * (1f + 0.4f * vanish), size, since < 0f ? Shake(time) : 0f);
        chestImage.color = new Color(1f, 1f, 1f, 1f - vanish);
        float burst = Mathf.Clamp01(since / BURST_SECONDS);
        SetHalo(since < 0f ? 0f : 1f - burst, size * (0.9f + 1.3f * burst), time);
        for (int i = 0; i < stars.Length; i++) FlyStar(i, since, burst);
    }

    public void AnimateGolden(float time, ChestOpenTimeline timeline, Vector2 gathered, float gatheredSize)
    {
        float moved = Mathf.SmoothStep(0f, 1f, (time - timeline.MoveStart) / (timeline.MoveEnd - timeline.MoveStart));
        root.anchoredPosition = Vector2.Lerp(home, gathered, moved);
        float shown = Mathf.Lerp(size, gatheredSize, moved);
        float wild = Mathf.Clamp01((time - timeline.MoveEnd) / (timeline.Reveal - timeline.MoveEnd));
        float angle = time > timeline.MoveEnd ? Mathf.Sin(time * 42f) * (4f + 10f * wild) : Shake(time);
        SetChest(Arrive(time), shown, angle);
        chestImage.color = Color.white;
        float glow = Mathf.Clamp01((time - 0.9f) / 0.8f);
        SetHalo(glow, shown * (1.6f + 0.1f * Mathf.Sin(time * 8f)), time);
        for (int i = 0; i < stars.Length; i++) CircleStar(i, time, glow, shown * 0.6f);
    }

    private float Arrive(float time)
    {
        float t = Mathf.Clamp01((time - ARRIVE_START - ARRIVE_GAP * order) / ARRIVE_SECONDS);
        const float c1 = 1.70158f;
        float u = t - 1f;
        return 1f + (c1 + 1f) * u * u * u + c1 * u * u;
    }

    private static float Shake(float time)
    {
        float wild = Mathf.Clamp01((time - ChestOpenTimeline.SHAKE_START)
            / (ChestOpenTimeline.OPEN - ChestOpenTimeline.SHAKE_START));
        return time < ChestOpenTimeline.OPEN ? Mathf.Sin(time * 40f) * (3f + 8f * wild) : 0f;
    }

    private void SetChest(float scale, float width, float angle)
    {
        chest.sizeDelta = new Vector2(width, width * 0.975f);
        chest.localScale = Vector3.one * scale;
        chest.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void SetHalo(float alpha, float width, float time)
    {
        halo.color = new Color(1f, 1f, 1f, alpha);
        halo.rectTransform.sizeDelta = Vector2.one * width;
        halo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -time * 45f);
    }

    private void FlyStar(int index, float since, float burst)
    {
        float angle = Mathf.PI * 2f * index / stars.Length;
        float distance = size * (0.2f + 0.7f * (1f - (1f - burst) * (1f - burst)));
        Vector2 position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        SetStar(index, position, since < 0f ? 0f : 1f - burst);
    }

    private void CircleStar(int index, float time, float glow, float radius)
    {
        float angle = time * 2.2f + Mathf.PI * 2f * index / stars.Length;
        Vector2 position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.75f) * radius;
        SetStar(index, position, glow * (0.75f + 0.25f * Mathf.Sin(time * 9f + index)));
    }

    private void SetStar(int index, Vector2 position, float alpha)
    {
        stars[index].rectTransform.anchoredPosition = position;
        stars[index].color = new Color(1f, 0.9f, 0.45f, alpha);
    }
}
