using System.Collections.Generic;
using UnityEngine;

// One unbroken stretch of the faint line under the wake. Turns are bent into smooth curves.
// It is pale at its old end and melts away towards the shark, so it seems to form behind her
// instead of being drawn.
public sealed class WakeLine
{
    private const int CURVE_POINTS = 12;
    private readonly LineRenderer line;
    private readonly List<Vector3> smooth = new List<Vector3>();
    private readonly Gradient gradient = new Gradient();
    private readonly GradientColorKey[] colorKeys = new GradientColorKey[2];
    private readonly GradientAlphaKey[] alphaKeys = new GradientAlphaKey[4];

    public WakeLine(Transform root, Material material)
    {
        GameObject view = new GameObject("WakeLine");
        view.transform.SetParent(root, false);
        line = view.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.sortingOrder = RenderOrder.PATH_TRAIL;
        // The curves are made of points; extra corner or cap geometry would fold the soft edge.
        line.numCapVertices = 0;
        line.numCornerVertices = 0;
        line.alignment = LineAlignment.TransformZ;
        line.enabled = false;
    }

    public void Hide()
    {
        line.enabled = false;
    }

    // Corners run from the old end to the new one. radius bends the turns, step is the largest
    // gap between points on straight parts, formingLength is how much is still forming.
    public void Draw(List<Vector3> corners, float radius, float step, float width, Color color,
        float tailStrength, float formingLength)
    {
        float length = Smooth(corners, radius, step);
        if (length <= 0f)
        {
            Hide();
            return;
        }
        line.positionCount = smooth.Count;
        for (int i = 0; i < smooth.Count; i++) line.SetPosition(i, smooth[i]);
        line.startWidth = width * 0.6f;
        line.endWidth = width * 0.9f;
        ApplyFade(color, tailStrength, formingLength / length);
        line.enabled = true;
    }

    // Replaces each corner with a curve that leaves one side and joins the next smoothly.
    private float Smooth(List<Vector3> corners, float radius, float step)
    {
        smooth.Clear();
        smooth.Add(corners[0]);
        for (int i = 1; i < corners.Count - 1; i++)
        {
            Vector3 corner = corners[i];
            Vector3 arriving = corner - corners[i - 1];
            Vector3 leaving = corners[i + 1] - corner;
            // Never past the middle of either side, so neighbouring curves cannot cross.
            float bend = Mathf.Min(radius, arriving.magnitude * 0.5f, leaving.magnitude * 0.5f);
            Vector3 entry = corner - arriving.normalized * bend;
            Vector3 exit = corner + leaving.normalized * bend;
            AddStraight(entry, step);
            for (int k = 1; k <= CURVE_POINTS; k++)
            {
                float t = k / (float)CURVE_POINTS;
                AddPoint(Vector3.Lerp(Vector3.Lerp(entry, corner, t), Vector3.Lerp(corner, exit, t), t));
            }
        }
        AddStraight(corners[corners.Count - 1], step);
        float length = 0f;
        for (int i = 1; i < smooth.Count; i++) length += Vector3.Distance(smooth[i - 1], smooth[i]);
        return length;
    }

    private void AddStraight(Vector3 target, float step)
    {
        Vector3 from = smooth[smooth.Count - 1];
        int pieces = Mathf.CeilToInt(Vector3.Distance(from, target) / step);
        for (int k = 1; k <= pieces; k++) AddPoint(Vector3.Lerp(from, target, k / (float)pieces));
    }

    // Points on top of each other would make the line's edge flip.
    private void AddPoint(Vector3 point)
    {
        if ((point - smooth[smooth.Count - 1]).sqrMagnitude > 0.000001f) smooth.Add(point);
    }

    private void ApplyFade(Color color, float tailStrength, float freshShare)
    {
        colorKeys[0] = new GradientColorKey(color, 0f);
        colorKeys[1] = new GradientColorKey(color, 1f);
        float formed = Mathf.Clamp(1f - freshShare, 0.3f, 0.95f);
        alphaKeys[0] = new GradientAlphaKey(0f, 0f);
        alphaKeys[1] = new GradientAlphaKey(color.a * tailStrength, 0.15f);
        alphaKeys[2] = new GradientAlphaKey(color.a, formed);
        alphaKeys[3] = new GradientAlphaKey(0f, 1f);
        gradient.SetKeys(colorKeys, alphaKeys);
        line.colorGradient = gradient;
    }
}
