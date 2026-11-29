using System.Collections.Generic;
using UnityEngine;

// How much ice, caves and currents matter to the solved map. Only what really shapes the
// solution counts.
public static class MapAiMechanicMetrics
{
    private const float POINTS_PER_ICE = 4f;
    private const float POINTS_PER_EXTRA_COUNT = 2f;

    public static void Measure(MapAiMapData map, MapAiAnalysisResult result)
    {
        if (!result.CanComplete) return;
        CountRoute(map, result);
        MeasureIce(map, result);
    }

    // Caves used and separate current rides on the shortest solution.
    private static void CountRoute(MapAiMapData map, MapAiAnalysisResult result)
    {
        List<Vector2Int> route = result.CompletionPath;
        for (int i = 0; i < route.Count - 1; i++)
        {
            if (map.TryGetTunnelExit(route[i], out Vector2Int exit) && route[i + 1] == exit)
                result.TunnelsOnSolution++;
            if (MapCode.IsConveyor(map.GetCell(route[i + 1]))
                && !MapCode.IsConveyor(map.GetCell(route[i])))
                result.CurrentRunsOnSolution++;
        }
    }

    // Ice counts only where it really gets in the way: a frozen baby that could have been
    // reached too early. One the route can only reach once thawed changes nothing.
    private static void MeasureIce(MapAiMapData map, MapAiAnalysisResult result)
    {
        foreach (Vector2Int cell in result.IceThatBlocked)
        {
            result.IcePoints += POINTS_PER_ICE
                + POINTS_PER_EXTRA_COUNT * (MapCode.IceThreshold(map.GetCell(cell)) - 1);
        }
    }
}
