using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class LoadingManager : Singleton<LoadingManager>
{
    [SerializeField] private LoadingScreenFade screenFade;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TMP_Text progressText;
    [SerializeField, Min(0.01f)] private float progressSpeed = 0.8f;
    [SerializeField, Min(1f)] private float videoTimeout = 15f;
    [SerializeField, Min(0f)] private float videoWarmupTime = 0.25f;
    private readonly MenuVideoLoader menuVideo = new MenuVideoLoader();
    private Coroutine loadingRoutine;

    public bool IsLoading { get; private set; }
    public float Progress { get; private set; }

    void Awake()
    {
        RegisterSingleton(this);
        SetProgress(0f);
    }

    void OnDisable()
    {
        Abandon();
    }

    // Gives up whatever load is running, even one that broke halfway, and opens the menu.
    public void ForceMainMenu()
    {
        Abandon();
        LoadMainMenu();
    }

    private void Abandon()
    {
        StopAllCoroutines();
        menuVideo.Release();
        loadingRoutine = null;
        IsLoading = false;
    }

    public void LoadMainMenu()
    {
        if (!BeginLoading()) return;
        loadingRoutine = StartCoroutine(LoadMenu());
    }

    public void LoadGameplay(int levelIndex)
    {
        if (!BeginLoading()) return;
        loadingRoutine = StartCoroutine(LoadLevel(levelIndex));
    }

    private bool BeginLoading()
    {
        if (IsLoading) return false;
        IsLoading = true;
        if (SoundManager.Ins != null) SoundManager.Ins.SetMusicSuspended(true);
        progressSlider.interactable = false;
        SetProgress(0f);
        return true;
    }

    private IEnumerator LoadLevel(int levelIndex)
    {
        yield return screenFade.FadeIn();
        yield return null;
        yield return null;
        yield return MoveProgress(0.2f);
        if (!PrepareGameplay(levelIndex, false)) yield break;
        yield return MoveProgress(0.6f);
        if (!PrepareGameplay(levelIndex, true)) yield break;
        yield return MoveProgress(0.9f);
        // Allow Start/LateUpdate and canvas layout to finish behind the cover.
        yield return null;
        yield return null;
        yield return CompleteProgress();
        // The board grows in while the cover fades away.
        LevelManager.Ins.CurrentLevel.PlayIntro();
        yield return RevealScene(GameConstants.GAMEPLAY_MUSIC);
    }

    private bool PrepareGameplay(int levelIndex, bool openUI)
    {
        try
        {
            if (openUI) LevelManager.Ins.OnInit();
            else
            {
                LevelManager.Ins.OnDespawn();
                LevelManager.Ins.OnLoadLevel(levelIndex);
            }
            return true;
        }
        catch (System.Exception exception)
        {
            ErrorHandler.Ins.Report(exception);
            GameDiagnostics.LogException(exception, this);
            loadingRoutine = null;
            IsLoading = false;
            LoadMainMenu();
            return false;
        }
    }

    private IEnumerator LoadMenu()
    {
        // Let the loading cover render before instantiating the menu.
        yield return screenFade.FadeIn();
        yield return null;
        yield return null;
        GameManager.ChangeState(GameState.MainMenu);
        yield return MoveProgress(0.2f);

        UIManager.Ins.CloseAll();
        Mainmenu menu = UIManager.Ins.OpenUI<Mainmenu>();
        if (menu == null)
        {
            ErrorHandler.Ins.Report(GameErrors.Create(GameError.MainMenuPrefabMissing,
                "Mainmenu prefab is missing from UIManager."));
            IsLoading = false;
            loadingRoutine = null;
            yield break;
        }
        yield return MoveProgress(0.45f);
        yield return PrepareVideo(menu);
        yield return CompleteProgress();
        yield return RevealScene(GameConstants.MENU_MUSIC);
    }

    private IEnumerator CompleteProgress()
    {
        yield return MoveProgress(1f);
        yield return new WaitForSecondsRealtime(0.15f);
    }

    private IEnumerator RevealScene(string musicId)
    {
        // Start music with the reveal so audio and picture arrive together.
        if (SoundManager.Ins != null)
        {
            SoundManager.Ins.SetMusicSuspended(false);
            SoundManager.Ins.PlayMusic(musicId);
        }
        yield return screenFade.FadeOut();
        IsLoading = false;
        loadingRoutine = null;
    }

    private IEnumerator PrepareVideo(Mainmenu menu)
    {
        VideoPlayer source = menu.BackgroundVideo;
        // A menu set to a still background has no video to wait for.
        if (source == null)
        {
            yield return MoveProgress(0.95f);
            yield break;
        }
        menuVideo.Begin(source);
        yield return menuVideo.Wait(false, videoTimeout, () => AdvanceProgress(0.78f));
        if (!menuVideo.Failed)
        {
            yield return MoveProgress(0.8f);
            menuVideo.Play();
            yield return menuVideo.Wait(true, videoTimeout, () => AdvanceProgress(0.93f));
        }
        menuVideo.Finish(menu);
        if (!menuVideo.Failed) yield return new WaitForSecondsRealtime(videoWarmupTime);
        yield return MoveProgress(0.95f);
    }

    private IEnumerator MoveProgress(float target)
    {
        while (Progress < target)
        {
            AdvanceProgress(target);
            yield return null;
        }
    }

    private void AdvanceProgress(float target)
    {
        SetProgress(Mathf.MoveTowards(Progress, target, progressSpeed * Time.unscaledDeltaTime));
    }

    private void SetProgress(float value)
    {
        Progress = Mathf.Clamp01(value);
        if (progressSlider != null) progressSlider.SetValueWithoutNotify(Progress);
        if (progressText != null) progressText.text = $"{Mathf.FloorToInt(Progress * 100f)}%";
    }
}
