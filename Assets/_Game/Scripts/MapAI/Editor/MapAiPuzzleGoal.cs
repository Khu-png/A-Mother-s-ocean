using UnityEngine;

// What a good rotation puzzle looks like for each tier, and how close a map comes to it.
// Built from level 3 and from the designer's feedback (Docs/MapAiKnowledge.md): the solution
// must need the right number of whirlpools out of more than it needs, make the player choose
// whether to step on them, cross the whole board, and leave no pipe or whirlpool without a job.
public sealed class MapAiPuzzleGoal
{
    // Scores for maps that cannot be used: unsolvable or broken, and solvable without rotating.
    public const float REJECTED = -1000f;
    public const float NO_ROTATION_NEEDED = -500f;

    public int RotatorsNeeded { get; }
    public int RotatorsPlaced { get; }
    public int RotatorChoices { get; }
    public int MaximumSolutions { get; }
    public int MinimumSteps { get; }
    public MapAiDifficulty Difficulty { get; }

    public MapAiPuzzleGoal(MapAiDifficulty difficulty, int columns, int rows)
    {
        Difficulty = difficulty;
        int cells = columns * rows;
        float area = cells / 30f;
        bool easy = difficulty == MapAiDifficulty.Easy;
        bool hard = difficulty == MapAiDifficulty.Hard;
        RotatorsNeeded = easy ? 1 : 3;
        RotatorsPlaced = Mathf.Max(RotatorsNeeded + (easy ? 1 : 2),
            Mathf.RoundToInt((easy ? 3 : hard ? 5 : 6) * area));
        RotatorChoices = easy ? 1 : hard ? 3 : 4;
        MaximumSolutions = easy ? 6 : hard ? 3 : 2;
        MinimumSteps = Mathf.RoundToInt(cells * (easy ? 0.35f : hard ? 0.45f : 0.5f));
    }

    // Higher is better. The analysis of the map is handed back so it need not be run again.
    public float Score(string[] rows, MapAiSearchBudget budget, out MapAiAnalysisResult analysis)
    {
        analysis = null;
        if (MapAiLayoutRules.HardIssue(rows) != string.Empty) return REJECTED;
        analysis = MapAiAnalyzer.Analyze(new MapAiMapData(rows), budget, Difficulty);
        if (!analysis.IsValid || !analysis.CanComplete || analysis.SearchLimited) return REJECTED;
        MapAiRotationMetrics rotation = MapAiRotationPuzzle.Measure(rows, budget, Difficulty, analysis);
        if (!rotation.RequiresRotation) return NO_ROTATION_NEEDED;
        return Rewards(analysis, rotation) - Penalties(rows, analysis, rotation);
    }

    // Traps that last, routes that look right until the pipes turn, and real choices.
    private float Rewards(MapAiAnalysisResult analysis, MapAiRotationMetrics rotation)
    {
        int steps = analysis.CompletionPath.Count;
        return 2f * analysis.DeadEnds.Count
            + 3f * Mathf.Min(rotation.DecoyRoutes, 6)
            + 2f * Mathf.Min(analysis.DeepestDeadEnd, steps + 3)
            + 12f * Mathf.Min(rotation.RotatorChoices, RotatorChoices + 1)
            + 3f * Mathf.Min(rotation.BelievableChoices, 6);
    }

    private float Penalties(string[] rows, MapAiAnalysisResult analysis, MapAiRotationMetrics rotation)
    {
        int steps = analysis.CompletionPath.Count;
        float difficulty = MapAiDifficultyProfile.Score(MapAiDifficultyProfile.Measure(analysis)).Total;
        return 15f * Mathf.Abs(rotation.RotatorsOnRouteMin - RotatorsNeeded)
            + 15f * Mathf.Max(0, rotation.RotatorsOnRouteMax - RotatorsNeeded)
            + 30f * Mathf.Max(0, RotatorChoices - rotation.RotatorChoices)
            + 6f * Mathf.Max(0, MinimumSteps - steps)
            + 8f * Mathf.Max(0, analysis.SolutionCount - MaximumSolutions)
            + 12f * rotation.FillerSpecials
            + 3f * MapAiLayoutRules.Penalty(rows, analysis, Difficulty)
            + 2f * MapAiDifficultyProfile.Distance(difficulty, Difficulty);
    }
}
