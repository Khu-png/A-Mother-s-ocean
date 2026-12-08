using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "New power-up" page shown at the start of the level that opens one, before the tutorial
// pages. It uses the purchase dialog's look and hands over the free ones.
public sealed class PowerUpUnlockPopup : MonoBehaviour
{
    [SerializeField] private MenuCatalog catalog;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform dialog;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text amount;
    [SerializeField] private PowerUpSlot[] slots;
    [SerializeField, Min(0.01f)] private float openDuration = 0.25f;
    [SerializeField, Range(0.5f, 1f)] private float startScale = 0.8f;
    private MenuPowerUpOffer shown;
    private Action closed;

    public bool IsVisible => gameObject.activeSelf;

    // False when there is nothing new to introduce; otherwise onClosed runs after the last page.
    public bool TryShow(Action onClosed)
    {
        if (!TryFindNext(out MenuPowerUpOffer next)) return false;
        closed = onClosed;
        Present(next);
        return true;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void OnClickTry()
    {
        SoundManager.Ins.PlayButtonSound();
        foreach (PowerUpSlot slot in slots)
            if (slot.PowerUp == shown.Id) slot.ShowHint();
        if (TryFindNext(out MenuPowerUpOffer next))
        {
            Present(next);
            return;
        }
        Hide();
        closed();
    }

    // The one that opens first is introduced first.
    private bool TryFindNext(out MenuPowerUpOffer next)
    {
        next = null;
        bool found = false;
        foreach (MenuPowerUpOffer offer in catalog.PowerUps)
        {
            if (!PowerUpUnlocks.NeedsIntro(offer)) continue;
            if (found && offer.UnlockLevel >= next.UnlockLevel) continue;
            next = offer;
            found = true;
        }
        return found;
    }

    private void Present(MenuPowerUpOffer offer)
    {
        shown = offer;
        PowerUpUnlocks.Introduce(offer);
        foreach (PowerUpSlot slot in slots) slot.Refresh();
        bool hammer = offer.Id == MenuPowerUpId.Hammer;
        title.text = hammer ? "HAMMER" : "TIME FREEZE";
        description.text = hammer ? "NEW! Break any rock on the board"
            : "NEW! Stop the clock for 30 seconds";
        icon.sprite = offer.Icon;
        amount.text = $"x{offer.FreeOnUnlock}";
        gameObject.SetActive(true);
        StartCoroutine(PopIn());
    }

    private IEnumerator PopIn()
    {
        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / openDuration);
            group.alpha = progress;
            float bounce = Mathf.Sin(progress * Mathf.PI) * 0.06f;
            dialog.localScale = Vector3.one * (Mathf.Lerp(startScale, 1f, progress) + bounce);
            yield return null;
        }
        dialog.localScale = Vector3.one;
    }
}
