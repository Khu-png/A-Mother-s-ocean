using UnityEngine;
using UnityEngine.UI;

// The quiet life of the lose screen: a cold glow that breathes behind the mother shark, light
// shafts swaying from the surface, bubbles drifting up, and the replay button's starfish and
// bubbles moving. Everything follows one clock on unscaled time, restarted on each opening.
public sealed class LoseAmbient : MonoBehaviour
{
    [SerializeField] private CanvasGroup backdrop;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.6f;
    [Header("Glow")]
    [SerializeField] private RectTransform[] glows;
    [SerializeField, Range(0f, 0.3f)] private float breathSize = 0.06f;
    [SerializeField, Min(0f)] private float breathSpeed = 1.7f;
    [Header("Light Shafts")]
    [SerializeField] private Image[] rays;
    [SerializeField, Min(0f)] private float swayDegrees = 3f;
    [SerializeField, Min(0f)] private float swaySpeed = 0.45f;
    [SerializeField, Range(0f, 0.2f)] private float rayPulse = 0.05f;
    [Header("Rising Bubbles")]
    [SerializeField] private Image[] bubbles;
    // Screens per second; each bubble takes its own speed between the two.
    [SerializeField, Min(0f)] private float slowestRise = 0.055f;
    [SerializeField, Min(0f)] private float fastestRise = 0.105f;
    [SerializeField, Min(0f)] private float bubbleSway = 22f;
    [SerializeField, Range(0f, 1f)] private float bubbleAlpha = 0.42f;
    [Header("Button")]
    [SerializeField] private RectTransform starfish;
    [SerializeField] private RectTransform[] buttonBubbles;
    [SerializeField, Min(0f)] private float starfishDegrees = 8f;
    [SerializeField, Min(0f)] private float starfishSpeed = 2.2f;
    [SerializeField, Min(0f)] private float buttonBobPixels = 9f;
    // Spreads the bubbles' speeds and starting heights evenly without random numbers.
    private const float SPEED_STEP = 0.3819f;
    private const float HEIGHT_STEP = 0.618f;
    private float[] rayAngles;
    private float[] rayAlphas;
    private float elapsed;

    void Awake()
    {
        rayAngles = new float[rays.Length];
        rayAlphas = new float[rays.Length];
        for (int i = 0; i < rays.Length; i++)
        {
            rayAngles[i] = rays[i].rectTransform.localEulerAngles.z;
            rayAlphas[i] = rays[i].color.a;
        }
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
        backdrop.alpha = Mathf.Clamp01(elapsed / fadeSeconds);
        Vector3 breath = Vector3.one * (1f + breathSize * Mathf.Sin(elapsed * breathSpeed));
        foreach (RectTransform glow in glows) glow.localScale = breath;
        for (int i = 0; i < rays.Length; i++) SwayRay(i);
        for (int i = 0; i < bubbles.Length; i++) RaiseBubble(i);
        MoveButtonDecorations();
    }

    private void SwayRay(int index)
    {
        float sway = Mathf.Sin(elapsed * swaySpeed + index * 2f) * swayDegrees;
        rays[index].rectTransform.localRotation = Quaternion.Euler(0f, 0f, rayAngles[index] + sway);
        Color color = rays[index].color;
        color.a = rayAlphas[index] + rayPulse * Mathf.Sin(elapsed * 0.9f + index);
        rays[index].color = color;
    }

    // A bubble climbs from below the screen to above it, thinning near the top, then restarts.
    private void RaiseBubble(int index)
    {
        float speed = Mathf.Lerp(slowestRise, fastestRise, Mathf.Repeat(index * SPEED_STEP, 1f));
        float height = Mathf.Repeat(elapsed * speed + index * HEIGHT_STEP, 1f);
        RectTransform bubble = bubbles[index].rectTransform;
        float x = bubble.anchorMin.x;
        bubble.anchorMin = bubble.anchorMax = new Vector2(x, Mathf.Lerp(-0.05f, 1.05f, height));
        bubble.anchoredPosition = Vector2.right * Mathf.Sin(elapsed * 1.3f + index) * bubbleSway;
        Color color = bubbles[index].color;
        color.a = bubbleAlpha * Mathf.Clamp01((1f - height) * 4f);
        bubbles[index].color = color;
    }

    private void MoveButtonDecorations()
    {
        float tilt = Mathf.Sin(elapsed * starfishSpeed) * starfishDegrees;
        starfish.localRotation = Quaternion.Euler(0f, 0f, tilt);
        for (int i = 0; i < buttonBubbles.Length; i++)
        {
            float speed = 1.6f + Mathf.Repeat(i * HEIGHT_STEP, 1f);
            float bob = Mathf.Sin(elapsed * speed + i * 1.7f) * buttonBobPixels;
            buttonBubbles[i].anchoredPosition = Vector2.up * bob;
        }
    }
}
