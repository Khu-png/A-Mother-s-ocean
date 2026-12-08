using System.Collections.Generic;
using UnityEngine;

// Builds ice, cave and current maps by trial and improvement: every item is dropped on the
// board, then cells are swapped, turned or changed one at a time, keeping each change that
// brings the map closer to MapAiMechanicGoal. Locked cells are never touched, and the same
// seed always gives the same map.
public static class MapAiMechanicSearch
{
    private const int RESTARTS = 40;
    private const int STEPS_PER_RESTART = 2000;
    // Locked cells can make a perfect map impossible, so a usable one is not polished forever.
    private const int RESTARTS_AFTER_USABLE = 4;
    private const float SWAP_SHARE = 0.55f;
    private const string PIPES = "|-ABCE";
    private const string CURRENTS = "v><^";

    public static bool TryCreate(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings, out string[] rows, out MapAiAnalysisResult analysis,
        out string issue)
    {
        rows = current.ToRows();
        analysis = null;
        issue = Problem(current, locks, settings);
        if (issue != string.Empty) return false;
        MapAiMechanicGoal goal = new MapAiMechanicGoal(settings);
        MapAiMechanicLimits limits = new MapAiMechanicLimits(settings);
        float best = float.MinValue;
        int polishing = 0;
        for (int restart = 0; restart < RESTARTS && best < MapAiMechanicGoal.GOOD_ENOUGH
            && polishing <= RESTARTS_AFTER_USABLE; restart++)
        {
            if (analysis != null) polishing++;
            System.Random random = new System.Random(unchecked(settings.Seed * 31 + restart * 7919));
            char[,] cells = Seed(current, locks, settings, limits, random);
            Climb(cells, current, locks, goal, limits, random, ref best, ref rows, ref analysis);
        }
        if (analysis != null) return true;
        issue = "Chưa tìm được map mà các ô chức năng đều có tác dụng. Hãy thử lại, "
            + "bớt một ô chức năng hoặc tăng kích thước bảng.";
        return false;
    }

    private static string Problem(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings)
    {
        if (settings.HasIce && settings.TargetCount < 2) return "Cá đóng băng cần ít nhất 2 cá con.";
        int free = 0;
        for (int y = 0; y < settings.Rows; y++)
        for (int x = 0; x < settings.Columns; x++)
            if (!MapAiTopologyGenerator.IsLocked(new Vector2Int(x, y), locks, current)) free++;
        int needed = 2 + settings.TargetCount + 2 * settings.TunnelCount + settings.CurrentCount;
        return free >= needed ? string.Empty
            : "Không đủ ô trống chưa khóa cho cá con, hang và dòng chảy đã chọn.";
    }

    // Climbs from one random board; the best usable map seen so far is kept in rows.
    private static void Climb(char[,] cells, MapAiMapData current, bool[] locks,
        MapAiMechanicGoal goal, MapAiMechanicLimits limits, System.Random random,
        ref float best, ref string[] rows, ref MapAiAnalysisResult analysis)
    {
        float here = goal.Score(MapAiTopologyGenerator.ToRows(cells), out _, out _);
        for (int step = 0; step < STEPS_PER_RESTART && best < MapAiMechanicGoal.GOOD_ENOUGH; step++)
        {
            char[,] next = (char[,])cells.Clone();
            Mutate(next, current, locks, limits, random);
            string[] candidate = MapAiTopologyGenerator.ToRows(next);
            float score = goal.Score(candidate, out MapAiAnalysisResult found, out bool usable);
            if (score < here) continue;
            System.Array.Copy(next, cells, next.Length);
            here = score;
            if (!usable || score <= best) continue;
            best = score;
            rows = candidate;
            analysis = found;
        }
    }

    private static char[,] Seed(MapAiMapData current, bool[] locks, MapAiGenerationSettings settings,
        MapAiMechanicLimits limits, System.Random random)
    {
        char[,] cells = new char[settings.Columns, settings.Rows];
        List<Vector2Int> free = new List<Vector2Int>();
        for (int y = 0; y < settings.Rows; y++)
        for (int x = 0; x < settings.Columns; x++)
        {
            Vector2Int cell = new Vector2Int(x, y);
            bool locked = MapAiTopologyGenerator.IsLocked(cell, locks, current);
            cells[x, y] = locked ? current.GetCell(cell) : '.';
            if (!locked) free.Add(cell);
        }
        foreach (char item in limits.FixedItems(cells)) Place(cells, free, item, random);
        for (int i = 0; i < settings.CurrentCount - Count(cells, CURRENTS); i++)
            Place(cells, free, CURRENTS[random.Next(CURRENTS.Length)], random);
        for (int i = Count(cells, PIPES); i < limits.FewestPipes; i++)
            Place(cells, free, PIPES[random.Next(PIPES.Length)], random);
        for (int i = Count(cells, "O"); i < limits.FewestPools; i++) Place(cells, free, 'O', random);
        for (int i = Count(cells, "X"); i < limits.FewestRocks; i++) Place(cells, free, 'X', random);
        return cells;
    }

    // Swap two free cells, turn a current, or change floor, rock, pipe and whirlpool cells.
    private static void Mutate(char[,] cells, MapAiMapData current, bool[] locks,
        MapAiMechanicLimits limits, System.Random random)
    {
        Vector2Int a = RandomFree(cells, current, locks, random);
        if (random.NextDouble() < SWAP_SHARE)
        {
            Vector2Int b = RandomFree(cells, current, locks, random);
            (cells[a.x, a.y], cells[b.x, b.y]) = (cells[b.x, b.y], cells[a.x, a.y]);
            return;
        }
        char code = cells[a.x, a.y];
        if (MapCode.IsConveyor(code))
        {
            cells[a.x, a.y] = CURRENTS[random.Next(CURRENTS.Length)];
            return;
        }
        string fillers = ".X" + PIPES + "O";
        if (fillers.IndexOf(code) < 0) return;
        char changed = fillers[random.Next(fillers.Length)];
        if (limits.Allows(cells, code, changed)) cells[a.x, a.y] = changed;
    }

    private static Vector2Int RandomFree(char[,] cells, MapAiMapData current, bool[] locks,
        System.Random random)
    {
        while (true)
        {
            Vector2Int cell = new Vector2Int(random.Next(cells.GetLength(0)), random.Next(cells.GetLength(1)));
            if (!MapAiTopologyGenerator.IsLocked(cell, locks, current)) return cell;
        }
    }

    private static void Place(char[,] cells, List<Vector2Int> free, char code, System.Random random)
    {
        if (free.Count == 0) return;
        int pick = random.Next(free.Count);
        cells[free[pick].x, free[pick].y] = code;
        free.RemoveAt(pick);
    }

    private static int Count(char[,] cells, string codes)
    {
        int count = 0;
        foreach (char cell in cells)
            if (codes.IndexOf(cell) >= 0) count++;
        return count;
    }
}
