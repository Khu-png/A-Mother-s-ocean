using UnityEngine;

// Draws the picture of every map cell from the game's own tile art (MapAiTileArt), so the grid
// looks like the game: rock, whirlpool, pipes, current chevrons, caves, babies and ice bubbles.
// Pipes, corners and currents are one picture turned to face the right way.
public static class MapAiCellIcons
{
    private const float BABY_SIZE = 0.78f;
    private const float ICE_SIZE = 0.8f;

    public static void Draw(Rect rect, char code, MapAiTileArt art)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (code == 'X') Picture(rect, art.Rock);
        else if (code == 'S') Picture(rect, art.Start);
        else if (code == 'F') Picture(rect, art.Finish);
        else if (code == 'T') Baby(rect, art);
        else if (MapCode.IsIce(code)) Frozen(rect, code - '0', art);
        else if (code == 'O') Picture(rect, art.Rotate);
        else if (code == '|') Turned(rect, art.PipeStraight, 90f);
        else if (code == '-') Picture(rect, art.PipeStraight);
        else if (MapCode.IsOneWay(code)) Turned(rect, art.PipeCorner, CornerTurn(code));
        else if (MapCode.IsConveyor(code)) Turned(rect, art.Conveyor, CurrentTurn(code));
        else if (MapCode.IsTunnelEntrance(code)) Picture(rect, art.TunnelIn(code - 'a'));
        else if (MapCode.IsTunnelExit(code)) Picture(rect, art.TunnelOut(code - 'w'));
        else Picture(rect, art.Empty);
    }

    private static void Picture(Rect rect, Texture2D texture)
    {
        GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
    }

    // Clockwise degrees. The corner picture joins left and bottom; each turn moves both ends.
    private static float CornerTurn(char code)
    {
        if (code == 'B') return 90f;
        if (code == 'C') return 180f;
        if (code == 'E') return 270f;
        return 0f;
    }

    // The current picture points down.
    private static float CurrentTurn(char code)
    {
        if (code == '<') return 90f;
        if (code == '^') return 180f;
        if (code == '>') return 270f;
        return 0f;
    }

    private static void Turned(Rect rect, Texture2D texture, float degrees)
    {
        Matrix4x4 saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(degrees, rect.center);
        Picture(rect, texture);
        GUI.matrix = saved;
    }

    private static void Baby(Rect rect, MapAiTileArt art)
    {
        Picture(rect, art.Empty);
        float size = rect.width * BABY_SIZE;
        Picture(Centered(rect, size, size), art.Baby);
    }

    // A frozen baby: the baby inside an ice bubble that carries its number.
    private static void Frozen(Rect rect, int number, MapAiTileArt art)
    {
        Baby(rect, art);
        float size = rect.width * ICE_SIZE;
        Picture(Centered(rect, size, size), art.Ice(number));
    }

    private static Rect Centered(Rect rect, float width, float height)
    {
        return new Rect(rect.center.x - width * 0.5f, rect.center.y - height * 0.5f, width, height);
    }
}
