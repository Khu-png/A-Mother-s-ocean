public sealed class MapAiToolSnapshot
{
    public MapAiMapData Map { get; }
    public MapAiAnalysisResult Analysis { get; }

    public MapAiToolSnapshot(MapAiMapData map, MapAiAnalysisResult analysis)
    {
        Map = map;
        Analysis = analysis;
    }
}

public static class MapAiToolApi
{
    public static MapAiToolSnapshot ReadAndAnalyze(MapAiMapData map,
        MapAiSearchBudget budget, MapAiDifficulty difficulty)
    {
        MapAiAnalysisResult analysis = MapAiAnalyzer.Analyze(map, budget, difficulty);
        return new MapAiToolSnapshot(map, analysis);
    }

    public static MapAiGenerationResult Generate(MapAiMapData current,
        bool[] locks, MapAiGenerationSettings settings)
    {
        return MapAiGenerator.Generate(current, locks, settings);
    }
}
