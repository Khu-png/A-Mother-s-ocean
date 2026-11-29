using System;
using System.Collections.Generic;
using UnityEngine;

// The water the mother shark has stirred up: a faint soft line along the route she swam with
// a light stream of little bubbles on it. New water forms behind her: bubbles swell from
// nothing, start out stirred and then settle, and the line melts in. Stepping back draws the
// wake back in smoothly. A tunnel leaves a gap, because she never swam between its caves.
public sealed class PathWake : MonoBehaviour
{
    [SerializeField] private Material lineMaterial;
    [SerializeField] private Color lineColor = new Color(0.7f, 0.96f, 1f, 0.34f);
    [SerializeField, Range(0.05f, 0.8f)] private float lineWidth = 0.34f;
    [SerializeField, Range(0f, 0.5f)] private float cornerRadius = 0.45f;
    [SerializeField] private Color bubbleColor = new Color(0.85f, 0.98f, 1f, 0.75f);
    [SerializeField, Range(0.08f, 0.6f)] private float spacing = 0.17f;
    [SerializeField, Range(0.02f, 0.3f)] private float smallestSize = 0.06f;
    [SerializeField, Range(0.02f, 0.4f)] private float largestSize = 0.19f;
    [SerializeField, Range(0f, 0.35f)] private float scatter = 0.15f;
    [SerializeField, Range(0f, 0.15f)] private float sway = 0.04f;
    [SerializeField, Min(0f)] private float driftCellsPerSecond = 0.28f;
    [SerializeField, Range(0f, 1f)] private float tailStrength = 0.45f;
    [SerializeField, Min(0.01f)] private float followSeconds = 0.14f;
    [SerializeField, Min(0.05f)] private float settleSeconds = 0.7f;
    [SerializeField, Range(0.2f, 3f)] private float formingCells = 1.1f;
    private const int MAX_BUBBLES = 320;
    private const int MAX_LINES = 8;
    // Straight parts of the line get a point every this share of a cell, for a smooth fade.
    private const float POINT_STEP = 0.2f;
    private readonly List<Vector2Int> cells = new List<Vector2Int>();
    private readonly List<float> births = new List<float>();
    private readonly List<Vector3> section = new List<Vector3>();
    private WakeLine[] lines;
    private SpriteRenderer[] bubbles;
    private IReadOnlyList<Vector2Int> route;
    private Func<Vector2Int, Vector3> toLocal;
    private float cellSize;
    private float drawn;
    private float drawSpeed;
    private float opacity;
    private float headDistance;
    private int usedBubbles;
    private int usedLines;
    private bool bound;

    // Draws under the given board root from now on; the route list is read every frame.
    public void Bind(Transform boardRoot, float setupCellSize, IReadOnlyList<Vector2Int> setupRoute,
        Func<Vector2Int, Vector3> cellPosition, Sprite bubbleSprite)
    {
        Transform root = new GameObject("PathWake").transform;
        root.SetParent(boardRoot, false);
        cellSize = setupCellSize;
        route = setupRoute;
        toLocal = cellPosition;
        lines = new WakeLine[MAX_LINES];
        for (int i = 0; i < lines.Length; i++) lines[i] = new WakeLine(root, lineMaterial);
        bubbles = new SpriteRenderer[MAX_BUBBLES];
        for (int i = 0; i < bubbles.Length; i++) bubbles[i] = CreateBubble(root, bubbleSprite);
        cells.Clear();
        births.Clear();
        drawn = 0f;
        drawSpeed = 0f;
        opacity = 1f;
        bound = true;
    }

    // The board is going away; its renderers go with it.
    public void Unbind()
    {
        bound = false;
    }

    public void SetOpacity(float value)
    {
        opacity = Mathf.Clamp01(value);
    }

    void LateUpdate()
    {
        if (!bound) return;
        Follow();
        usedBubbles = 0;
        usedLines = 0;
        section.Clear();
        DrawCells();
        DrawLine();
        for (int i = usedLines; i < lines.Length; i++) lines[i].Hide();
        for (int i = usedBubbles; i < bubbles.Length; i++) bubbles[i].enabled = false;
    }

    // Keeps its own copy of the route, so cells stepped back from can still be drawn while the
    // wake eases back over them.
    private void Follow()
    {
        int shared = 0;
        while (shared < cells.Count && shared < route.Count && cells[shared] == route[shared]) shared++;
        if (shared < route.Count)
        {
            Trim(shared);
            drawn = Mathf.Min(drawn, Mathf.Max(0, shared - 1));
            for (int i = shared; i < route.Count; i++)
            {
                cells.Add(route[i]);
                births.Add(Time.time);
            }
        }
        float target = Mathf.Max(0, route.Count - 1);
        // SmoothDamp divides by the frame time, which is zero while the game is stopped.
        if (Time.deltaTime > 0f) drawn = Mathf.SmoothDamp(drawn, target, ref drawSpeed, followSeconds);
        while (cells.Count > route.Count && drawn <= cells.Count - 2 + 0.03f) Trim(cells.Count - 1);
    }

