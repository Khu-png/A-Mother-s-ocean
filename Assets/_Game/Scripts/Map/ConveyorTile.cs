using UnityEngine;

// A current tile: stepping onto it carries the shark on in its direction. The direction is
// one number of quarter turns, which sets both the movement and how far the whole tile is
// turned (its art, and the chevrons that are its children, point down at zero turns).
// Chevrons stream along it all the time, and the tile dips like a wave when the shark rides it.
public class ConveyorTile : MonoBehaviour
{
    [SerializeField] private MapTile tile;
    [SerializeField] private SpriteRenderer[] chevrons;
    [Header("Flow")]
    [SerializeField, Min(0.05f)] private float flowSpeed = 0.55f;
    [SerializeField, Min(0f)] private float flowBoost = 2.5f;
    [SerializeField, Min(0f)] private float flowTravel = 0.17f;
    [SerializeField] private Color chevronTint = new Color(0.85f, 1f, 0.95f, 1f);
    [Header("Dip")]
    [SerializeField, Min(0.05f)] private float dipDuration = 0.6f;
    [SerializeField, Range(0f, 0.5f)] private float dipDepth = 0.26f;
    [SerializeField, Min(0f)] private float dipDecay = 2.2f;
    [SerializeField, Range(0f, 0.2f)] private float dipShove = 0.07f;
    [SerializeField, Range(0f, 15f)] private float dipTilt = 5f;

    private Vector3 restScale;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 heading;
    private float dipClock;
    private float flowPhase;
    private float boost;
    private float fade = 1f;
    private bool isDipping;
    private bool dipStarted;

    public MapTile Tile => tile;
    public Vector2Int Direction { get; private set; }

    void Update()
    {
        AdvanceFlow(Time.deltaTime);
        if (isDipping) AdvanceDip(Time.deltaTime);
    }

    void OnDisable()
    {
        if (isDipping) FinishDip();
    }

    public void Setup(MapTile setupTile, char code)
    {
        tile = setupTile;
        Direction = MapCode.ConveyorDirection(code);
        heading = new Vector3(Direction.x, Direction.y, 0f);
        tile.SetVisualRotation(MapCode.ConveyorQuarterTurns(code) * 90f);
        tile.SetColor(Color.white);
        tile.SetLabel(string.Empty, Color.white);
        foreach (SpriteRenderer chevron in chevrons) chevron.sortingOrder = RenderOrder.TILE_FACE + 1;
        flowPhase = CellPhase(tile.Cell);
        AdvanceFlow(0f);
    }

    // The shark is on its way in: dip after the delay, with a nudge forward, a tilt and a
    // quicker flow. Restarting keeps the original size and place.
    public void PlayDip(float delay)
    {
        if (!isDipping)
        {
            restScale = transform.localScale;
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }
        isDipping = true;
        dipStarted = false;
        dipClock = -delay;
    }

    public void ApplyFade(float progress)
    {
        fade = 1f - Mathf.SmoothStep(0f, 1f, progress);
    }

    private static float CellPhase(Vector2Int cell)
    {
        return (cell.x * 0.37f + cell.y * 0.61f) % 1f;
    }

    private void AdvanceFlow(float deltaTime)
    {
        boost = Mathf.MoveTowards(boost, 0f, deltaTime * 1.4f);
        flowPhase += deltaTime * flowSpeed * (1f + boost * flowBoost);
        for (int i = 0; i < chevrons.Length; i++)
        {
            float phase = Mathf.Repeat(flowPhase + (float)i / chevrons.Length, 1f);
            float glow = Mathf.Sin(phase * Mathf.PI);
            Transform view = chevrons[i].transform;
            view.localPosition = Vector3.down * Mathf.Lerp(-flowTravel, flowTravel, phase) + Vector3.back * 0.005f;
            view.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.06f, glow);
            Color color = chevronTint;
            color.a = glow * glow * fade;
            chevrons[i].color = color;
        }
    }

    private void AdvanceDip(float deltaTime)
    {
        dipClock += deltaTime;
        if (dipClock < 0f) return;
        if (!dipStarted)
        {
            dipStarted = true;
            boost = 1f;
        }
        float progress = dipClock / dipDuration;
        if (progress >= 1f)
        {
            FinishDip();
            return;
        }
        // Presses down first, then springs past rest a couple of times as it settles.
        float wave = -Mathf.Sin(progress * Mathf.PI * 3f) * Mathf.Exp(-dipDecay * progress);
        float along = 1f + wave * dipDepth;
        float across = 1f - wave * dipDepth * 0.6f;
        // The whole tile is turned to face its current, so in its own frame the art always
        // points down: squash along that axis, but shove in the board's frame.
        transform.localScale = Vector3.Scale(restScale, new Vector3(across, along, 1f));
        transform.localPosition = restPosition + heading * (wave * dipShove);
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * dipTilt);
    }

    private void FinishDip()
    {
        isDipping = false;
        transform.localScale = restScale;
        transform.localPosition = restPosition;
        transform.localRotation = restRotation;
    }
}
