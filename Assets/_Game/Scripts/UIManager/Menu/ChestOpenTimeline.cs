// When each thing happens while chests open. The ordinary chests burst together; skin chests
// stay shut, then gather in the middle, shake and open together; last comes the summary.
public readonly struct ChestOpenTimeline
{
    public const float SHAKE_START = 0.55f;
    public const float OPEN = 1.55f;
    private const float WAIT_AFTER_OPEN = 1.15f;
    private const float ONLY_SKINS_MOVE = 1f;
    private const float MOVE_SECONDS = 0.55f;
    private const float SKIN_SHAKE_SECONDS = 1.25f;
    private const float SKIN_SHOW_SECONDS = 2.4f;
    private const float ITEMS_SHOW_SECONDS = 1.65f;

    public ChestOpenTimeline(int ordinaryChests, int skinChests)
    {
        HasOrdinary = ordinaryChests > 0;
        HasSkins = skinChests > 0;
        MoveStart = HasOrdinary ? OPEN + WAIT_AFTER_OPEN : ONLY_SKINS_MOVE;
    }

    public bool HasOrdinary { get; }
    public bool HasSkins { get; }
    public float MoveStart { get; }
    public float MoveEnd => MoveStart + MOVE_SECONDS;
    public float Reveal => MoveEnd + SKIN_SHAKE_SECONDS;
    public float Summary => HasSkins ? Reveal + SKIN_SHOW_SECONDS : OPEN + ITEMS_SHOW_SECONDS;
}
