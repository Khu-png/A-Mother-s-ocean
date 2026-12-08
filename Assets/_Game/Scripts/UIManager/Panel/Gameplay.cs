using UnityEngine;
using TMPro;
using UnityEngine.Serialization;

public class Gameplay : UICanvas
{
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private SpriteRenderer oceanBackground;
    [SerializeField] private LevelBackgroundSet backgrounds;
    [FormerlySerializedAs("tutorial")]
    [SerializeField] private GameObject tutorialRoot;
    [SerializeField] private GameplayTutorial tutorialController;
    [SerializeField] private GameObject[] winHiddenElements;
    [SerializeField] private GameplayLifeWarning lifeWarning;
    [SerializeField] private GameplayTimeWarning timeWarning;
    [SerializeField] private LevelIntroBanner introBanner;
    [SerializeField] private PowerUpUnlockPopup unlockPopup;
    [Header("Target Counter")]
    [SerializeField] private RectTransform targetCounterTransform;
    [SerializeField] private TextMeshProUGUI targetCounterText;
    [SerializeField] private RectTransform targetCounterIcon;
    [SerializeField] private Color targetCounterFlashColor = new Color(1f, 0.78f, 0.2f, 1f);
    [SerializeField, Min(0.01f)] private float targetCounterFlashDuration = 0.28f;
    [SerializeField] private float targetCounterFlashScale = 0.16f;
    private LevelManager levelManager;
    private Sprite loadedBackground;
    private string loadedBackgroundPath;
    private Vector3 targetCounterBaseScale;
    private Color targetCounterBaseColor;
    private float targetCounterFlashTimer;
    private int displayedCollected;

    void LateUpdate()
    {
        if (oceanBackground != null && LevelManager.Ins != null)
            LevelManager.Ins.FitGameplayBackground(oceanBackground);
        levelManager.CurrentLevel.TargetCounterScreenPosition =
            RectTransformUtility.WorldToScreenPoint(null, targetCounterIcon.position);
        AnimateTargetCounter();
    }

    void OnEnable()
    {
        levelManager = LevelManager.Ins;
        levelManager.TargetProgressChanged += RefreshTargetCounter;
        levelManager.CurrentLevel.TargetDelivered += HandleTargetDelivered;
        levelManager.MissingTargetsBlocked += FlashTargetCounter;
        levelManager.TimeChanged += RefreshTimer;
        InitializeTargetCounter();
    }

    void OnDisable()
    {
        if (levelManager != null) levelManager.TargetProgressChanged -= RefreshTargetCounter;
        if (levelManager != null) levelManager.CurrentLevel.TargetDelivered -= HandleTargetDelivered;
        if (levelManager != null) levelManager.MissingTargetsBlocked -= FlashTargetCounter;
        if (levelManager != null) levelManager.TimeChanged -= RefreshTimer;
        ResetTargetCounter();
        timeWarning.Hide();
    }

    public override void Open()
    {
        base.Open();
        foreach (GameObject element in winHiddenElements) element.SetActive(true);
        ApplyLevelBackground();
        RefreshTutorial();
    }

    // Only the current background stays in memory; Open runs behind the loading cover.
    private void ApplyLevelBackground()
    {
        oceanBackground.sortingOrder = RenderOrder.BACKGROUND;
        string path = backgrounds.PathForLevel(levelManager.CurrentLevelNumber);
        if (path == loadedBackgroundPath) return;
        Sprite next = Resources.Load<Sprite>(path);
        if (next == null) throw GameErrors.Create(GameError.BackgroundMissing, $"Background '{path}' is missing from Resources.");
        oceanBackground.sprite = next;
        if (loadedBackground != null) Resources.UnloadAsset(loadedBackground.texture);
        loadedBackground = next;
        loadedBackgroundPath = path;
    }

    public void HideWinHud()
    {
        foreach (GameObject element in winHiddenElements) element.SetActive(false);
        tutorialController.Hide();
        introBanner.Hide();
        unlockPopup.Hide();
        timeWarning.Hide();
    }

    private void RefreshTutorial()
    {
        if (levelText != null)
            levelText.text = $"Level {levelManager.CurrentLevelNumber:00}";
        StartLevelIntro();
        displayedCollected = levelManager.CollectedTargetCount;
        RefreshTargetCounter(levelManager.CollectedTargetCount, levelManager.TotalTargetCount);
        RefreshTimer(levelManager.RemainingTime);
    }

