using System;
using System.Collections.Generic;
using UnityEngine;

// Catches what goes wrong while the game runs. Each different error is written to the device's
// error log, and the first time it appears the player is told and offered a way out. It
// subscribes before other scripts wake, and opens the screen on a later frame so the code that
// failed has finished unwinding.
[DefaultExecutionOrder(-1000)]
public sealed class ErrorHandler : Singleton<ErrorHandler>
{
    [SerializeField] private ErrorScreen screenPrefab;
    // Stops a badly broken session from burying the player under popups.
    [SerializeField, Min(1)] private int maxScreensPerSession = 3;
    private readonly HashSet<string> seenMessages = new HashSet<string>();
    // Created the first time an error has to be shown.
    private ErrorScreen screen;
    // Empty when nothing is waiting to be shown.
    private string pendingCode = string.Empty;
    private string latestEntry = string.Empty;
    private int shownCount;
    private bool pausedByError;

    void Awake()
    {
        RegisterSingleton(this);
    }

    void OnEnable()
    {
        Application.logMessageReceived += OnLogMessage;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= OnLogMessage;
    }

    void LateUpdate()
    {
        if (pendingCode.Length == 0) return;
        Show(pendingCode);
        pendingCode = string.Empty;
    }

    // For failures the game catches itself, such as a level that will not load: always shown.
    public void Report(Exception exception)
    {
        string message = $"{exception.GetType().Name}: {exception.Message}";
        seenMessages.Add(message);
        Record(message, exception.StackTrace);
        pendingCode = GameErrors.CodeOf(message);
    }

    public void Continue()
    {
        screen.Close();
        if (pausedByError && GameManager.IsState(GameState.Pause))
            GameManager.ChangeState(GameState.Gameplay);
        pausedByError = false;
    }

    public void ReturnToMenu()
    {
        screen.Close();
        pausedByError = false;
        LoadingManager.Ins.ForceMainMenu();
    }

    public void CopyDetails()
    {
        GUIUtility.systemCopyBuffer = latestEntry;
    }

    private void OnLogMessage(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception || !seenMessages.Add(message)) return;
        Record(message, stackTrace);
        if (shownCount < maxScreensPerSession) pendingCode = GameErrors.CodeOf(message);
    }

    private void Record(string message, string stackTrace)
    {
        latestEntry = ErrorLog.Describe(GameErrors.CodeOf(message), message, stackTrace);
        ErrorLog.Append(latestEntry);
    }

    // A level in progress waits while the screen is up, so no time is lost reading it.
    private void Show(string code)
    {
        if (screen == null) screen = Instantiate(screenPrefab, transform);
        if (!screen.IsOpen)
        {
            shownCount++;
            pausedByError = GameManager.IsState(GameState.Gameplay);
            if (pausedByError) GameManager.ChangeState(GameState.Pause);
        }
        screen.Open(code);
    }
}
