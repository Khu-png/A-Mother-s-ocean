using System.Collections.Generic;
using UnityEngine;

public static class MapAiMovementGraph
{
    private static readonly Vector2Int[] DIRECTIONS =
    {
        Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
    };

    public static int DirectionCount => DIRECTIONS.Length;

    public static Vector2Int Direction(int index) { return DIRECTIONS[index]; }

    public static void GetOutgoing(MapAiMapData map, Vector2Int cell,
        List<Vector2Int> results)
    {
        results.Clear();
        for (int i = 0; i < DIRECTIONS.Length; i++)
        {
            Vector2Int next = cell + DIRECTIONS[i];
            if (!CanMove(map, cell, next)) continue;
            results.Add(map.TryGetTunnelExit(next, out Vector2Int exit) ? exit : next);
        }
    }

    public static void GetIncoming(MapAiMapData map, Vector2Int cell,
        List<Vector2Int> results)
    {
        results.Clear();
        for (int i = 0; i < DIRECTIONS.Length; i++)
        {
            Vector2Int previous = cell + DIRECTIONS[i];
            if (CanMove(map, previous, cell)) results.Add(previous);
        }
        if (map.TryGetTunnelEntrance(cell, out Vector2Int entrance)) AddIncomingThroughTunnel(map, entrance, results);
    }

    // Whoever can step onto the entrance can also arrive at its exit.
    private static void AddIncomingThroughTunnel(MapAiMapData map, Vector2Int entrance,
        List<Vector2Int> results)
    {
        for (int i = 0; i < DIRECTIONS.Length; i++)
        {
            Vector2Int previous = entrance + DIRECTIONS[i];
            if (CanMove(map, previous, entrance)) results.Add(previous);
        }
    }

    public static void GetTwoWay(MapAiMapData map, Vector2Int cell,
        List<Vector2Int> results)
    {
        results.Clear();
        for (int i = 0; i < DIRECTIONS.Length; i++)
        {
            Vector2Int next = cell + DIRECTIONS[i];
            if (CanMove(map, cell, next) && CanMove(map, next, cell)) results.Add(next);
        }
    }

    public static bool CanMove(MapAiMapData map, Vector2Int from, Vector2Int to)
    {
        return CanMove(map, from, to, 0);
    }

    public static bool CanMove(MapAiMapData map, Vector2Int from,
        Vector2Int to, int rotationPhase)
    {
        if (!map.Contains(from) || !map.Contains(to)) return false;
        char fromCode = map.GetCell(from);
        char toCode = map.GetCell(to);
        if (MapCode.IsBlock(fromCode) || MapCode.IsBlock(toCode)) return false;
        Vector2Int editorDirection = to - from;
        Vector2Int gameDirection = new Vector2Int(editorDirection.x, -editorDirection.y);
        if (MapCode.IsConveyor(fromCode) && MapCode.ConveyorDirection(fromCode) != gameDirection) return false;
        if (MapCode.IsConveyor(toCode) && MapCode.ConveyorDirection(toCode) == -gameDirection) return false;
        return Allows(fromCode, gameDirection, rotationPhase)
            && Allows(toCode, -gameDirection, rotationPhase);
    }

    private static bool Allows(char code, Vector2Int direction, int rotationPhase)
    {
        if (!MapCode.IsOneWay(code)) return true;
        OneWayPathState state = MapCode.PathState(RotateCode(code, rotationPhase));
        if (state == OneWayPathState.Vertical) return direction == Vector2Int.up || direction == Vector2Int.down;
        if (state == OneWayPathState.Horizontal) return direction == Vector2Int.left || direction == Vector2Int.right;
        if (state == OneWayPathState.LeftDown) return direction == Vector2Int.left || direction == Vector2Int.down;
        if (state == OneWayPathState.LeftUp) return direction == Vector2Int.left || direction == Vector2Int.up;
        if (state == OneWayPathState.UpRight) return direction == Vector2Int.up || direction == Vector2Int.right;
        return direction == Vector2Int.right || direction == Vector2Int.down;
    }

    private static char RotateCode(char code, int rotationPhase)
    {
        char rotated = code;
        for (int i = 0; i < rotationPhase; i++)
        {
            if (rotated == '|') rotated = '-';
            else if (rotated == '-') rotated = '|';
            else if (rotated == 'U' || rotated == 'D') rotated = 'R';
            else if (rotated == 'R' || rotated == 'L') rotated = 'U';
            else if (rotated == 'A') rotated = 'E';
            else if (rotated == 'E') rotated = 'C';
            else if (rotated == 'C') rotated = 'B';
            else if (rotated == 'B') rotated = 'A';
        }
        return rotated;
    }
}
