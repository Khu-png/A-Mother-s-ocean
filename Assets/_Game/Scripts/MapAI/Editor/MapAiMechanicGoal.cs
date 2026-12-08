using System.Collections.Generic;
using UnityEngine;

// What a good ice, cave or current map looks like for each tier, and how close a map comes to
// it. Every solution has to use the ticked features, so none of them is only decoration.
public sealed class MapAiMechanicGoal
{
    // A usable map this close to the goal is kept without searching further.
    public const float GOOD_ENOUGH = -4f;
    private const float UNSOLVABLE = -3000f;
    private const float TOO_OPEN = -2500f;
    private const float UNUSED_FEATURE = 100f;
    private const float UGLY = 30f;
    // Each point outside the tier costs more than a map is allowed to miss by.
    private const float TIER_POINT = 5f;
    private const int START_GATE_DISTANCE = 3;

    private readonly MapAiGenerationSettings settings;
    private readonly int lowScore;
    private readonly int highScore;
    private readonly int mostSolutions;
    private readonly int fewestDeadEnds;
    private readonly int fewestSteps;

    public MapAiMechanicGoal(MapAiGenerationSettings settings)
    {
        this.settings = settings;
        bool easy = settings.Difficulty == MapAiDifficulty.Easy;
        bool hard = settings.Difficulty == MapAiDifficulty.Hard;
        lowScore = easy ? 34 : hard ? 52 : 76;
        highScore = easy ? 49 : hard ? 74 : 100;
        mostSolutions = easy ? 6 : hard ? 3 : 2;
        fewestDeadEnds = easy ? 3 : hard ? 6 : 8;
        float share = easy ? 0.35f : hard ? 0.45f : 0.5f;
        fewestSteps = Mathf.RoundToInt(settings.Columns * settings.Rows * share);
    }

    // Higher is better, 0 is perfect. usable means the map may be handed to the designer.
    public float Score(string[] rows, out MapAiAnalysisResult analysis, out bool usable)
    {
        analysis = null;
        usable = false;
        MapAiMapData map = new MapAiMapData(rows);
        float ugly = UGLY * LookFaults(map);
        if (MapAiLayoutRules.HardIssue(rows) != string.Empty) return UNSOLVABLE - ugly;
        analysis = MapAiAnalyzer.Analyze(map, settings.SearchBudget, settings.Difficulty);
        if (!analysis.IsValid || !analysis.CanComplete) return UNSOLVABLE - ugly;
        if (analysis.SearchLimited) return TOO_OPEN - ugly;
        float penalty = ugly + DifficultyPenalty(analysis) + FeaturePenalty(map, analysis)
            + MapAiLayoutRules.Penalty(rows, analysis, settings.Difficulty);
        usable = Rejection(analysis) == string.Empty && NeedsRotation(rows, analysis);
        return -(usable ? penalty : penalty + UNUSED_FEATURE);
    }

    private float DifficultyPenalty(MapAiAnalysisResult analysis)
    {
        int score = Mathf.RoundToInt(
            MapAiDifficultyProfile.Score(MapAiDifficultyProfile.Measure(analysis)).Total);
        return TIER_POINT * (Mathf.Max(0, lowScore - score) + Mathf.Max(0, score - highScore))
            + 4f * Mathf.Max(0, analysis.SolutionCount - mostSolutions)
            + 4f * Mathf.Max(0, fewestDeadEnds - analysis.DeadEnds.Count)
            + 6f * Mathf.Max(0, fewestSteps - analysis.CompletionPath.Count);
    }

    // A feature that was asked for but does not change how the map is solved is no use.
    private string Rejection(MapAiAnalysisResult analysis)
    {
        if (settings.TunnelCount > 0 && analysis.TunnelsOnSolution == 0) return "hang";
        if (settings.CurrentCount > 0 && analysis.CurrentRunsOnSolution == 0) return "dòng chảy";
        if (settings.HasIce && analysis.IcePoints <= 0f) return "băng";
        return string.Empty;
    }

    private bool NeedsRotation(string[] rows, MapAiAnalysisResult analysis)
    {
        return !settings.HasRotate || MapAiRotationPuzzle.Measure(
            rows, settings.SearchBudget, settings.Difficulty, analysis).RequiresRotation;
    }

    // Solutions that skip a feature, features no solution touches and floor nobody swims.
    private float FeaturePenalty(MapAiMapData map, MapAiAnalysisResult analysis)
    {
        HashSet<Vector2Int> used = new HashSet<Vector2Int>();
        int skipped = 0;
        foreach (List<Vector2Int> path in analysis.Paths)
        {
            used.UnionWith(path);
            skipped += SkippedFeatures(map, path);
        }
        float penalty = 24f * skipped / Mathf.Max(1, analysis.Paths.Count);
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            Vector2Int cell = new Vector2Int(x, y);
            if (used.Contains(cell)) continue;
            char code = map.GetCell(cell);
            if (IsSpecial(code)) penalty += 3f;
            else if (!MapCode.IsBlock(code)) penalty += 0.25f;
        }
        return penalty + 8f * Mathf.Max(0, FrozenBabies() - analysis.IceThatBlocked.Count);
    }

    private int SkippedFeatures(MapAiMapData map, List<Vector2Int> path)
    {
        int pipes = 0, pools = 0, arrows = 0, caves = 0;
        foreach (Vector2Int cell in path)
        {
            char code = map.GetCell(cell);
            if (MapCode.IsOneWay(code)) pipes++;
            else if (MapCode.IsRotator(code)) pools++;
            else if (MapCode.IsConveyor(code)) arrows++;
            else if (MapCode.IsTunnelEntrance(code)) caves++;
        }
        int skipped = settings.HasOneWay && pipes < 2 ? 1 : 0;
        if (settings.HasRotate && pools == 0) skipped++;
        if (arrows < Mathf.Min(2, settings.CurrentCount)) skipped++;
        return caves < settings.TunnelCount ? skipped + 1 : skipped;
    }

    private int FrozenBabies()
    {
        return settings.HasIce ? Mathf.Clamp(settings.TargetCount - 1, 0, 9) : 0;
    }

    private static bool IsSpecial(char code)
    {
        return MapCode.IsOneWay(code) || MapCode.IsRotator(code)
            || MapCode.IsConveyor(code) || MapCode.IsTunnel(code);
    }

    // Start beside the gate, a current pushing into a wall, a cave right next to its own exit.
    private static int LookFaults(MapAiMapData map)
    {
        List<Vector2Int> starts = map.Find('S');
        List<Vector2Int> gates = map.Find('F');
        int faults = Distance(starts[0], gates[0]) < START_GATE_DISTANCE ? 1 : 0;
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            Vector2Int cell = new Vector2Int(x, y);
            char code = map.GetCell(cell);
            if (MapCode.IsConveyor(code) && !PointsSomewhere(map, cell, code)) faults++;
            if (MapCode.IsTunnelEntrance(code) && map.TryGetTunnelExit(cell, out Vector2Int exit)
                && Distance(cell, exit) < 2) faults++;
        }
        return faults;
    }

    // Map rows grow downwards, so the game's "up" is a smaller y here.
    private static bool PointsSomewhere(MapAiMapData map, Vector2Int cell, char code)
    {
        Vector2Int way = MapCode.ConveyorDirection(code);
        return MapAiMovementGraph.CanMove(map, cell, cell + new Vector2Int(way.x, -way.y));
    }

    private static int Distance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
