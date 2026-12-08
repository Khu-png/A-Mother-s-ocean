using UnityEditor;

// Editor shortcut for testing the gift page with plenty of chests.
public static class ChestCheatMenu
{
    private const int CHEAT_CHESTS = 10;

    [MenuItem("Tools/A Mother's Ocean/Cheats/Set Chests To 10")]
    private static void SetTenChests()
    {
        int before = MenuPlayerProgress.Chests;
        MenuPlayerProgress.SetChests(CHEAT_CHESTS);
        EditorUtility.DisplayDialog("Set chests",
            $"Chests: {before} -> {MenuPlayerProgress.Chests}. If the game is running, reopen the menu to see the change.",
            "OK");
    }
}
