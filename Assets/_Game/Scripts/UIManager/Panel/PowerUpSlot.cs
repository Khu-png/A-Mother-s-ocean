using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One power-up button on the gameplay screen: its count, its locked look until the level that
// opens it, and the pointing hand shown right after it has been introduced.
public sealed class PowerUpSlot : MonoBehaviour
{
    private const float HINT_BOB = 14f;
    private const float HINT_SPEED = 6f;
    [SerializeField] private MenuCatalog catalog;
    [SerializeField] private MenuPowerUpId powerUp;
    [SerializeField] private Button button;
    [SerializeField] private Image face;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private GameObject countBadge;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private TMP_Text unlockText;
    [SerializeField] private RectTransform hint;
    [SerializeField] private Image hintImage;
    [SerializeField] private GameObject tutorialRoot;
    [SerializeField] private PowerUpNotice notice;
    [SerializeField] private Color lockedTint = new Color(0.45f, 0.5f, 0.55f, 1f);
    private Vector2 hintHome;
    private bool hinting;

    public MenuPowerUpId PowerUp => powerUp;

    void Awake()
    {
        hintHome = hint.anchoredPosition;
    }

    void OnDisable()
    {
        StopHint();
    }

    // The hand waits while tutorial pages are up, and leaves once the shark swims off.
    void Update()
    {
        if (!hinting) return;
        if (LevelManager.Ins.HasPlayerMoved)
        {
            StopHint();
            return;
        }
        hintImage.enabled = !tutorialRoot.activeInHierarchy;
        float bob = Mathf.Sin(Time.unscaledTime * HINT_SPEED) * HINT_BOB;
        hint.anchoredPosition = hintHome + Vector2.up * bob;
    }

    public void Refresh()
    {
        MenuPowerUpOffer offer = catalog.GetPowerUp(powerUp);
        bool locked = !PowerUpUnlocks.IsUnlocked(offer);
        face.color = locked ? lockedTint : Color.white;
        icon.color = locked ? lockedTint : Color.white;
        countBadge.SetActive(!locked);
        lockIcon.SetActive(locked);
        unlockText.gameObject.SetActive(locked);
        unlockText.text = $"LV {offer.UnlockLevel}";
        countText.text = PowerUpCounts.Label(powerUp);
    }

    public void ShowHint()
    {
        hinting = true;
        hint.gameObject.SetActive(true);
    }

    // True when the tap cannot use the power-up: it says why, or offers the shop's pack.
    public bool TryExplain(string emptyMessage, System.Action onPurchased)
    {
        StopHint();
        MenuPowerUpOffer offer = catalog.GetPowerUp(powerUp);
        if (!PowerUpUnlocks.IsUnlocked(offer))
        {
            ShowNotice($"Unlocks at level {offer.UnlockLevel}");
            return true;
        }
        if (PowerUpCounts.CanUse(powerUp)) return false;
        Gameplay gameplay = UIManager.Ins.GetUI<Gameplay>();
        if (!gameplay.TryOfferPowerUp(powerUp, icon.sprite, onPurchased)) ShowNotice(emptyMessage);
        return true;
    }

    public void ShowNotice(string message)
    {
        notice.Show((RectTransform)button.transform, message);
    }

    private void StopHint()
    {
        hinting = false;
        hint.gameObject.SetActive(false);
    }
}
