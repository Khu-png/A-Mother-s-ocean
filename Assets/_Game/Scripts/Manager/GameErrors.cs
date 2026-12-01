using System.Text.RegularExpressions;
using UnityEngine;

// Every error the game raises on purpose, with its code. Docs/ErrorCodes.md explains each one,
// so add the row there when adding a value here. A released number is never reused.
public enum GameError
{
    // 1xx: levels and maps
    SavedLevelMissing = 101,
    LevelDataInvalid = 102,
    GridMapUnassigned = 103,
    GridMaterialUnassigned = 104,
    BackgroundMissing = 105,
    DifficultyTierMissing = 106,
    TutorialFocusUnknown = 111,
    TutorialBabyMissing = 112,
    TutorialTunnelMissing = 113,
    TutorialTileMissing = 114,
    HammerTargetInvalid = 121,
    EmptyCellPick = 122,
    // 2xx: screens and wiring
    GameplayPrefabMissing = 201,
    MainMenuPrefabMissing = 202,
    MenuPageMissing = 203,
    MenuTabMissing = 204,
    DuplicateManager = 205,
    // 3xx: items and rewards
    PowerUpUnknown = 301,
    SkinUnknown = 302,
    SkinNotOwned = 303,
    EquippedSkinMissing = 304,
    NoChest = 305,
    ChestLootEmpty = 306,
    // Raised by the Tools menu to try the error screen.
    Test = 900
}

public static class GameErrors
{
    // Finds the code the game's own errors carry in "Type: E101: detail".
    private static readonly Regex OWN_CODE = new Regex(@"^\w+: (E\d{3}):");

    public static UnityException Create(GameError error, string detail)
    {
        return new UnityException($"E{(int)error}: {detail}");
    }

    // The code for any logged exception, "Type: message". The game's own errors carry theirs;
    // the others are grouped by the kind of failure.
    public static string CodeOf(string logged)
    {
        Match own = OWN_CODE.Match(logged);
        return own.Success ? own.Groups[1].Value : $"E{UnexpectedCode(logged.Split(':')[0])}";
    }

    private static int UnexpectedCode(string type)
    {
        switch (type)
        {
            case "NullReferenceException":
            case "MissingReferenceException":
                return 901;
            case "IndexOutOfRangeException":
            case "ArgumentOutOfRangeException":
                return 902;
            case "KeyNotFoundException":
                return 903;
            case "FormatException":
                return 904;
            case "IOException":
            case "FileNotFoundException":
            case "DirectoryNotFoundException":
            case "UnauthorizedAccessException":
                return 905;
            case "UnassignedReferenceException":
            case "MissingComponentException":
                return 906;
            default:
                return 999;
        }
    }
}