    // Hard levels announce themselves first; the tutorial pages follow the banner.
    private void StartLevelIntro()
    {
        LevelDifficulty difficulty = levelManager.CurrentDifficulty;
        if (difficulty == LevelDifficulty.Easy || levelManager.HasPlayerMoved)
        {
            introBanner.Hide();
            ShowIntroPages();
            return;
        }
        tutorialController.Hide();
        levelManager.CurrentLevel.SetTutorialLock(true);
        introBanner.Play(difficulty, ShowIntroPages);
    }

    // A newly opened power-up is introduced first; the level's tutorial pages follow it.
    private void ShowIntroPages()
    {
        unlockPopup.Hide();
        tutorialController.Hide();
        if (unlockPopup.TryShow(tutorialController.Refresh))
        {
            levelManager.CurrentLevel.SetTutorialLock(true);
            return;
        }
        tutorialController.Refresh();
    }

    private void InitializeTargetCounter()
    {
        targetCounterBaseScale = targetCounterTransform.localScale;
        targetCounterBaseColor = targetCounterText.color;
        ResetTargetCounter();
    }

    // A rescued baby only counts once it reaches the panel (HandleTargetDelivered);
    // undoing a rescue lowers the number straight away.
    private void RefreshTargetCounter(int collected, int total)
    {
        if (collected < displayedCollected) displayedCollected = collected;
        targetCounterText.text = $"{displayedCollected}/{total}";
    }

    private void HandleTargetDelivered()
    {
        displayedCollected = Mathf.Min(displayedCollected + 1, levelManager.CollectedTargetCount);
        targetCounterText.text = $"{displayedCollected}/{levelManager.TotalTargetCount}";
        FlashTargetCounter();
    }

    private void FlashTargetCounter()
    {
        targetCounterFlashTimer = targetCounterFlashDuration;
    }

    private void AnimateTargetCounter()
    {
        if (targetCounterFlashTimer <= 0f) return;
        targetCounterFlashTimer = Mathf.Max(0f,
            targetCounterFlashTimer - Time.unscaledDeltaTime);
        float progress = 1f - targetCounterFlashTimer / targetCounterFlashDuration;
        float pulse = Mathf.Sin(progress * Mathf.PI);
        targetCounterTransform.localScale = targetCounterBaseScale
            * (1f + pulse * targetCounterFlashScale);
        targetCounterText.color = Color.Lerp(targetCounterBaseColor,
            targetCounterFlashColor, pulse);
        if (targetCounterFlashTimer <= 0f) ResetTargetCounter();
    }

    private void ResetTargetCounter()
    {
        targetCounterFlashTimer = 0f;
        targetCounterTransform.localScale = targetCounterBaseScale;
        targetCounterText.color = targetCounterBaseColor;
    }

    private void RefreshTimer(float seconds)
    {
        int totalSeconds = Mathf.CeilToInt(seconds);
        timerText.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        timeWarning.Refresh(seconds);
    }

    public void OnClickPause()
    {
        SoundManager.Ins.PlayButtonSound();
        GameManager.Ins.OnPause();
    }

    public override void BackKey()
    {
        if (unlockPopup.IsVisible)
        {
            unlockPopup.OnClickTry();
            return;
        }
        if (lifeWarning.IsVisible)
        {
            OnClickCancelRestart();
            return;
        }
        OnClickPause();
    }

    public void OnClickRestart()
    {
        SoundManager.Ins.PlayButtonSound();
        if (!levelManager.HasPlayerMoved)
        {
            levelManager.OnRestart();
            return;
        }
        GameManager.ChangeState(GameState.Pause);
        tutorialController.Hide();
        lifeWarning.ShowRestart();
    }

    public bool TryOfferPowerUp(MenuPowerUpId id, Sprite icon, System.Action onPurchased)
    {
        if (!lifeWarning.TryShowPowerUpPurchase(id, icon, onPurchased)) return false;
        GameManager.ChangeState(GameState.Pause);
        tutorialController.Hide();
        return true;
    }

    public void ShowMainMenuWarning()
    {
        tutorialController.Hide();
        lifeWarning.ShowMainMenu();
    }

    public void OnClickConfirmRestart()
    {
        SoundManager.Ins.PlayButtonSound();
        lifeWarning.Confirm();
    }

    public void OnClickCancelRestart()
    {
        SoundManager.Ins.PlayButtonSound();
        lifeWarning.Cancel();
        tutorialController.Refresh();
    }
}
