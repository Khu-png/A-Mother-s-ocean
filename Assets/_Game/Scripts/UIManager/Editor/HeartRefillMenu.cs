using UnityEditor;

// Editor shortcut for testing with a full set of hearts.
// Coins, skins, power-ups and level progress are left untouched.
public static class HeartRefillMenu
{
    [MenuItem("Tools/A Mother's Ocean/Cheats/Refill Hearts")]
    private static void RefillHearts()
    {
        int before = MenuPlayerProgress.Lives;
        MenuPlayerProgress.RefillLives();
        EditorUtility.DisplayDialog("Refill hearts",
            $"Hearts: {before} -> {MenuPlayerProgress.Lives}. If the game is running, reopen the menu to see the change.",
            "OK");
    }
}
