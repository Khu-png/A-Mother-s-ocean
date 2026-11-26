using UnityEngine;
using UnityEngine.UI;

public sealed class HammerImpactGraphic : MaskableGraphic
{
    private const float IMPACT_DURATION = 0.58f;
    private const int RING_SEGMENTS = 24;
    private float remaining;
    private Vector2 impactPosition;

    void Update()
    {
        if (remaining <= 0f) return;
        remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
        SetVerticesDirty();
    }

    public void Play(Vector2 localPosition)
    {
        impactPosition = localPosition;
        remaining = IMPACT_DURATION;
        SetVerticesDirty();
    }

    public void ResetImpact()
    {
        remaining = 0f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (remaining <= 0f) return;
        float progress = 1f - remaining / IMPACT_DURATION;
        DrawFlashRing(mesh, progress);
    }

    private void DrawFlashRing(VertexHelper mesh, float progress)
    {
        float radius = Mathf.Lerp(20f, 145f, Mathf.SmoothStep(0f, 1f, progress));
        Color color = new(1f, 0.9f, 0.3f, 1f - progress);
        Vector2 previous = impactPosition + Vector2.right * radius;
        for (int i = 1; i <= RING_SEGMENTS; i++)
        {
            Vector2 next = impactPosition + Direction(i * 360f / RING_SEGMENTS) * radius;
            AddLine(mesh, previous, next, Mathf.Lerp(12f, 2f, progress), color);
            previous = next;
        }
    }

    private static Vector2 Direction(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static void AddLine(VertexHelper mesh, Vector2 start, Vector2 end,
        float width, Color color)
    {
        Vector2 side = new Vector2(-(end - start).y, (end - start).x).normalized * width * 0.5f;
        AddQuad(mesh, start - side, start + side, end + side, end - side, color);
    }

    private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b,
        Vector2 c, Vector2 d, Color color)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.up);
        mesh.AddVert(c, color, Vector2.one);
        mesh.AddVert(d, color, Vector2.right);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
