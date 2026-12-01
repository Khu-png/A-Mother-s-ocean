using System;
using System.IO;
using UnityEngine;

// Keeps what went wrong in a small text file on the device, newest last, so a player can send
// it. Nothing personal is written and nothing leaves the device.
public static class ErrorLog
{
    private const string FILE_NAME = "error-log.txt";
    private const int MAX_CHARACTERS = 60000;
    private const int MAX_STACK_CHARACTERS = 2000;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

    // One report: when, on what, where in the game, and the error itself.
    public static string Describe(string code, string message, string stackTrace)
    {
        // An exception that was never thrown has no stack; Unity and .NET allow that.
        string stack = stackTrace ?? string.Empty;
        if (stack.Length > MAX_STACK_CHARACTERS) stack = stack.Substring(0, MAX_STACK_CHARACTERS);
        return $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC] Code {code}\n"
            + $"Game {Application.version} | {SystemInfo.deviceModel} | {SystemInfo.operatingSystem}\n"
            + $"Saved level {LevelManager.SavedLevelNumber} | {GameManager.State}\n"
            + $"{message}\n{stack}\n\n";
    }

    // The file system may be full or read-only. A report must never raise an error of its
    // own, so those two failures only mean this entry is not kept.
    public static void Append(string entry)
    {
        try
        {
            string all = File.Exists(FilePath) ? File.ReadAllText(FilePath) + entry : entry;
            if (all.Length > MAX_CHARACTERS) all = all.Substring(all.Length - MAX_CHARACTERS / 2);
            File.WriteAllText(FilePath, all);
        }
        catch (IOException exception)
        {
            GameDiagnostics.LogWarning($"Error log not written: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            GameDiagnostics.LogWarning($"Error log not written: {exception.Message}");
        }
    }
}
