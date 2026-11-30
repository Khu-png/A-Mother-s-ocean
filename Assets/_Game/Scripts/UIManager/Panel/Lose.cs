using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class Lose : UICanvas
{
    [SerializeField] private Button replayButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text replayLabel;
    [SerializeField] private MenuCatalog catalog;
    [SerializeField] private LoseMotion motion;
    [SerializeField] private HeartBreak heartBreak;
    private const float REFRESH_SECONDS = 0.5f;
    private float nextRefresh;
    private bool leaving;

    public override void Open()
    {
        base.Open();
        leaving = false;
        heartBreak.Hide();
        replayButton.interactable = true;
        RefreshLabels();
        motion.Play();
        SoundManager.Ins.PlaySound(GameConstants.LOSE_SOUND);
        VibrationSettings.Vibrate(HapticStrength.Heavy);
    }

    // With no hearts the next one is counted down, and the screen changes when it arrives.
    // While leaving, the labels stay as they were when the button was pressed.
    void Update()
    {
        if (!leaving && Time.unscaledTime >= nextRefresh) RefreshLabels();
    }

    private void RefreshLabels()
    {
        nextRefresh = Time.unscaledTime + REFRESH_SECONDS;
        bool hasLife = MenuPlayerProgress.Lives > 0;
        titleText.text = hasLife ? "OUT OF TIME"
            : $"NO HEARTS LEFT\n<size=50%>NEXT HEART {HeartRegen.Countdown}</size>";
        replayLabel.text = hasLife ? "REPLAY -1"
            : CanBuyHeart ? $"BUY HEART {catalog.HeartPrice}" : "MAIN MENU";
    }

    // With no hearts, replay sells one at the shop price when it is affordable.
    private bool CanBuyHeart => catalog.PurchasesEnabled
        && MenuPlayerProgress.Coins >= catalog.HeartPrice;

    public void OnClickReplay()
    {
        SoundManager.Ins.PlayButtonSound();
        if (MenuPlayerProgress.Lives == 0 && CanBuyHeart)
            MenuPlayerProgress.TryBuyLife(catalog.HeartPrice);
        if (MenuPlayerProgress.Lives == 0)
        {
            GameManager.Ins.OnInit();
            return;
        }
        if (!MenuPlayerProgress.TrySpendLife()) return;
        // The level restarts once the spent heart has broken.
        leaving = true;
        heartBreak.Play(LevelManager.Ins.OnReplay);
    }

    public void OnClickMainMenu()
    {
        SoundManager.Ins.PlayButtonSound();
        GameManager.Ins.OnInit();
    }
}
