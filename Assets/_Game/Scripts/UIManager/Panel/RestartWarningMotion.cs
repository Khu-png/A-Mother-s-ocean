using System.Collections;
using UnityEngine;

// Pops a warning dialog up: the plain warning, or the purchase dialog, each sitting where
// the prefab put it.
public sealed class RestartWarningMotion : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform dialog;
    [SerializeField] private RectTransform purchaseDialog;
    [SerializeField, Min(0.01f)] private float duration = 0.24f;
    [SerializeField, Min(0f)] private float startOffset = 110f;
    [SerializeField, Range(0.5f, 1f)] private float startScale = 0.78f;
    private RectTransform shown;
    private Vector2 dialogHome;
    private Vector2 purchaseHome;
    private Vector3 dialogScale;
    private Vector3 purchaseScale;
    private Coroutine opening;
    private bool initialized;

    public bool IsVisible => gameObject.activeSelf;

    void OnDisable()
    {
        opening = null;
    }

    public void Show(bool purchase)
    {
        Initialize();
        shown = purchase ? purchaseDialog : dialog;
        dialog.gameObject.SetActive(!purchase);
        purchaseDialog.gameObject.SetActive(purchase);
        group.alpha = 0f;
        shown.anchoredPosition = Home + Vector2.down * startOffset;
        shown.localScale = HomeScale * startScale;
        gameObject.SetActive(true);
        opening = StartCoroutine(AnimateOpen());
    }

    // Puts both dialogs back where the prefab had them, whichever one was showing.
    public void Hide()
    {
        Initialize();
        if (opening != null) StopCoroutine(opening);
        opening = null;
        group.alpha = 1f;
        dialog.anchoredPosition = dialogHome;
        dialog.localScale = dialogScale;
        purchaseDialog.anchoredPosition = purchaseHome;
        purchaseDialog.localScale = purchaseScale;
        gameObject.SetActive(false);
    }

    private Vector2 Home => shown == purchaseDialog ? purchaseHome : dialogHome;
    private Vector3 HomeScale => shown == purchaseDialog ? purchaseScale : dialogScale;

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        dialogHome = dialog.anchoredPosition;
        dialogScale = dialog.localScale;
        purchaseHome = purchaseDialog.anchoredPosition;
        purchaseScale = purchaseDialog.localScale;
    }

    private IEnumerator AnimateOpen()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float movement = 1f - Mathf.Pow(1f - progress, 3f);
            float bounce = Mathf.Sin(progress * Mathf.PI) * 0.06f;
            group.alpha = progress;
            shown.anchoredPosition = Vector2.LerpUnclamped(
                Home + Vector2.down * startOffset, Home, movement);
            shown.localScale = HomeScale * Mathf.Lerp(startScale, 1f, movement)
                * (1f + bounce);
            yield return null;
        }
        group.alpha = 1f;
        shown.anchoredPosition = Home;
        shown.localScale = HomeScale;
        opening = null;
    }
}
