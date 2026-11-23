using UnityEditor;

// Editor shortcut for testing the coin shortage and the reward count-up from zero.
// Skins, power-ups, hearts and level progress are left untouched.
public static class CoinResetMenu
{
    [MenuItem("Tools/A Mother's Ocean/Cheats/Reset Coins To 0")]
    private static void ResetCoins()
    {
        bool confirmed = EditorUtility.DisplayDialog("Reset coins",
            $"Set coins to 0? You have {MenuPlayerProgress.Coins} now.", "Reset", "Cancel");
        if (!confirmed) return;
        MenuPlayerProgress.ResetCoins();
        EditorUtility.DisplayDialog("Reset coins",
            "Done. If the game is running, reopen the menu to see the change.", "OK");
    }
}
