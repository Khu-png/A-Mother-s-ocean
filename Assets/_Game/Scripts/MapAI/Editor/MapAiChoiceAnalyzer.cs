using System.Collections.Generic;
using UnityEngine;

// Where along a solution the player really has to think. At each step every other legal move
// is followed as far as it can go: a wrong move that is stuck at once is no real choice, one
// that survives a few steps is a believable trap. A rotator choice is a believable trap that
// differs from the right move in stepping on a whirlpool or not. A map whose solution has
// none of these plays itself: the player only walks from baby to baby to the gate.
// A pipe or whirlpool that is on no solution and on no believable trap does nothing at all.
public static class MapAiChoiceAnalyzer
{
    private const int BELIEVABLE_STEPS = 3;
    private const int SURVIVAL_BUDGET = 20000;
    private const int SOLUTIONS_CHECKED = 5;

    // The easiest solution decides, so both counts are the lowest over the solutions found.
    public static void Measure(MapAiMapData map, MapAiAnalysisResult analysis,
        ref MapAiRotationMetrics metrics)
    {
        if (analysis.Paths.Count == 0) return;
        metrics.BelievableChoices = int.MaxValue;
        metrics.RotatorChoices = int.MaxValue;
        Vector2Int finish = map.Find('F')[0];
        int targets = map.FindTargets().Count;
        HashSet<Vector2Int> used = new HashSet<Vector2Int>();
        for (int i = 0; i < analysis.Paths.Count; i++) used.UnionWith(analysis.Paths[i]);
        for (int i = 0; i < analysis.Paths.Count && i < SOLUTIONS_CHECKED; i++)
            MeasureRoute(map, analysis.Paths[i], finish, targets, used, ref metrics);
        metrics.FillerSpecials = CountFiller(map, used);
    }

    private static int CountFiller(MapAiMapData map, HashSet<Vector2Int> used)
    {
        int filler = 0;
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            Vector2Int cell = new Vector2Int(x, y);
            char code = map.GetCell(cell);
            if ((MapCode.IsOneWay(code) || MapCode.IsRotator(code)) && !used.Contains(cell)) filler++;
        }
        return filler;
    }

    // Cells on the first steps of every believable trap are added to used.
    private static void MeasureRoute(MapAiMapData map, List<Vector2Int> route, Vector2Int finish,
        int targets, HashSet<Vector2Int> used, ref MapAiRotationMetrics metrics)
    {
        bool[,] visited = new bool[map.Width, map.Height];
        int collected = 0;
        int phase = 0;
        int believable = 0;
        int rotatorChoices = 0;
        for (int i = 0; i < route.Count - 1; i++)
        {
            Vector2Int at = route[i];
            visited[at.x, at.y] = true;
            if (i > 0 && MapCode.IsTarget(map.GetCell(at))) collected++;
            if (i > 0 && map.GetCell(at) == 'O') phase = (phase + 1) % 4;
            List<Vector2Int> moves = Moves(map, at, visited, phase, collected, targets, finish);
            if (moves.Count < 2) continue;
            bool rightIsRotator = map.GetCell(route[i + 1]) == 'O';
            bool trap = false;
            bool rotatorTrap = false;
            foreach (Vector2Int move in moves)
            {
                if (move == route[i + 1]) continue;
                int budget = SURVIVAL_BUDGET;
                List<Vector2Int> trail = new List<Vector2Int>();
                if (Survive(map, move, finish, targets, visited, collected, phase, trail, ref budget) < BELIEVABLE_STEPS)
                    continue;
                used.UnionWith(trail);
                trap = true;
                rotatorTrap |= (map.GetCell(move) == 'O') != rightIsRotator;
            }
            if (trap) believable++;
            if (rotatorTrap) rotatorChoices++;
        }
        metrics.BelievableChoices = Mathf.Min(metrics.BelievableChoices, believable);
        metrics.RotatorChoices = Mathf.Min(metrics.RotatorChoices, rotatorChoices);
    }

    // Steps a move can go on before it is stuck; reaching the gate counts as going on for good.
    // trail ends up holding the cells of the first way found that lasts long enough.
    private static int Survive(MapAiMapData map, Vector2Int at, Vector2Int finish, int targets,
        bool[,] visited, int collected, int phase, List<Vector2Int> trail, ref int budget)
    {
        if (--budget < 0) return 0;
        trail.Add(at);
        if (at == finish) return BELIEVABLE_STEPS;
        visited[at.x, at.y] = true;
        int nowCollected = collected + (MapCode.IsTarget(map.GetCell(at)) ? 1 : 0);
        int nowPhase = map.GetCell(at) == 'O' ? (phase + 1) % 4 : phase;
        int longest = 0;
        foreach (Vector2Int move in Moves(map, at, visited, nowPhase, nowCollected, targets, finish))
        {
            int count = trail.Count;
            longest = Mathf.Max(longest, Survive(map, move, finish, targets, visited, nowCollected, nowPhase, trail, ref budget));
            if (longest + 1 >= BELIEVABLE_STEPS) break;
            trail.RemoveRange(count, trail.Count - count);
        }
        visited[at.x, at.y] = false;
        if (longest + 1 < BELIEVABLE_STEPS && trail.Count > 0 && trail[trail.Count - 1] == at) trail.RemoveAt(trail.Count - 1);
        return longest + 1;
    }

    private static List<Vector2Int> Moves(MapAiMapData map, Vector2Int at, bool[,] visited,
        int phase, int collected, int targets, Vector2Int finish)
    {
        List<Vector2Int> moves = new List<Vector2Int>(4);
        for (int i = 0; i < MapAiMovementGraph.DirectionCount; i++)
        {
            Vector2Int next = at + MapAiMovementGraph.Direction(i);
            if (!map.Contains(next) || visited[next.x, next.y]
                || !MapAiMovementGraph.CanMove(map, at, next, phase)) continue;
            if (next == finish && collected < targets) continue;
            if (map.IsFrozenAt(next, collected)) continue;
            moves.Add(next);
        }
        return moves;
    }
}
