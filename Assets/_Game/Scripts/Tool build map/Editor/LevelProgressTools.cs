using UnityEditor;
using UnityEngine;

public static class LevelProgressTools
{
    private const string RESET_LEVEL_MENU = "Tools/A Mother's Ocean/Cheats/Reset To Level 1";
    private const string COIN_CHEAT_MENU = "Tools/A Mother's Ocean/Cheats/Set Coins To 9000";
    private const string TEST_ERROR_MENU = "Tools/A Mother's Ocean/Cheats/Throw Test Error";
    private const int CHEAT_COINS = 9000;

    [MenuItem(COIN_CHEAT_MENU)]
    public static void SetCheatCoins()
    {
        PlayerPrefs.SetInt(MenuPlayerProgress.CoinsKey, CHEAT_COINS);
        PlayerPrefs.Save();
        Debug.Log("Coins set to 9000. Enter Play Mode to use them in the shop.");
    }

    [MenuItem(COIN_CHEAT_MENU, true)]
    private static bool CanSetCheatCoins()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    }

    [MenuItem(RESET_LEVEL_MENU)]
    public static void ResetSavedLevel()
    {
        PlayerPrefs.SetInt(LevelManager.CurrentLevelKey, 1);
        MenuPlayerProgress.ForgetCompletedLevels();
        PlayerPrefs.Save();
        Debug.Log("Saved level reset to 1. Coins, skins and other PlayerPrefs were preserved.");
    }

    // Raises a harmless error in Play Mode to see the error screen and the error log.
    [MenuItem(TEST_ERROR_MENU)]
    public static void ThrowTestError()
    {
        Debug.LogException(GameErrors.Create(GameError.Test, $"Test error at frame {Time.frameCount}."));
        Debug.Log($"Error log file: {ErrorLog.FilePath}");
    }

    [MenuItem(TEST_ERROR_MENU, true)]
    private static bool CanThrowTestError()
    {
        return EditorApplication.isPlaying;
    }

    [MenuItem(RESET_LEVEL_MENU, true)]
    private static bool CanResetSavedLevel()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    }
}
