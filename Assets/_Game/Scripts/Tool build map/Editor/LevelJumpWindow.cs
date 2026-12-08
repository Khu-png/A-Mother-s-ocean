using UnityEditor;
using UnityEngine;

// Lets the designer start the game from any level without playing the ones before it. It sets
// the saved level the Play button leads to. Jump to level 1 to start the game over.
public sealed class LevelJumpWindow : EditorWindow
{
    private const string MENU = "Tools/A Mother's Ocean/Cheats/Jump To Level...";
    private const string LEVEL_FOLDER = "Assets/_Game/ScriptableObject/Map";
    private const string CATALOG_PATH = "Assets/_Game/ScriptableObject/Data/MenuCatalog.asset";
    [SerializeField] private int target = 1;

    [MenuItem(MENU)]
    public static void Open()
    {
        GetWindow<LevelJumpWindow>(true, "Jump To Level", true).minSize = new Vector2(320f, 130f);
    }

    void OnGUI()
    {
        int levelCount = AssetDatabase.FindAssets("t:LevelData", new[] { LEVEL_FOLDER }).Length;
        EditorGUILayout.LabelField("Level đang lưu", LevelManager.SavedLevelNumber.ToString());
        target = Mathf.Clamp(EditorGUILayout.IntField("Chuyển tới level", target), 1, levelCount);
        EditorGUILayout.LabelField($"Có {levelCount} level trong {LEVEL_FOLDER}", EditorStyles.miniLabel);
        bool busy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling;
        if (busy) EditorGUILayout.HelpBox("Hãy thoát Play Mode trước khi chuyển level.", MessageType.Info);
        using (new EditorGUI.DisabledScope(busy))
        {
            if (GUILayout.Button("Chơi từ level này", GUILayout.Height(28f))) Jump(target);
        }
    }

    // Level numbers before the target count as beaten, and any later progress is forgotten,
    // so Play leads to exactly this level. Power-ups that open at this level or later are
    // introduced again. Coins, skins, chests and owned power-ups stay as they are.
    private static void Jump(int level)
    {
        PlayerPrefs.SetInt(LevelManager.CurrentLevelKey, level);
        MenuPlayerProgress.ForgetCompletedLevels();
        ForgetIntroductions(level);
        PlayerPrefs.Save();
        Debug.Log($"Saved level set to {level}. Press Play to start from it.");
    }

    private static void ForgetIntroductions(int level)
    {
        MenuCatalog catalog = AssetDatabase.LoadAssetAtPath<MenuCatalog>(CATALOG_PATH);
        foreach (MenuPowerUpOffer offer in catalog.PowerUps)
            if (offer.UnlockLevel >= level) PowerUpUnlocks.Forget(offer.Id);
    }
}
