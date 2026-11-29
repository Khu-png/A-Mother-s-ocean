using System.Collections.Generic;
using UnityEngine;

// Adds the optional mechanics to a decorated map, all along the main route so it stays
// solvable: cave pairs first, then current tiles, then ice on some of the babies.
public static class MapAiMechanicPlacer
{
    private const int TARGETS_FOR_SECOND_ICE = 4;
    private const int HIGHEST_ICE = 9;

    public static bool Apply(char[,] cells, List<Vector2Int> path, MapAiMapData current,
        bool[] locks, MapAiGenerationSettings settings, System.Random random, out string issue)
    {
        issue = string.Empty;
        if (!MapAiTunnelPlacer.Place(cells, path, current, locks, settings.TunnelCount, random))
        {
            issue = "Không đặt đủ số cặp hang trên tuyến chính.";
            return false;
        }
        bool[] jumped = JumpedCells(cells, path);
        if (!PlaceCurrents(cells, path, jumped, current, locks, settings.CurrentCount, random))
        {
            issue = "Không đặt đủ số ô dòng chảy trên tuyến chính.";
            return false;
        }
        if (settings.HasIce && !PlaceIce(cells, path, jumped, current, locks, random))
        {
            issue = "Không đóng băng được: cần cá con nằm sau một cá con khác trên tuyến (từ 2 cá).";
            return false;
        }
        return true;
    }

    // A mechanic that was asked for but does not change how the map is solved is no use.
    public static string Rejection(MapAiGenerationSettings settings, MapAiAnalysisResult analysis)
    {
        if (settings.TunnelCount > 0 && analysis.TunnelsOnSolution == 0)
            return "Lời giải không cần dùng hang nào.";
        if (settings.CurrentCount > 0 && analysis.CurrentRunsOnSolution == 0)
            return "Lời giải không đi qua dòng chảy nào.";
        if (settings.HasIce && analysis.IcePoints <= 0f)
            return "Cá đóng băng không ảnh hưởng tới lời giải.";
        return string.Empty;
    }

    // Route cells between a cave entrance and its exit are never swum.
    private static bool[] JumpedCells(char[,] cells, List<Vector2Int> path)
    {
        bool[] jumped = new bool[path.Count];
        bool inside = false;
        for (int i = 0; i < path.Count; i++)
        {
            char code = cells[path[i].x, path[i].y];
            if (MapCode.IsTunnelExit(code)) inside = false;
            jumped[i] = inside;
            if (MapCode.IsTunnelEntrance(code)) inside = true;
        }
        return jumped;
    }

    // Each current points the way the route goes on, so the route can ride it. Turns are
    // listed twice: a current that bends the route is more interesting than a straight one.
    private static bool PlaceCurrents(char[,] cells, List<Vector2Int> path, bool[] jumped,
        MapAiMapData current, bool[] locks, int count, System.Random random)
    {
        for (int placed = 0; placed < count; placed++)
        {
            List<int> options = new List<int>();
            for (int i = 1; i < path.Count - 1; i++)
            {
                if (jumped[i] || !IsFree(cells, path[i], '.', current, locks)) continue;
                Vector2Int into = path[i] - path[i - 1];
                Vector2Int onward = path[i + 1] - path[i];
                if (!IsStep(into) || !IsStep(onward)) continue;
                options.Add(i);
                if (into != onward) options.Add(i);
            }
            if (options.Count == 0) return false;
            int pick = options[random.Next(options.Count)];
            cells[path[pick].x, path[pick].y] = CurrentCode(path[pick + 1] - path[pick]);
        }
        return true;
    }

    // Freezes one baby (two on busy maps) that the route reaches after others: its number is
    // how many babies the route has already rescued by then.
    private static bool PlaceIce(char[,] cells, List<Vector2Int> path, bool[] jumped,
        MapAiMapData current, bool[] locks, System.Random random)
    {
        List<Vector2Int> options = new List<Vector2Int>();
        int rescued = 0;
        for (int i = 1; i < path.Count - 1; i++)
        {
            if (jumped[i] || !MapCode.IsTarget(cells[path[i].x, path[i].y])) continue;
            if (rescued > 0 && IsFree(cells, path[i], 'T', current, locks))
                options.Add(new Vector2Int(i, Mathf.Min(rescued, HIGHEST_ICE)));
            rescued++;
        }
        if (options.Count == 0) return false;
        int wanted = rescued >= TARGETS_FOR_SECOND_ICE ? 2 : 1;
        for (int frozen = 0; frozen < wanted && options.Count > 0; frozen++)
        {
            int choice = random.Next(options.Count);
            Vector2Int cell = path[options[choice].x];
            cells[cell.x, cell.y] = (char)('0' + options[choice].y);
            options.RemoveAt(choice);
        }
        return true;
    }

    private static bool IsFree(char[,] cells, Vector2Int cell, char expected,
        MapAiMapData current, bool[] locks)
    {
        return cells[cell.x, cell.y] == expected
            && !MapAiTopologyGenerator.IsLocked(cell, locks, current);
    }

    private static bool IsStep(Vector2Int delta)
    {
        return Mathf.Abs(delta.x) + Mathf.Abs(delta.y) == 1;
    }

    // Map rows grow downwards, so a step to a larger y is a current pointing down.
    private static char CurrentCode(Vector2Int delta)
    {
        if (delta.x > 0) return '>';
        if (delta.x < 0) return '<';
        return delta.y > 0 ? 'v' : '^';
    }
}
