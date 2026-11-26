using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameplayLifeWarning : MonoBehaviour
{
    private enum WarningAction { Restart, MainMenu, BuyPowerUp }

    [SerializeField] private RestartWarningMotion motion;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text message;
    [SerializeField] private TMP_Text confirmLabel;
    [SerializeField] private MenuCatalog catalog;
    [SerializeField] private GameObject coinPanel;
    [SerializeField] private TMP_Text coinText;
    // The purchase dialog is laid out in the prefab, on stretched anchors; the code only fills
    // in its words, its picture and its colours.
    [Header("Purchase dialog")]
    [SerializeField] private TMP_Text purchaseTitle;
    [SerializeField] private TMP_Text purchaseDescription;
    [SerializeField] private Image purchaseIcon;
    [SerializeField] private TMP_Text purchaseAmount;
    [SerializeField] private TMP_Text purchasePrice;
    [SerializeField] private Image buyBack;
    [SerializeField] private Image buyFace;
    [SerializeField] private Color affordableBack = new Color(0.15f, 0.43f, 0.12f, 1f);
    [SerializeField] private Color affordableFace = new Color(0.42f, 0.82f, 0.28f, 1f);
    [SerializeField] private Color unaffordableBack = new Color(0.3f, 0.33f, 0.38f, 1f);
    [SerializeField] private Color unaffordableFace = new Color(0.62f, 0.66f, 0.72f, 1f);
    private WarningAction pendingAction;
    private MenuPowerUpOffer pendingOffer;
    private Action powerUpPurchased;

    public bool IsVisible => motion.IsVisible;

    public void ShowRestart()
    {
        pendingAction = WarningAction.Restart;
        Show("RESTART LEVEL?");
    }

    public void ShowMainMenu()
    {
        pendingAction = WarningAction.MainMenu;
        Show("RETURN TO MENU?");
    }

    // Offers the shop's price for one pack; false when the shop is closed.
    public bool TryShowPowerUpPurchase(MenuPowerUpId id, Sprite icon, Action onPurchased)
    {
        if (!catalog.PurchasesEnabled) return false;
        pendingAction = WarningAction.BuyPowerUp;
        pendingOffer = catalog.GetPowerUp(id);
        powerUpPurchased = onPurchased;
        bool canAfford = MenuPlayerProgress.Coins >= pendingOffer.Price;
        purchaseTitle.text = id.ToString().ToUpperInvariant();
        purchaseDescription.text = canAfford ? Description(id) : "<color=#E04848>NOT ENOUGH COINS</color>";
        purchaseIcon.sprite = icon;
        purchaseAmount.text = $"x{pendingOffer.Amount}";
        purchasePrice.text = pendingOffer.Price.ToString();
        buyBack.color = canAfford ? affordableBack : unaffordableBack;
        buyFace.color = canAfford ? affordableFace : unaffordableFace;
        ShowPopup(true, true);
        return true;
    }

    public void Confirm()
    {
        HidePopup();
        if (pendingAction == WarningAction.BuyPowerUp)
        {
            CompletePowerUpPurchase();
            return;
        }
        if (OffersHeart) MenuPlayerProgress.TryBuyLife(catalog.HeartPrice);
        if (MenuPlayerProgress.Lives == 0 || !MenuPlayerProgress.TrySpendLife())
        {
            GameManager.Ins.OnInit();
            return;
        }

        if (pendingAction == WarningAction.Restart)
            LevelManager.Ins.OnRestart();
        else
            GameManager.Ins.OnInit();
    }

    public void Cancel()
    {
        HidePopup();
        if (pendingAction == WarningAction.MainMenu)
            UIManager.Ins.OpenUI<Pause>();
        else
            GameManager.ChangeState(GameState.Gameplay);
    }

    // Restarting with no hearts left sells one heart at the shop price first.
    private bool OffersHeart => pendingAction == WarningAction.Restart
        && MenuPlayerProgress.Lives == 0 && catalog.PurchasesEnabled
        && MenuPlayerProgress.Coins >= catalog.HeartPrice;

    private static string Description(MenuPowerUpId id)
    {
        return id == MenuPowerUpId.Hammer ? "Break any rock on the board" : "Stop the clock for 30 seconds";
    }

    private void CompletePowerUpPurchase()
    {
        bool purchased = MenuPlayerProgress.TryBuyPowerUp(pendingOffer);
        GameManager.ChangeState(GameState.Gameplay);
        if (purchased) powerUpPurchased();
    }

    private void Show(string warningTitle)
    {
        bool hasLife = MenuPlayerProgress.Lives > 0;
        title.text = warningTitle;
        message.text = hasLife ? "THIS WILL COST 1 HEART"
            : OffersHeart ? $"BUY 1 HEART FOR {catalog.HeartPrice} COINS" : "NO HEARTS LEFT";
        confirmLabel.text = pendingAction == WarningAction.Restart && (hasLife || OffersHeart)
            ? (hasLife ? "RESTART" : "BUY HEART")
            : "MAIN MENU";
        ShowPopup(false, pendingAction == WarningAction.Restart && !hasLife && catalog.PurchasesEnabled);
    }

    // The wallet sits above the popup whenever the player is being asked to spend coins.
    private void ShowPopup(bool purchase, bool showCoins)
    {
        coinPanel.SetActive(showCoins);
        coinText.text = MenuPlayerProgress.Coins.ToString();
        motion.Show(purchase);
    }

    private void HidePopup()
    {
        coinPanel.SetActive(false);
        motion.Hide();
    }
}
