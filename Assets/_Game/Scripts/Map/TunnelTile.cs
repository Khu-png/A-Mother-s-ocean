using UnityEngine;

// One end of a tunnel pair, drawn as a cave in the rock: an entrance is a dark mouth, an exit
// has light spilling out. The pair number sets the tile's colour and the glow inside the cave;
// stepping onto an entrance puts the shark out of the exit of the same colour.
public class TunnelTile : MonoBehaviour
{
    [SerializeField] private MapTile tile;
    [SerializeField] private SpriteRenderer core;
    [SerializeField] private SpriteRenderer arch;
    [SerializeField] private SpriteRenderer[] rings;
    [SerializeField] private SpriteRenderer[] weeds;
    [SerializeField] private Sprite[] pairTiles;
    [Tooltip("The whole cave drawn as one picture per pair, for the tutorial.")]
    [SerializeField] private Sprite[] focusSprites;
    [SerializeField] private Color[] pairColors;
    [SerializeField] private bool isEntrance;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 2f;
    [SerializeField, Range(0f, 0.6f)] private float pulseDepth = 0.35f;
    [Header("Life")]
    [SerializeField, Min(0.05f)] private float ringSpeed = 0.55f;
    [SerializeField, Range(0f, 25f)] private float weedSway = 10f;
    [SerializeField, Min(0.1f)] private float weedSpeed = 2.3f;
    [Header("Reaction")]
    [SerializeField, Min(0.1f)] private float punchDuration = 0.7f;
    [SerializeField, Range(0f, 0.3f)] private float punchStrength = 0.12f;
    [SerializeField, Min(0f)] private float flashDecay = 2f;

    private Transform coreTransform;
    private Transform archTransform;
    private Color coreColor;
    private float phase;
    private float fade = 1f;
    private float flash;
    private float punchClock = float.MaxValue;
    private float punchSign = 1f;

    public MapTile Tile => tile;
    public bool IsEntrance => isEntrance;
    public int Pair { get; private set; }
    public Color PairColor => coreColor;
    public Sprite FocusSprite => focusSprites[Pair];

    void Update()
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + phase);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * flashDecay);
        ApplyGlow(1f - pulseDepth * (1f - breath));
        float punch = PunchWave(Time.deltaTime);
        coreTransform.localScale = Vector3.one * (1f + 0.03f * breath + punch * 0.5f);
        archTransform.localScale = new Vector3(1f - punch * 0.6f, 1f + punch, 1f);
        AnimateRings();
        AnimateWeeds();
    }

    public void Setup(MapTile setupTile, char code)
    {
        tile = setupTile;
        Pair = MapCode.TunnelPair(code);
        tile.SetSprite(pairTiles[Pair]);
        tile.SetColor(Color.white);
        tile.SetLabel(string.Empty, Color.white);
        core.sortingOrder = RenderOrder.TILE_FACE + 1;
        foreach (SpriteRenderer ring in rings) ring.sortingOrder = RenderOrder.TILE_FACE + 2;
        arch.sortingOrder = RenderOrder.TILE_FACE + 3;
        foreach (SpriteRenderer weed in weeds) weed.sortingOrder = RenderOrder.TILE_FACE + 4;
        coreTransform = core.transform;
        archTransform = arch.transform;
        coreColor = pairColors[Pair];
        phase = tile.Cell.x * 0.9f + tile.Cell.y * 1.7f;
        ApplyGlow(1f);
    }

    // The shark is being swallowed: the mouth squeezes shut a little around it.
    public void PlayGulp()
    {
        Punch(-1f);
    }

    // The shark is coming out: the cave flares and the rock heaves.
    public void PlayBurst()
    {
        Punch(1f);
    }

    public void ApplyFade(float progress)
    {
        fade = 1f - Mathf.SmoothStep(0f, 1f, progress);
        Color rock = arch.color;
        rock.a = fade;
        arch.color = rock;
        foreach (SpriteRenderer weed in weeds) weed.color = rock;
    }

    // Ripples run along the cave: closing in towards an entrance, opening out from an exit.
    private void AnimateRings()
    {
        Color tint = Color.Lerp(coreColor, Color.white, 0.5f);
        float speed = ringSpeed * (1f + flash * 2f);
        for (int i = 0; i < rings.Length; i++)
        {
            float ringPhase = Mathf.Repeat(Time.time * speed + (float)i / rings.Length, 1f);
            float reach = isEntrance ? 1f - ringPhase : ringPhase;
            rings[i].transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 0.95f, reach);
            tint.a = Mathf.Sin(ringPhase * Mathf.PI) * 0.75f * fade;
            rings[i].color = tint;
        }
    }

    // The weeds at the foot of the rock sway in the current, and thrash when the cave reacts.
    private void AnimateWeeds()
    {
        float sway = weedSway * (1f + flash * 1.5f);
        for (int i = 0; i < weeds.Length; i++)
        {
            float angle = Mathf.Sin(Time.time * weedSpeed + phase + i * 1.9f) * sway;
            weeds[i].transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void Punch(float sign)
    {
        punchSign = sign;
        punchClock = 0f;
        flash = 1f;
    }

    // A quick spring: pushes out first, then settles back past rest.
    private float PunchWave(float deltaTime)
    {
        if (punchClock >= punchDuration) return 0f;
        punchClock += deltaTime;
        float progress = Mathf.Clamp01(punchClock / punchDuration);
        return punchSign * punchStrength * Mathf.Sin(progress * Mathf.PI * 3f) * Mathf.Exp(-3f * progress);
    }

    private void ApplyGlow(float strength)
    {
        Color glow = Color.Lerp(coreColor, Color.white, flash * 0.75f);
        glow.a = Mathf.Clamp01(strength + flash * 0.4f) * fade;
        core.color = glow;
    }
}
