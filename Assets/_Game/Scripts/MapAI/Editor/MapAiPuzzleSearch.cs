using System.Collections.Generic;
using UnityEngine;

// Builds a rotation puzzle the way level 3 is built, instead of carving a maze: an open board
// gets its start, gate, babies, whirlpools, pipes and a few rocks, then cells are swapped or
// changed one at a time, keeping every change that brings the map closer to MapAiPuzzleGoal.
// Locked cells are never touched. The same seed always gives the same map.
public static class MapAiPuzzleSearch
{
    private const int RESTARTS = 4;
    private const int STEPS_PER_RESTART = 450;
    private const float SWAP_SHARE = 0.6f;
    private const float PLAIN_SHARE = 0.4f;
    private const float PIPE_SHARE = 0.85f;
    private const float PIPE_RATIO = 0.22f;
    private const float MOST_ROCKS = 0.18f;
    private static readonly char[] PIPES = { '|', '-', 'A', 'B', 'C', 'E' };

    public static bool TryCreate(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings, out string[] rows, out MapAiAnalysisResult analysis,
        out string issue)
    {
        MapAiPuzzleGoal goal = new MapAiPuzzleGoal(settings.Difficulty, settings.Columns, settings.Rows);
        rows = current.ToRows();
        analysis = null;
        if (System.Array.TrueForAll(locks, locked => locked))
        {
            issue = "Mọi ô đều bị khóa nên không còn gì để sắp xếp.";
            return false;
        }
        float best = float.MinValue;
        for (int restart = 0; restart < RESTARTS; restart++)
        {
            System.Random random = new System.Random(unchecked(settings.Seed * 31 + restart * 7919));
            char[,] cells = Seed(current, locks, settings, goal, random);
            float score = Climb(cells, current, locks, settings, goal, random, out MapAiAnalysisResult found);
            if (score <= best || found == null) continue;
            best = score;
            rows = MapAiTopologyGenerator.ToRows(cells);
            analysis = found;
        }
        issue = analysis == null ? "Không tìm được bản đồ giải được mà bắt buộc xoay ống." : string.Empty;
        return analysis != null;
    }

    private static float Climb(char[,] cells, MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings, MapAiPuzzleGoal goal, System.Random random,
        out MapAiAnalysisResult analysis)
    {
        float best = goal.Score(MapAiTopologyGenerator.ToRows(cells), settings.SearchBudget, out analysis);
        if (best <= MapAiPuzzleGoal.NO_ROTATION_NEEDED) analysis = null;
        for (int step = 0; step < STEPS_PER_RESTART; step++)
        {
            char[,] next = (char[,])cells.Clone();
            Mutate(next, current, locks, settings, random);
            float score = goal.Score(MapAiTopologyGenerator.ToRows(next), settings.SearchBudget,
                out MapAiAnalysisResult nextAnalysis);
            if (score < best) continue;
            System.Array.Copy(next, cells, next.Length);
            best = score;
            if (score > MapAiPuzzleGoal.NO_ROTATION_NEEDED) analysis = nextAnalysis;
        }
        return analysis == null ? float.MinValue : best;
    }

    private static char[,] Seed(MapAiMapData current, bool[] locks, MapAiGenerationSettings settings,
        MapAiPuzzleGoal goal, System.Random random)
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
        int area = settings.Columns * settings.Rows;
        Place(cells, free, 'S', 1 - Count(cells, 'S'), random);
        Place(cells, free, 'F', 1 - Count(cells, 'F'), random);
        Place(cells, free, 'T', settings.TargetCount - Count(cells, 'T'), random);
        Place(cells, free, 'O', goal.RotatorsPlaced - Count(cells, 'O'), random);
        int rocks = settings.HasRocks ? Mathf.RoundToInt(area * Mathf.Min(settings.RockRatio, MOST_ROCKS)) : 0;
        Place(cells, free, 'X', rocks - Count(cells, 'X'), random);
        int pipes = Mathf.RoundToInt(area * PIPE_RATIO);
        for (int i = 0; i < pipes && free.Count > 0; i++) Place(cells, free, PIPES[random.Next(PIPES.Length)], 1, random);
        return cells;
    }

    // Swap two free cells, or turn a plain, pipe or rock cell into another of those.
    private static void Mutate(char[,] cells, MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings, System.Random random)
    {
        Vector2Int a = RandomFree(cells, current, locks, random);
        if (random.NextDouble() < SWAP_SHARE)
        {
            Vector2Int b = RandomFree(cells, current, locks, random);
            (cells[a.x, a.y], cells[b.x, b.y]) = (cells[b.x, b.y], cells[a.x, a.y]);
            return;
        }
        char code = cells[a.x, a.y];
        if (code != '.' && code != 'X' && !MapCode.IsOneWay(code)) return;
        double roll = random.NextDouble();
        if (roll < PLAIN_SHARE) cells[a.x, a.y] = '.';
        else if (roll < PIPE_SHARE) cells[a.x, a.y] = PIPES[random.Next(PIPES.Length)];
        else if (settings.HasRocks) cells[a.x, a.y] = 'X';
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

    private static void Place(char[,] cells, List<Vector2Int> free, char code, int count,
        System.Random random)
    {
        for (int i = 0; i < count && free.Count > 0; i++)
        {
            int pick = random.Next(free.Count);
            cells[free[pick].x, free[pick].y] = code;
            free.RemoveAt(pick);
        }
    }

    private static int Count(char[,] cells, char code)
    {
        int count = 0;
        foreach (char cell in cells)
            if (cell == code) count++;
        return count;
    }
}
