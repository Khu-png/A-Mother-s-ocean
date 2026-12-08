using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Eases a tutorial in, between its pages and out: the screen dims, the highlight closes in,
// the narrator rises, the bubble pops and types its words, then the hand appears.
// GameplayTutorial drives it once a frame.
public sealed class TutorialTransition : MonoBehaviour
{
    private enum Phase { Open, Turn, Close }

    private const float OPEN_SECONDS = 1.3f;
    private const float OPEN_HAND_AT = 0.2f;
    private const float HAND_FADE_SECONDS = 0.35f;
    private const float TURN_SECONDS = 0.7f;
    private const float CLOSE_SECONDS = 0.25f;
    private const float TURN_HAND_AT = 0.45f;

    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image dim;
    [SerializeField] private Image narrator;
    [SerializeField] private CanvasGroup dialogueGroup;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Image focus;
    [SerializeField] private Image hand;
    [SerializeField, Min(0f)] private float narratorRise = 360f;
    private Phase phase;
    private float time;
    private Vector2 narratorHome;
    private int letters;

    public bool IsClosing => phase == Phase.Close;
    public bool IsPlaying => time < Duration;
    public bool HandStarted => time >= HandStart;
    public float FocusScale { get; private set; }
    // How far the hand has come from the previous page's spot (1 = arrived).
    public float HandTravel => phase == Phase.Turn
        ? Mathf.SmoothStep(0f, 1f, Span(0f, TURN_HAND_AT)) : 1f;

    private float Duration => phase == Phase.Open ? OPEN_SECONDS
        : phase == Phase.Turn ? TURN_SECONDS : CLOSE_SECONDS;
    private float HandStart => phase == Phase.Open ? OPEN_HAND_AT : TURN_HAND_AT;

    void Awake()
    {
        narratorHome = narrator.rectTransform.anchoredPosition;
    }

    public void Open()
    {
        rootGroup.alpha = 1f;
        rootGroup.blocksRaycasts = true;
        BeginPage(Phase.Open);
    }

    public void Turn()
    {
        BeginPage(Phase.Turn);
    }

    public void Close()
    {
        phase = Phase.Close;
        time = 0f;
        rootGroup.blocksRaycasts = false;
    }

    public void Skip()
    {
        time = Duration;
        Apply();
    }

    public void Tick(float delta)
    {
        time = Mathf.Min(time + delta, Duration);
        Apply();
    }

    // The page's text is already set; its letters are counted so they can be typed out.
    private void BeginPage(Phase next)
    {
        phase = next;
        time = 0f;
        dialogueText.ForceMeshUpdate();
        letters = dialogueText.textInfo.characterCount;
        Apply();
    }

    private void Apply()
    {
        if (phase == Phase.Open) ApplyOpen();
        else if (phase == Phase.Turn) ApplyTurn();
        else ApplyClose(Span(0f, CLOSE_SECONDS));
    }

    private void ApplyOpen()
    {
        SetAlpha(dim, EaseOut(Span(0f, 0.25f)));
        SetFocus(Span(0.1f, 0.45f), 1f);
        SetNarrator(Span(0.2f, 0.55f));
        SetBubble(Span(0.4f, 0.65f), 0.6f);
        dialogueGroup.alpha = Mathf.Clamp01(Span(0.4f, 0.65f) * 2.5f);
        TypeText(Span(0.55f, 1.05f));
        SetAlpha(hand, Span(OPEN_HAND_AT, OPEN_HAND_AT + HAND_FADE_SECONDS));
    }

    private void ApplyTurn()
    {
        SetAlpha(dim, 1f);
        SetFocus(Span(0f, 0.35f), 1f);
        SetNarrator(1f);
        SetBubble(Span(0.05f, 0.3f), 0.88f);
        dialogueGroup.alpha = 1f;
        TypeText(Span(0.2f, 0.65f));
        SetAlpha(hand, 1f);
    }

    private void ApplyClose(float progress)
    {
        rootGroup.alpha = 1f - progress;
        narrator.rectTransform.anchoredPosition = narratorHome + Vector2.down * (120f * progress);
        dialogueGroup.transform.localScale = Vector3.one * (1f - 0.15f * progress);
    }

    // Each page's highlight closes in on its own spot; it never travels from the last one.
    private void SetFocus(float progress, float fromScale)
    {
        float zoom = EaseOut(progress);
        FocusScale = Mathf.Lerp(fromScale, 1f, zoom);
        SetAlpha(focus, zoom);
    }

    private void SetNarrator(float progress)
    {
        float below = narratorRise * (1f - EaseOutBack(progress));
        narrator.rectTransform.anchoredPosition = narratorHome + Vector2.down * below;
        SetAlpha(narrator, Mathf.Clamp01(progress * 2f));
    }

    private void SetBubble(float progress, float fromScale)
    {
        float scale = Mathf.LerpUnclamped(fromScale, 1f, EaseOutBack(progress));
        dialogueGroup.transform.localScale = Vector3.one * scale;
    }

    private void TypeText(float progress)
    {
        dialogueText.maxVisibleCharacters = Mathf.CeilToInt(letters * progress);
    }

    private float Span(float from, float to) => Mathf.Clamp01((time - from) / (to - from));

    // Fades a picture without touching its own colour, which other animations own.
    private static void SetAlpha(Graphic graphic, float alpha)
    {
        graphic.canvasRenderer.SetAlpha(alpha);
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

    private static float EaseOutBack(float t)
    {
        const float overshoot = 1.70158f;
        float u = t - 1f;
        return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
    }
}
