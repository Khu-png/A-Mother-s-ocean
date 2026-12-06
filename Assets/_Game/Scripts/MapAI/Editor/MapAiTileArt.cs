using UnityEngine;

// The pictures the AI Map Designer draws its grid with: the game's own tile art, shrunk to
// 128 px so it stays clean at grid size. One asset holds them all and the window receives it
// through an Inspector reference (set as the default reference of MapAiEditorWindow).
public sealed class MapAiTileArt : ScriptableObject
{
    [SerializeField] private Texture2D empty;
    [SerializeField] private Texture2D rock;
    [SerializeField] private Texture2D start;
    [SerializeField] private Texture2D finish;
    [SerializeField] private Texture2D rotate;
    [SerializeField] private Texture2D pipeStraight;
    [SerializeField] private Texture2D pipeCorner;
    [SerializeField] private Texture2D conveyor;
    [SerializeField] private Texture2D baby;
    // Ice bubbles for 1..9 frozen-until numbers; cave tiles for the four cave pairs.
    [SerializeField] private Texture2D[] ice;
    [SerializeField] private Texture2D[] tunnelIn;
    [SerializeField] private Texture2D[] tunnelOut;

    public Texture2D Empty => empty;
    public Texture2D Rock => rock;
    public Texture2D Start => start;
    public Texture2D Finish => finish;
    public Texture2D Rotate => rotate;
    public Texture2D PipeStraight => pipeStraight;
    public Texture2D PipeCorner => pipeCorner;
    public Texture2D Conveyor => conveyor;
    public Texture2D Baby => baby;

    public Texture2D Ice(int number) => ice[number - 1];

    public Texture2D TunnelIn(int pair) => tunnelIn[pair];

    public Texture2D TunnelOut(int pair) => tunnelOut[pair];
}
