using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reminds the player of unopened chests: a count on the Gift tab, and on Home a chat-head
// bubble that slides in from the right edge and wiggles now and then. Both are gone while
// there are no chests.
public sealed class MenuChestNotice : MonoBehaviour
{
    private const float SLIDE_SECONDS = 0.6f;
    private const float WIGGLE_EVERY = 3f;
    private const float WIGGLE_SECONDS = 0.5f;

    [SerializeField] private MenuNavigationController navigation;
    [SerializeField] private GameObject tabDot;
    [SerializeField] private TMP_Text tabCount;
    [SerializeField] private RectTransform bubble;
    [SerializeField] private Button bubbleButton;
    [SerializeField] private TMP_Text bubbleCount;
    [SerializeField] private float shownX = -140f;
    [SerializeField] private float hiddenX = 180f;
    private Action opened;
    private int chests;
    private float shownFor;

    public void Initialize(Action onOpen)
    {
        opened = onOpen;
        bubbleButton.onClick.AddListener(Open);
    }

    void OnDestroy()
    {
        bubbleButton.onClick.RemoveListener(Open);
    }

    // Coming back to the menu slides the bubble in again.
    void OnEnable()
    {
        shownFor = 0f;
    }

    public void Refresh()
    {
        chests = MenuPlayerProgress.Chests;
        tabDot.SetActive(chests > 0);
        tabCount.text = chests.ToString();
        bubbleCount.text = chests.ToString();
    }

    void Update()
    {
        bool visible = chests > 0 && navigation.CurrentTab == MenuTabId.Home
            && !LoadingManager.Ins.IsLoading;
        bubble.gameObject.SetActive(visible);
        shownFor = visible ? shownFor + Time.unscaledDeltaTime : 0f;
        if (visible) Animate();
    }

    private void Animate()
    {
        float slide = Mathf.Clamp01(shownFor / SLIDE_SECONDS);
        float x = Mathf.LerpUnclamped(hiddenX, shownX, EaseOutBack(slide));
        bubble.anchoredPosition = new Vector2(x, bubble.anchoredPosition.y);
        float beat = Mathf.Repeat(shownFor, WIGGLE_EVERY);
        bool wiggling = shownFor > WIGGLE_EVERY && beat < WIGGLE_SECONDS;
        float angle = wiggling ? Mathf.Sin(beat * 25f) * 11f : 0f;
        bubble.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Open() => opened();

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
