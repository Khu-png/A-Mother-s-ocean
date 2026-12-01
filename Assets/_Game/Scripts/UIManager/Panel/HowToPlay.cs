using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The basic rules as a short run of pages, a picture above a line or two of words. NEXT or a
// sideways swipe turns the page. It opens over the Settings or Pause popup, on unscaled time.
public sealed class HowToPlay : UICanvas, IDragHandler, IEndDragHandler
{
    [SerializeField] private Sprite[] pictures;
    [SerializeField, TextArea] private string[] captions;
    [SerializeField] private Image picture;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Image[] dots;
    [SerializeField] private Color currentDot = Color.yellow;
    [SerializeField] private Color otherDot = Color.gray;
    [Header("Page Turn")]
    [SerializeField] private RectTransform page;
    [SerializeField] private CanvasGroup pageGroup;
    [SerializeField, Min(0.01f)] private float turnSeconds = 0.16f;
    [SerializeField, Min(0f)] private float slidePixels = 125f;
    // A drag counts as a swipe once it crosses this share of the screen width.
    [SerializeField, Range(0.01f, 0.5f)] private float swipeShare = 0.07f;
    private int shown;
    private int direction;
    private float elapsed;
    private bool turning;

    private int LastPage => pictures.Length - 1;

    public override void Open()
    {
        base.Open();
        // Always above the popup it was opened from, whichever was created first.
        transform.SetAsLastSibling();
        shown = 0;
        Draw();
        Settle();
    }

    public override void BackKey()
    {
        OnClickClose();
    }

    public void OnClickClose()
    {
        SoundManager.Ins.PlayButtonSound();
        CloseAnimated();
    }

    public void OnClickNext()
    {
        SoundManager.Ins.PlayButtonSound();
        if (shown == LastPage) CloseAnimated();
        else Turn(1);
    }

    // Unity only reports the end of a drag to objects that also handle the drag itself.
    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        float moved = eventData.position.x - eventData.pressPosition.x;
        if (Mathf.Abs(moved) >= Screen.width * swipeShare) Turn(moved < 0f ? 1 : -1);
    }

    void Update()
    {
        if (!turning) return;
        float before = elapsed;
        elapsed += Time.unscaledDeltaTime;
        if (before < turnSeconds && elapsed >= turnSeconds) Draw();
        if (elapsed >= turnSeconds * 2f) Settle();
        else Slide();
    }

    private void Turn(int step)
    {
        int target = Mathf.Clamp(shown + step, 0, LastPage);
        if (target == shown) return;
        shown = target;
        direction = step;
        elapsed = 0f;
        turning = true;
    }

    // The old page slides away and fades, then the new one comes in from the other side.
    private void Slide()
    {
        bool arriving = elapsed >= turnSeconds;
        float progress = elapsed / turnSeconds - (arriving ? 1f : 0f);
        float offset = arriving ? 1f - progress : -progress;
        page.anchoredPosition = Vector2.right * (offset * direction * slidePixels);
        pageGroup.alpha = arriving ? progress : 1f - progress;
    }

    private void Settle()
    {
        turning = false;
        page.anchoredPosition = Vector2.zero;
        pageGroup.alpha = 1f;
    }

    private void Draw()
    {
        picture.sprite = pictures[shown];
        caption.text = captions[shown];
        nextLabel.text = shown == LastPage ? "GOT IT!" : "NEXT";
        for (int i = 0; i < dots.Length; i++) dots[i].color = i == shown ? currentDot : otherDot;
    }
}
