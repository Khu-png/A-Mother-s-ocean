using System.Collections.Generic;
using UnityEngine;

// Turns a stretch of the main route into a tunnel: the entrance and exit are put on two route
// cells, so the route can jump over what lies between them.
public static class MapAiTunnelPlacer
{
    private const int MINIMUM_SKIPPED_CELLS = 2;

    // Places `count` pairs on separate stretches of the route; false when they do not fit.
    public static bool Place(char[,] cells, List<Vector2Int> path, MapAiMapData current,
        bool[] locks, int count, System.Random random)
    {
        bool[] used = new bool[path.Count];
        for (int pair = 0; pair < count; pair++)
        {
            List<Vector2Int> options = Stretches(cells, path, current, locks, used);
            if (options.Count == 0) return false;
            // Short jumps first, so the route keeps room for the other pairs.
            if (count > 1) KeepShortest(options);
            Vector2Int pick = options[random.Next(options.Count)];
            Vector2Int entrance = path[pick.x];
            Vector2Int exit = path[pick.y];
            cells[entrance.x, entrance.y] = (char)('a' + pair);
            cells[exit.x, exit.y] = MapCode.TunnelExitCode(pair);
            for (int index = pick.x; index <= pick.y; index++) used[index] = true;
        }
        return true;
    }

    private static void KeepShortest(List<Vector2Int> options)
    {
        int shortest = int.MaxValue;
        foreach (Vector2Int option in options) shortest = Mathf.Min(shortest, option.y - option.x);
        options.RemoveAll(option => option.y - option.x > shortest);
    }

    // x = route index of the entrance, y = route index of the exit.
    private static List<Vector2Int> Stretches(char[,] cells, List<Vector2Int> path,
        MapAiMapData current, bool[] locks, bool[] used)
    {
        List<Vector2Int> options = new List<Vector2Int>();
        for (int first = 1; first < path.Count - 1; first++)
        {
            if (!CanHold(cells, path[first], current, locks)) continue;
            for (int last = first + MINIMUM_SKIPPED_CELLS + 1; last < path.Count - 1; last++)
            {
                if (used[last]) break;
                if (CanHold(cells, path[last], current, locks) && IsPlainBetween(cells, path, first, last, used))
                    options.Add(new Vector2Int(first, last));
            }
        }
        return options;
    }

    private static bool CanHold(char[,] cells, Vector2Int cell, MapAiMapData current, bool[] locks)
    {
        // A cave may take over a pipe on the route: crowded maps have too few empty cells.
        char code = cells[cell.x, cell.y];
        return (code == '.' || MapCode.IsOneWay(code))
            && !MapAiTopologyGenerator.IsLocked(cell, locks, current);
    }

    // What the tunnel jumps over must not be something the route needs to touch.
    private static bool IsPlainBetween(char[,] cells, List<Vector2Int> path, int first, int last, bool[] used)
    {
        if (used[first]) return false;
        for (int index = first + 1; index < last; index++)
        {
            char code = cells[path[index].x, path[index].y];
            if (used[index] || MapCode.IsTarget(code) || MapCode.IsRotator(code)) return false;
        }
        return true;
    }
}
