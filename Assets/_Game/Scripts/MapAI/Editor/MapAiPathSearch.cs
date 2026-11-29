using System.Collections.Generic;
using UnityEngine;

public static class MapAiPathSearch
{
    public static void Enumerate(MapAiMapData map, MapAiSearchBudget budget,
        MapAiAnalysisResult result)
    {
        if (!result.IsValid) return;
        bool[,] visited = new bool[map.Width, map.Height];
        List<Vector2Int> path = new List<Vector2Int> { result.Start };
        HashSet<Vector2Int> collectedTargets = new HashSet<Vector2Int>();
        List<Vector2Int> targets = map.FindTargets();
        visited[result.Start.x, result.Start.y] = true;
        Search(map, budget, result, result.Start, visited, path,
            collectedTargets, targets.Count, 0);
        MeasureDecisionPoints(map, targets, result);
    }

    private static bool Search(MapAiMapData map, MapAiSearchBudget budget,
        MapAiAnalysisResult result, Vector2Int current, bool[,] visited,
        List<Vector2Int> path, HashSet<Vector2Int> collectedTargets,
        int targetCount, int rotationPhase)
    {
        if (result.SearchExpansions >= budget.MaximumExpansions)
        {
            result.SearchLimited = true;
            return false;
        }
        if (path.Count > budget.MaximumPathLength)
        {
            result.SearchLimited = true;
            return true;
        }
        result.SearchExpansions++;
        if (current == result.Finish && collectedTargets.Count == targetCount)
        {
            result.SolutionCount++;
            if (result.Paths.Count < budget.MaximumPaths) RecordSolution(map, result, path);
            else result.SearchLimited = true;
            return true;
        }

        bool hasAvailableMove = false;
        for (int i = 0; i < MapAiMovementGraph.DirectionCount; i++)
        {
            Vector2Int next = current + MapAiMovementGraph.Direction(i);
            if (!map.Contains(next) || visited[next.x, next.y]
                || !MapAiMovementGraph.CanMove(map, current, next, rotationPhase)) continue;
            if (next == result.Finish && collectedTargets.Count < targetCount) continue;
            if (map.IsFrozenAt(next, collectedTargets.Count))
            {
                result.IceThatBlocked.Add(next);
                continue;
            }
            if (map.IsTunnelBlocked(next, visited)) continue;
            hasAvailableMove = true;
            visited[next.x, next.y] = true;
            path.Add(next);
            Vector2Int landing = EnterTunnel(map, next, visited, path);
            bool collectedTarget = MapCode.IsTarget(map.GetCell(next))
                && collectedTargets.Add(next);
            int nextRotationPhase = map.GetCell(next) == 'O'
                ? (rotationPhase + 1) % 4 : rotationPhase;
            bool shouldContinue = Search(map, budget, result, landing, visited,
                path, collectedTargets, targetCount, nextRotationPhase);
            if (landing != next) LeaveTunnel(landing, visited, path);
            if (collectedTarget) collectedTargets.Remove(next);
            path.RemoveAt(path.Count - 1);
            visited[next.x, next.y] = false;
            if (!shouldContinue) return false;
        }
        if (hasAvailableMove) return true;
        result.DeadEndLeaves++;
        result.DeepestDeadEnd = Mathf.Max(result.DeepestDeadEnd, path.Count - 1);
        if (collectedTargets.Count > 0 && collectedTargets.Count == targetCount - 1)
            RecordNearWinDeadEnd(result, path);
        return true;
    }

    // Stepping onto an entrance puts the shark out of the exit: both count as swum.
    private static Vector2Int EnterTunnel(MapAiMapData map, Vector2Int cell, bool[,] visited,
        List<Vector2Int> path)
    {
        if (!map.TryGetTunnelExit(cell, out Vector2Int exit)) return cell;
        visited[exit.x, exit.y] = true;
        path.Add(exit);
        return exit;
    }

    private static void LeaveTunnel(Vector2Int exit, bool[,] visited, List<Vector2Int> path)
    {
        path.RemoveAt(path.Count - 1);
        visited[exit.x, exit.y] = false;
    }

    private static void RecordSolution(MapAiMapData map, MapAiAnalysisResult result,
        List<Vector2Int> path)
    {
        int rotators = 0;
        foreach (Vector2Int cell in path)
        {
            if (map.GetCell(cell) == 'O') rotators++;
        }
        result.RotatorsOnSolution = result.Paths.Count == 0
            ? rotators : Mathf.Min(result.RotatorsOnSolution, rotators);
        result.Paths.Add(new List<Vector2Int>(path));
    }

    private static void RecordNearWinDeadEnd(MapAiAnalysisResult result,
        List<Vector2Int> path)
    {
        result.NearWinDeadEndCount++;
        if (path.Count <= result.LongestNearWinDeadEndPath.Count) return;
        result.LongestNearWinDeadEndPath.Clear();
        result.LongestNearWinDeadEndPath.AddRange(path);
    }

    private static void MeasureDecisionPoints(MapAiMapData map,
        List<Vector2Int> targets, MapAiAnalysisResult result)
    {
        Vector2Int finish = map.Find('F')[0];
        for (int i = 0; i < result.Paths.Count; i++)
        {
            int decisions = CountDecisionPoints(map, targets, finish, result.Paths[i]);
            result.DecisionPoints = Mathf.Max(result.DecisionPoints, decisions);
        }
    }

    private static int CountDecisionPoints(MapAiMapData map,
        List<Vector2Int> targets, Vector2Int finish, List<Vector2Int> route)
    {
        bool[,] visited = new bool[map.Width, map.Height];
        HashSet<Vector2Int> collected = new HashSet<Vector2Int>();
        int rotationPhase = 0;
        int decisions = 0;
        for (int i = 0; i < route.Count - 1; i++)
        {
            Vector2Int current = route[i];
            visited[current.x, current.y] = true;
            if (MapCode.IsTarget(map.GetCell(current))) collected.Add(current);
            if (MapCode.IsTunnelEntrance(map.GetCell(current))) continue;
            int alternatives = CountAvailableMoves(map, current, visited,
                rotationPhase, collected.Count, targets.Count, finish);
            if (alternatives > 1) decisions++;
            Vector2Int next = route[i + 1];
            if (map.GetCell(next) == 'O') rotationPhase = (rotationPhase + 1) % 4;
        }
        return decisions;
    }

    private static int CountAvailableMoves(MapAiMapData map,
        Vector2Int current, bool[,] visited, int rotationPhase,
        int collectedTargets, int targetCount, Vector2Int finish)
    {
        int count = 0;
        for (int i = 0; i < MapAiMovementGraph.DirectionCount; i++)
        {
            Vector2Int next = current + MapAiMovementGraph.Direction(i);
            if (!map.Contains(next) || visited[next.x, next.y]
                || !MapAiMovementGraph.CanMove(map, current, next, rotationPhase)) continue;
            if (next == finish && collectedTargets < targetCount) continue;
            if (map.IsFrozenAt(next, collectedTargets)) continue;
            if (map.IsTunnelBlocked(next, visited)) continue;
            count++;
        }
        return count;
    }
}