    private void Trim(int count)
    {
        cells.RemoveRange(count, cells.Count - count);
        births.RemoveRange(count, births.Count - count);
    }

    // Walks the swum steps in order, measuring the distance from the start as it goes.
    private void DrawCells()
    {
        headDistance = drawn * cellSize;
        float walked = 0f;
        for (int i = 1; i < cells.Count; i++)
        {
            float reach = Mathf.Clamp01(drawn - (i - 1));
            if (reach <= 0f) return;
            Vector2Int step = cells[i] - cells[i - 1];
            // A tunnel jump is not a swum step: nothing is drawn between its caves.
            if (Mathf.Abs(step.x) + Mathf.Abs(step.y) != 1)
            {
                DrawLine();
                section.Clear();
                continue;
            }
            Vector3 from = toLocal(cells[i - 1]);
            Vector3 to = Vector3.Lerp(from, toLocal(cells[i]), reach);
            if (section.Count == 0) section.Add(from);
            section.Add(to);
            float length = Vector3.Distance(from, to);
            DrawStep(from, to, walked, length, births[i]);
            walked += length;
        }
    }

    private void DrawLine()
    {
        if (section.Count < 2 || usedLines >= lines.Length) return;
        Color color = lineColor;
        color.a *= opacity;
        lines[usedLines++].Draw(section, cellSize * cornerRadius, cellSize * POINT_STEP,
            cellSize * lineWidth, color, tailStrength, cellSize * formingCells);
    }

    // Every bubble has a number; it keeps that number, and so its looks, while it drifts.
    private void DrawStep(Vector3 from, Vector3 to, float walked, float length, float born)
    {
        if (length <= 0f) return;
        float gap = cellSize * spacing;
        float drift = Time.time * driftCellsPerSecond * cellSize;
        int number = Mathf.CeilToInt((walked - drift) / gap);
        Vector3 direction = (to - from) / length;
        for (float distance = number * gap + drift; distance < walked + length
            && usedBubbles < bubbles.Length; distance += gap, number++)
        {
            Vector3 along = from + direction * (distance - walked);
            // Each bubble appears a moment after its neighbour, never all at once.
            float delay = Random01(number, 39.425f) * 0.25f + (distance - walked) / cellSize * 0.1f;
            float settled = Mathf.SmoothStep(0f, 1f, (Time.time - born - delay) / settleSeconds);
            PlaceBubble(bubbles[usedBubbles++], number, along, direction, distance, settled);
        }
    }

    private void PlaceBubble(SpriteRenderer bubble, int number, Vector3 along, Vector3 direction,
        float distance, float settled)
    {
        float seed = Random01(number, 12.9898f);
        float phase = Time.time * (1.3f + seed) + seed * 6.28f;
        float stirred = 1f - settled;
        Vector3 side = new Vector3(-direction.y, direction.x, 0f);
        float offset = (Random01(number, 78.233f) - 0.5f) * 2f * scatter * (1f + stirred * 1.2f)
            + Mathf.Sin(phase) * sway;
        float rise = Mathf.Cos(phase * 0.8f) * sway + stirred * 0.14f * seed;
        bubble.transform.localPosition = along + (side * offset + Vector3.up * rise) * cellSize;
        // Mostly small bubbles with a larger one now and then, each swelling as it appears.
        float size = Mathf.Lerp(smallestSize, largestSize, seed * seed) * cellSize;
        float swell = size * Mathf.Lerp(0.2f, 1f, settled);
        bubble.transform.localScale = Vector3.one * (swell / bubble.sprite.bounds.size.x);
        float ends = Mathf.Clamp01(Mathf.Min(distance, headDistance - distance) / (cellSize * 0.5f));
        float strength = Mathf.Lerp(tailStrength, 1f, Mathf.Clamp01(distance / headDistance));
        Color color = bubbleColor;
        color.a *= settled * ends * strength * (0.85f + 0.15f * Mathf.Sin(phase * 1.9f)) * opacity;
        bubble.color = color;
        bubble.enabled = true;
    }

    // A fixed pseudo-random value between 0 and 1 for a bubble number.
    private static float Random01(int number, float salt)
    {
        return Mathf.Repeat(Mathf.Sin(number * salt) * 43758.5453f, 1f);
    }

    private static SpriteRenderer CreateBubble(Transform root, Sprite sprite)
    {
        GameObject view = new GameObject("WakeBubble");
        view.transform.SetParent(root, false);
        SpriteRenderer renderer = view.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = RenderOrder.PATH_TRAIL + 1;
        renderer.enabled = false;
        return renderer;
    }
}
