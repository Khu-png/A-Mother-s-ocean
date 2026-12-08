using UnityEngine;

// Where chests, skins and skin cards sit for one to five of them, in canvas units from the
// middle of the screen.
public static class ChestLayout
{
    public const float SINGLE_CHEST_SIZE = 520f;
    public const float ROW_CHEST_SIZE = 300f;

    private static readonly Vector2[][] CHESTS =
    {
        new[] { new Vector2(0f, 160f) },
        new[] { new Vector2(-180f, 240f), new Vector2(180f, 240f) },
        new[] { new Vector2(-330f, 240f), new Vector2(0f, 240f), new Vector2(330f, 240f) },
        new[] { new Vector2(-180f, 370f), new Vector2(180f, 370f), new Vector2(-180f, 60f), new Vector2(180f, 60f) },
        new[] { new Vector2(-330f, 370f), new Vector2(0f, 370f), new Vector2(330f, 370f),
            new Vector2(-165f, 60f), new Vector2(165f, 60f) }
    };

    private static readonly Vector2[][] SKINS =
    {
        new[] { new Vector2(0f, 160f) },
        new[] { new Vector2(-264f, 160f), new Vector2(264f, 160f) },
        new[] { new Vector2(-342f, 160f), new Vector2(0f, 160f), new Vector2(342f, 160f) },
        new[] { new Vector2(-230f, 330f), new Vector2(230f, 330f), new Vector2(-230f, -60f), new Vector2(230f, -60f) },
        new[] { new Vector2(-342f, 330f), new Vector2(0f, 330f), new Vector2(342f, 330f),
            new Vector2(-180f, -60f), new Vector2(180f, -60f) }
    };

    private static readonly Vector2[][] CARDS =
    {
        new[] { new Vector2(0f, -60f) },
        new[] { new Vector2(-240f, -60f), new Vector2(240f, -60f) },
        new[] { new Vector2(-345f, -60f), new Vector2(0f, -60f), new Vector2(345f, -60f) },
        new[] { new Vector2(-205f, 80f), new Vector2(205f, 80f), new Vector2(-205f, -310f), new Vector2(205f, -310f) },
        new[] { new Vector2(-345f, 50f), new Vector2(0f, 50f), new Vector2(345f, 50f),
            new Vector2(-180f, -290f), new Vector2(180f, -290f) }
    };

    private static readonly float[] GATHERED_CHEST_SIZES = { 520f, 420f, 330f, 380f, 330f };
    private static readonly float[] SKIN_SIZES = { 660f, 500f, 340f, 400f, 330f };
    private static readonly float[] CARD_SIZES = { 450f, 430f, 320f, 370f, 310f };

    public static Vector2 Chest(int index, int count) => CHESTS[count - 1][index];
    public static float ChestSize(int count) => count == 1 ? SINGLE_CHEST_SIZE : ROW_CHEST_SIZE;
    public static Vector2 Skin(int index, int count) => SKINS[count - 1][index];
    public static float GatheredChestSize(int count) => GATHERED_CHEST_SIZES[count - 1];
    public static float SkinSize(int count) => SKIN_SIZES[count - 1];
    public static Vector2 Card(int index, int count) => CARDS[count - 1][index];
    public static float CardSize(int count) => CARD_SIZES[count - 1];
}
