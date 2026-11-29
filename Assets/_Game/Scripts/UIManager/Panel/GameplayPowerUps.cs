using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameplayPowerUps : MonoBehaviour
{
    private const float FREEZE_DURATION = 30f;
    private const float HAMMER_DIM_ALPHA = 0.82f;
    [SerializeField] private Button freezeButton;
    [SerializeField] private Button hammerButton;
    [SerializeField] private TMP_Text freezeCountText;
    [SerializeField] private TMP_Text hammerCountText;
    [SerializeField] private RectTransform uiRoot;
    [SerializeField] private RectTransform freezeIconHome;
    [SerializeField] private RectTransform freezeIcon;
    [SerializeField] private Image freezeIconImage;
    [SerializeField] private RectTransform hammerIconHome;
    [SerializeField] private RectTransform hammerIcon;
    [SerializeField] private Image hammerIconImage;
    [SerializeField] private PowerUpFeedbackGraphic feedbackGraphic;
    [SerializeField] private HammerImpactGraphic hammerImpactGraphic;
    [SerializeField] private CanvasGroup hammerSelectionDim;
    [SerializeField] private HammerSelectionOverlayGraphic hammerSelectionOverlay;
    [SerializeField] private PowerUpNotice notice;
    private readonly List<Vector2> hammerTargetPositions = new();
    private PowerUpIconMotion.HomeState freezeHomeState;
    private PowerUpIconMotion.HomeState hammerHomeState;
    private Coroutine freezeIntroRoutine;
    private Coroutine hammerRoutine;
    private bool hammerSelecting;
    private bool freezeVisualActive;
    private bool wasPlaying;

    void Awake()
    {
        freezeHomeState = PowerUpIconMotion.Capture(freezeIcon, freezeIconImage);
        hammerHomeState = PowerUpIconMotion.Capture(hammerIcon, hammerIconImage);
        feedbackGraphic.raycastTarget = false;
    }

    void OnEnable()
    {
        LevelManager.Ins.FreezeChanged += OnFreezeChanged;
        LevelManager.Ins.FreezeEnded += OnFreezeEnded;
        LevelManager.Ins.HammerTargetSelected += OnHammerTargetSelected;
        freezeVisualActive = false;
        hammerSelectionDim.alpha = 0f;
        hammerSelectionOverlay.Hide();
        feedbackGraphic.ResetFeedback();
        hammerImpactGraphic.ResetImpact();
        RestoreIcons();
        wasPlaying = GameManager.IsState(GameState.Gameplay);
        RefreshButtons();
    }

    void Update()
    {
        bool playing = GameManager.IsState(GameState.Gameplay);
        // The board drops the selection when something else is tapped; pausing drops it too.
        if (hammerSelecting && (!playing || !LevelManager.Ins.CurrentLevel.IsHammerSelecting))
            CancelHammerSelection();
        // Buttons switched off while paused come back with the game.
        if (playing != wasPlaying)
        {
            wasPlaying = playing;
            RefreshButtons();
        }
        UpdateHammerSelectionDim();
    }

    void OnDisable()
    {
        LevelManager.Ins.FreezeChanged -= OnFreezeChanged;
        LevelManager.Ins.FreezeEnded -= OnFreezeEnded;
        LevelManager.Ins.HammerTargetSelected -= OnHammerTargetSelected;
        LevelManager.Ins.CancelHammerSelection();
        if (freezeIntroRoutine != null) StopCoroutine(freezeIntroRoutine);
        if (hammerRoutine != null) StopCoroutine(hammerRoutine);
        freezeIntroRoutine = null;
        hammerRoutine = null;
        hammerSelecting = false;
        freezeVisualActive = false;
        hammerSelectionDim.alpha = 0f;
        hammerSelectionOverlay.Hide();
        RestoreIcons();
        feedbackGraphic.ResetFeedback();
        hammerImpactGraphic.ResetImpact();
    }

    public void OnClickFreeze()
    {
        SoundManager.Ins.PlayButtonSound();
        if (OfferIfEmpty(MenuPowerUpId.Freeze, freezeButton, "No freezes left!")) return;
        if (LevelManager.Ins.IsTimeFrozen) ShowNotice(freezeButton, "Time is already frozen");
        if (!LevelManager.Ins.CanActivateFreeze()) return;
        SoundManager.Ins.PlaySound(GameConstants.FREEZE_SOUND);
        DisableButtons();
        freezeIntroRoutine = StartCoroutine(PlayFreezeIntro());
    }

    public void OnClickHammer()
    {
        SoundManager.Ins.PlayButtonSound();
        if (OfferIfEmpty(MenuPowerUpId.Hammer, hammerButton, "No hammers left!")) return;
        if (!LevelManager.Ins.CurrentLevel.HasBlocks) ShowNotice(hammerButton, "No blocks to smash");
        if (!LevelManager.Ins.BeginHammerSelection()) return;
        hammerSelecting = true;
        ShowHammerTargets();
        DisableButtons();
    }

    private IEnumerator PlayFreezeIntro()
    {
        yield return PowerUpIconMotion.FreezeIntro(freezeIcon, freezeIconImage, uiRoot);
        if (!GameManager.IsState(GameState.Gameplay))
        {
            RestoreFreezeIcon();
            freezeIntroRoutine = null;
            yield break;
        }
        MenuPlayerProgress.TryUsePowerUp(MenuPowerUpId.Freeze);
        LevelManager.Ins.ActivateFreeze(FREEZE_DURATION);
        RestoreFreezeIcon();
        freezeIntroRoutine = null;
        RefreshButtons();
    }

    private void OnFreezeChanged(float remaining, float duration)
    {
        if (!freezeVisualActive)
        {
            freezeVisualActive = true;
            feedbackGraphic.BeginFreeze();
        }
        feedbackGraphic.SetFreezeProgress(remaining / duration);
    }

    private void OnFreezeEnded()
    {
        freezeVisualActive = false;
        feedbackGraphic.EndFreeze();
        RefreshButtons();
    }

    private void OnHammerTargetSelected(BlockTile target, Vector2 screenPosition)
    {
        hammerSelecting = false;
        hammerSelectionOverlay.Hide();
        MenuPlayerProgress.TryUsePowerUp(MenuPowerUpId.Hammer);
        RefreshCounts();
        hammerRoutine = StartCoroutine(PlayHammer(target, screenPosition));
    }

    private IEnumerator PlayHammer(BlockTile target, Vector2 screenPosition)
    {
        Vector2 destination = PowerUpIconMotion.LocalPoint(uiRoot, screenPosition);
        SoundManager.Ins.PlaySound(GameConstants.HAMMER_SOUND);
        yield return PowerUpIconMotion.HammerStrike(hammerIcon, uiRoot, destination);
        hammerImpactGraphic.Play(destination);
        LevelManager.Ins.ResolveHammerTarget(target);
        yield return PowerUpIconMotion.HammerRetreat(hammerIcon);
        RestoreHammerIcon();
        hammerRoutine = null;
        RefreshButtons();
    }

    private void CancelHammerSelection()
    {
        hammerSelecting = false;
        hammerSelectionOverlay.Hide();
        LevelManager.Ins.CancelHammerSelection();
        RefreshButtons();
    }

    private void DisableButtons()
    {
        freezeButton.interactable = false;
        hammerButton.interactable = false;
    }

    private void UpdateHammerSelectionDim()
    {
        float target = hammerSelecting ? HAMMER_DIM_ALPHA : 0f;
        hammerSelectionDim.alpha = Mathf.MoveTowards(hammerSelectionDim.alpha,
            target, Time.unscaledDeltaTime * 5f);
    }

    private void ShowHammerTargets()
    {
        LevelManager.Ins.FillHammerTargetScreenPositions(hammerTargetPositions);
        for (int i = 0; i < hammerTargetPositions.Count; i++)
            hammerTargetPositions[i] = PowerUpIconMotion.LocalPoint(uiRoot,
                hammerTargetPositions[i]);
        hammerSelectionOverlay.Show(hammerTargetPositions);
    }

    private void RefreshButtons()
    {
        RefreshCounts();
        bool free = GameManager.IsState(GameState.Gameplay)
            && freezeIntroRoutine == null && hammerRoutine == null && !hammerSelecting;
        // Buttons stay tappable when empty so the tap can explain why nothing happens.
        freezeButton.interactable = free;
        hammerButton.interactable = free;
    }

    private void RefreshCounts()
    {
        freezeCountText.text = PowerUpCounts.Label(MenuPowerUpId.Freeze);
        hammerCountText.text = PowerUpCounts.Label(MenuPowerUpId.Hammer);
    }

    private void ShowNotice(Button button, string message)
    {
        notice.Show((RectTransform)button.transform, message);
    }

    // An empty power-up offers the shop's pack; the notice stays when the shop is closed.
    private bool OfferIfEmpty(MenuPowerUpId id, Button button, string emptyMessage)
    {
        if (PowerUpCounts.CanUse(id)) return false;
        Gameplay gameplay = UIManager.Ins.GetUI<Gameplay>();
        Sprite icon = id == MenuPowerUpId.Hammer ? hammerIconImage.sprite : freezeIconImage.sprite;
        if (!gameplay.TryOfferPowerUp(id, icon, RefreshButtons)) ShowNotice(button, emptyMessage);
        return true;
    }

    private void RestoreIcons()
    {
        RestoreFreezeIcon();
        RestoreHammerIcon();
    }

    private void RestoreFreezeIcon()
    {
        PowerUpIconMotion.Restore(freezeIcon, freezeIconImage,
            freezeIconHome, freezeHomeState);
    }

    private void RestoreHammerIcon()
    {
        PowerUpIconMotion.Restore(hammerIcon, hammerIconImage,
            hammerIconHome, hammerHomeState);
    }
}
