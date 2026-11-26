using UnityEngine;

// Sprites for a rock breaking, wired in the Inspector.
[System.Serializable]
public sealed class DebrisSprites
{
    [SerializeField] private Sprite[] chunks;
    [SerializeField] private Sprite[] dust;

    public Sprite RandomChunk => chunks[Random.Range(0, chunks.Length)];
    public Sprite RandomDust => dust[Random.Range(0, dust.Length)];
}

// A rock breaking: heavy chunks of the rock's own stone and a spray of pebbles fly out and
// fall, and a puff of silt billows up and drifts.
// Pieces are pooled in a ring, so a break never allocates.
public sealed class RockDebris
{
    private const int CHUNKS = 7;
    private const int PEBBLES = 12;
    private const int PUFFS = 6;
    private const int SILT = 4;
    private const float TAU = Mathf.PI * 2f;
    private static readonly Color PUFF_TINT = new Color(0.66f, 0.74f, 0.86f, 0.6f);
    private static readonly Color SILT_TINT = new Color(0.5f, 0.6f, 0.76f, 0.32f);
    private readonly DebrisPiece[] PIECES;
    private readonly DebrisSprites SPRITES;
    private readonly float CELL;
    private int nextIndex;

    public RockDebris(Transform parent, float cellSize, int capacity, DebrisSprites sprites)
    {
        Transform root = new GameObject("RockDebris").transform;
        root.SetParent(parent, false);
        CELL = cellSize;
        SPRITES = sprites;
        PIECES = new DebrisPiece[capacity];
        for (int index = 0; index < capacity; index++) PIECES[index] = CreatePiece(root);
    }

    public void Play(Vector3 center)
    {
        Vector3 origin = center + Vector3.back * 0.07f;
        for (int index = 0; index < CHUNKS; index++) LaunchChunk(origin, index);
        for (int index = 0; index < PEBBLES; index++) LaunchPebble(origin, index);
        for (int index = 0; index < PUFFS; index++) LaunchPuff(origin, SPRITES.RandomDust, PUFF_TINT, 0.22f, 0.85f, 0.9f, 1.3f);
        for (int index = 0; index < SILT; index++) LaunchPuff(origin, SPRITES.RandomDust, SILT_TINT, 0.3f, 1.15f, 1.4f, 1.9f);
    }

    // Big pieces: thrown hard in every direction, then they tumble and fall.
    private void LaunchChunk(Vector3 origin, int index)
    {
        Vector3 direction = Fan(index, CHUNKS);
        DebrisMotion motion = new DebrisMotion(direction * (CELL * Random.Range(1.6f, 2.8f)), CELL * 5f, 0.6f,
            Random.Range(300f, 700f) * (Random.value < 0.5f ? -1f : 1f), CELL * Random.Range(0.2f, 0.34f),
            CELL * 0.12f, Random.Range(0.75f, 1f), 0.55f, 0f, 0f);
        float shade = Random.Range(0.82f, 1f);
        PIECES[Next()].Launch(SPRITES.RandomChunk, origin, motion, new Color(shade, shade, shade, 1f),
            RenderOrder.EFFECT_BUBBLES + 2);
    }

    // Small gravel: faster and shorter lived, so the burst has a sharp edge.
    private void LaunchPebble(Vector3 origin, int index)
    {
        Vector3 direction = Fan(index, PEBBLES);
        DebrisMotion motion = new DebrisMotion(direction * (CELL * Random.Range(2.4f, 4f)), CELL * 6f, 1.1f,
            Random.Range(400f, 900f) * (Random.value < 0.5f ? -1f : 1f), CELL * Random.Range(0.07f, 0.12f),
            CELL * 0.03f, Random.Range(0.45f, 0.75f), 0.4f, 0f, 0f);
        float shade = Random.Range(0.7f, 0.95f);
        PIECES[Next()].Launch(SPRITES.RandomChunk, origin, motion, new Color(shade, shade, shade, 1f),
            RenderOrder.EFFECT_BUBBLES + 2);
    }

    // Silt: swells out of the cell, slows down in the water and rises as it thins away.
    private void LaunchPuff(Vector3 origin, Sprite sprite, Color tint, float startSize, float endSize,
        float minLife, float maxLife)
    {
        Vector3 direction = Fan(Random.Range(0, 8), 8);
        Vector3 start = origin + direction * (CELL * Random.Range(0f, 0.18f));
        DebrisMotion motion = new DebrisMotion(direction * (CELL * Random.Range(0.25f, 0.7f)), -CELL * 0.45f, 2.2f,
            Random.Range(-25f, 25f), CELL * startSize, CELL * endSize, Random.Range(minLife, maxLife), 0.2f, 0f, 0f);
        PIECES[Next()].Launch(sprite, start, motion, tint, RenderOrder.EFFECT_BUBBLES + 1);
    }

    // Spreads pieces evenly round the circle, with a little jitter so it never looks stamped.
    private static Vector3 Fan(int index, int count)
    {
        float angle = (index + Random.value * 0.8f) / count * TAU;
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
    }

    private int Next()
    {
        int index = nextIndex;
        nextIndex = (nextIndex + 1) % PIECES.Length;
        return index;
    }

    private static DebrisPiece CreatePiece(Transform root)
    {
        GameObject view = new GameObject("Debris");
        view.transform.SetParent(root, false);
        SpriteRenderer renderer = view.AddComponent<SpriteRenderer>();
        DebrisPiece piece = view.AddComponent<DebrisPiece>();
        piece.Setup(renderer);
        view.SetActive(false);
        return piece;
    }
}
