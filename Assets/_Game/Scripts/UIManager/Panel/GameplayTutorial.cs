using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Every tutorial is a short run of pages shown before the first move: each page points at
// something, and a tap or a swipe turns to the next. Which pages a level has is in
// GameplayIntroPages.
public sealed class GameplayTutorial : MonoBehaviour
{
    [SerializeField] private GameObject tutorialRoot;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Image handIcon;
    [SerializeField] private Image focusIcon;
    [SerializeField] private TutorialTransition transition;
    [SerializeField] private Vector2 handOffset = new Vector2(48f, -91f);
    [SerializeField, Min(0f)] private float swipeDistance = 190f;
    [SerializeField, Min(0.01f)] private float animationDuration = 1.2f;
    [SerializeField, Min(0f)] private float repeatDelay = 0.3f;
    [SerializeField, Min(0f)] private float focusPulse = 0.08f;
    private LevelManager levelManager;
    private TutorialPage[] pages = new TutorialPage[0];
    private int pageIndex;
    private Color handColor;
    private float animationTime;
    private Vector2 defaultFocusSize;
    private Vector2 handFromAnchor;
    private Vector2 handFromOffset;

    void OnEnable()
    {
        levelManager = LevelManager.Ins;
        handColor = handIcon.color;
        defaultFocusSize = focusIcon.rectTransform.sizeDelta;
    }

    void LateUpdate()
    {
        if (!tutorialRoot.activeSelf) return;
        if (!transition.IsClosing && levelManager.CurrentLevel.ConsumeTutorialAdvance()) OnAdvanceInput();
        // The entrance waits for the loading cover, so the player sees all of it.
        if (!LoadingManager.Ins.IsLoading && GameManager.IsState(GameState.Gameplay))
            transition.Tick(Time.unscaledDeltaTime);
        if (!transition.IsClosing) AnimatePage();
        else if (!transition.IsPlaying) tutorialRoot.SetActive(false);
    }

    // A tap while something is still moving only finishes the movement.
    private void OnAdvanceInput()
    {
        if (transition.IsPlaying) transition.Skip();
        else Advance();
    }

    private void AnimatePage()
    {
        RefreshFocus();
        AnimateFocus();
        if (transition.HandTravel >= 1f) AnimateHand();
    }

    // Starts the level's pages from the first one, if it has any and the shark has not moved.
    public void Refresh()
    {
        levelManager.CurrentLevel.SetTutorialLock(false);
        pages = GameplayIntroPages.For(levelManager.CurrentLevelNumber);
        bool shouldShow = pages.Length > 0 && !levelManager.HasPlayerMoved;
        tutorialRoot.SetActive(shouldShow);
        if (!shouldShow) return;
        levelManager.CurrentLevel.SetTutorialLock(true);
        pageIndex = 0;
        ShowPage();
        transition.Open();
        RefreshFocus();
    }

    public void Hide()
    {
        tutorialRoot.SetActive(false);
        levelManager.CurrentLevel.SetTutorialLock(false);
    }

    // The last page lets the player move at once, while the tutorial fades away.
    private void Advance()
    {
        if (pageIndex == pages.Length - 1)
        {
            levelManager.CurrentLevel.SetTutorialLock(false);
            transition.Close();
            return;
        }
        handFromAnchor = handIcon.rectTransform.anchorMin;
        handFromOffset = handIcon.rectTransform.anchoredPosition;
        pageIndex++;
        ShowPage();
        transition.Turn();
        RefreshFocus();
    }

    private void ShowPage()
    {
        dialogueText.text = pages[pageIndex].Message;
        animationTime = 0f;
        handIcon.color = handColor;
    }

    private void RefreshFocus()
    {
        TutorialFocusData focus = levelManager.GetTutorialFocus(pages[pageIndex].Focus);
        Vector2 anchor = PortraitScreen.ToFrameNormalized(focus.ScreenPosition);
        PlaceHand(anchor);
        TutorialHandMotion.PlaceAtAnchor(focusIcon.rectTransform, anchor, Vector2.zero);
        focusIcon.rectTransform.sizeDelta = FocusSize(focus);
        focusIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, focus.RotationDegrees);
        focusIcon.sprite = focus.Sprite;
        focusIcon.color = focus.Color;
    }

    // Between pages only the hand travels; the highlight appears where it belongs.
    private void PlaceHand(Vector2 target)
    {
        float travel = transition.HandTravel;
        TutorialHandMotion.PlaceAtAnchor(handIcon.rectTransform,
            Vector2.Lerp(handFromAnchor, target, travel),
            Vector2.Lerp(handFromOffset, handOffset, travel));
    }

    private void AnimateFocus()
    {
        float wave = (Mathf.Sin(Time.unscaledTime * 4f) + 1f) * 0.5f;
        float pulse = 1f + wave * focusPulse;
        focusIcon.rectTransform.localScale = Vector3.one * (pulse * transition.FocusScale);
    }

    // The hand swipes over the mother shark, and points at everything else.
    private void AnimateHand()
    {
        if (transition.HandStarted) animationTime += Time.unscaledDeltaTime;
        if (pages[pageIndex].Focus == TutorialFocusKind.Player)
            TutorialHandMotion.Swipe(handIcon, handColor, handOffset, swipeDistance,
                animationTime, animationDuration, repeatDelay);
        else TutorialHandMotion.Point(handIcon, handColor, handOffset, animationTime);
    }

    // Tiles report their size in screen pixels; convert to canvas units.
    private Vector2 FocusSize(TutorialFocusData focus)
    {
        if (focus.ScreenSize == Vector2.zero) return defaultFocusSize;
        float canvasPerPixel = ((RectTransform)tutorialRoot.transform).rect.width
            / PortraitScreen.FrameRect.width;
        return focus.ScreenSize * canvasPerPixel;
    }
}
