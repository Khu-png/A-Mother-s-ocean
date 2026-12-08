using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class Mainmenu : UICanvas
{
    private enum BackgroundMode
    {
        StaticImage,
        Video
    }

    [Header("Menu")]
    [SerializeField] private MenuCatalog catalog;
    [SerializeField] private MenuNavigationController navigation;
    [SerializeField] private MenuGiftPage giftPage;
    [SerializeField] private MenuShopPage shopPage;
    [SerializeField] private MenuSkinPage skinPage;
    [SerializeField] private TMP_Text currentLevelText;
    [SerializeField] private TMP_Text coinAmountText;
    [SerializeField] private TMP_Text energyAmountText;
    [SerializeField] private Button playButton;
    [SerializeField] private MenuNewSkinBadge newSkinBadge;
    [SerializeField] private MenuChestNotice chestNotice;

    [Header("Optional Video Background")]
    [SerializeField] private BackgroundMode backgroundMode;
    [SerializeField] private VideoPlayer backgroundVideo;
    [SerializeField] private RawImage videoImage;
    [SerializeField] private Texture backgroundFallback;
    private const float HEART_REFRESH_SECONDS = 0.5f;
    private bool initialized;
    private float nextHeartRefresh;
    private int shownLives;

    public VideoPlayer BackgroundVideo => backgroundMode == BackgroundMode.Video
        ? backgroundVideo
        : null;
    public MenuTabId CurrentTab => navigation.CurrentTab;

    public override void Open()
    {
        base.Open();
        Refresh();
    }

    void OnEnable()
    {
        if (!initialized) Initialize();
    }

    // Hearts refill over time, so the bar and its countdown are kept current.
    void Update()
    {
        if (Time.unscaledTime < nextHeartRefresh) return;
        int before = shownLives;
        RefreshHearts();
        if (shownLives != before) shopPage.Refresh();
    }

    void OnDestroy()
    {
        playButton.onClick.RemoveListener(OnClickPlay);
    }

    public void ShowBackgroundFallback()
    {
        if (backgroundMode == BackgroundMode.Video) videoImage.texture = backgroundFallback;
    }

    public void ShowVideoBackground()
    {
        if (backgroundMode == BackgroundMode.Video) videoImage.texture = backgroundVideo.targetTexture;
    }

    public void RefreshCoins()
    {
        coinAmountText.text = MenuPlayerProgress.Coins.ToString();
    }

    // Shows a wallet value while collected coins are still on their way.
    public void ShowCoins(int amount)
    {
        coinAmountText.text = amount.ToString();
    }

    public void OnClickPlay()
    {
        SoundManager.Ins.PlayButtonSound();
        LevelManager.Ins.OnPlay();
    }

    public void OnClickResetData()
    {
        SoundManager.Ins.PlayButtonSound();
        LevelManager.Ins.ResetProgress();
        Refresh();
    }

    public void OnClickSettings()
    {
        SoundManager.Ins.PlayButtonSound();
        UIManager.Ins.OpenUI<Settings>();
    }

    public void OnClickGift() => SelectTab(MenuTabId.Gift);
    public void OnClickShop() => SelectTab(MenuTabId.Shop);
    public void OnClickHome() => SelectTab(MenuTabId.Home);
    public void OnClickSkin()
    {
        MenuPlayerProgress.MarkSkinsSeen();
        newSkinBadge.Refresh();
        SelectTab(MenuTabId.Skin);
    }
    public void OnClickTank() => SelectTab(MenuTabId.Tank);

    private void Initialize()
    {
        initialized = true;
        MenuPlayerProgress.Initialize(catalog.DefaultSkinId);
        navigation.Initialize();
        giftPage.Initialize(catalog, RefreshAfterChest);
        shopPage.Initialize(catalog, RefreshAfterPurchase);
        skinPage.Initialize(catalog);
        chestNotice.Initialize(OnClickGift);
        playButton.onClick.AddListener(OnClickPlay);
    }

    private void Refresh()
    {
        currentLevelText.text = LevelManager.Ins.AllLevelsCompleted
            ? "ALL\nCLEAR" : $"LEVEL\n{LevelManager.Ins.NextLevelNumber}";
        RefreshHearts();
        RefreshCoins();
        giftPage.Refresh();
        shopPage.Refresh();
        skinPage.Refresh();
        newSkinBadge.Refresh();
        chestNotice.Refresh();
    }

    private void RefreshHearts()
    {
        nextHeartRefresh = Time.unscaledTime + HEART_REFRESH_SECONDS;
        shownLives = MenuPlayerProgress.Lives;
        energyAmountText.text = shownLives >= MenuPlayerProgress.MaxLives
            ? $"{shownLives} FULL"
            : $"{shownLives}  <size=70%>{HeartRegen.Countdown}</size>";
    }

    private void SelectTab(MenuTabId tab)
    {
        SoundManager.Ins.PlayButtonSound();
        navigation.Select(tab);
    }

    // A chest can give hearts, power-ups or a new skin.
    private void RefreshAfterChest()
    {
        RefreshCoins();
        RefreshHearts();
        shopPage.Refresh();
        skinPage.Refresh();
        newSkinBadge.Refresh();
        chestNotice.Refresh();
    }

    private void RefreshAfterPurchase()
    {
        RefreshCoins();
        RefreshHearts();
        skinPage.Refresh();
    }
}
