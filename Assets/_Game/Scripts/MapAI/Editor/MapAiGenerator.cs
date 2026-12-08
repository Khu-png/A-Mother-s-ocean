using System;
using UnityEngine;

public static class MapAiGenerator
{
    public const int VERSION = 8;
    private const int MAX_ATTEMPTS = 16;

    public static MapAiGenerationResult Generate(MapAiMapData current,
        bool[] locks, MapAiGenerationSettings settings)
    {
        string validationIssue = Validate(current, locks, settings);
        if (validationIssue != string.Empty)
            return Failure(current.ToRows(), validationIssue, settings);

        if (UsesPuzzleSearch(settings)) return GeneratePuzzle(current, locks, settings);
        if (UsesMechanicSearch(settings)) return GenerateMechanic(current, locks, settings);
        string[] lastRows = current.ToRows();
        string lastIssue = "Không tìm được cấu hình hợp lệ trong ngân sách sinh map.";
        bool foundCandidate = false;
        int bestScore = int.MinValue;
        MapAiAnalysisResult bestAnalysis = new MapAiAnalysisResult();
        for (int attempt = 0; attempt < MAX_ATTEMPTS; attempt++)
        {
            int attemptSeed = unchecked(settings.Seed ^ VERSION ^ (attempt * 486187739));
            System.Random random = new System.Random(attemptSeed);
            if (!MapAiTopologyGenerator.TryCreate(current, locks, settings,
                random, out char[,] cells, out System.Collections.Generic.List<Vector2Int> path,
                out lastIssue)) continue;
            if (!MapAiTileDecorator.TryDecorate(cells, path, current, locks,
                settings, random, out lastIssue)) continue;
            string[] candidateRows = MapAiTopologyGenerator.ToRows(cells);
            lastIssue = MapAiLayoutRules.HardIssue(candidateRows);
            if (lastIssue != string.Empty) continue;
            MapAiAnalysisResult analysis = MapAiAnalyzer.Analyze(
                new MapAiMapData(candidateRows), settings.SearchBudget, settings.Difficulty);
            if (!analysis.IsValid || !analysis.CanComplete)
            {
                lastIssue = analysis.CompletionSearchLimited
                    ? "Ngân sách phân tích chưa chứng minh được tuyến hoàn thành."
                    : "Map sinh ra không có tuyến hoàn thành hợp lệ.";
                continue;
            }
            int score = ScoreCandidate(analysis, settings.Difficulty, candidateRows);
            if (foundCandidate && score <= bestScore) continue;
            foundCandidate = true;
            bestScore = score;
            lastRows = candidateRows;
            bestAnalysis = analysis;
        }
        if (foundCandidate)
            return new MapAiGenerationResult(true,
                $"Hạt giống {settings.Seed}, bộ tạo v{VERSION}; điểm tốt nhất {bestScore}.",
                lastRows, bestAnalysis);
        return Failure(lastRows, lastIssue, settings);
    }

    // Whirlpool puzzles are built like level 3. Ice, caves and currents have their own search;
    // the maze builder only makes maps with rocks and one-way pipes.
    public static bool UsesPuzzleSearch(MapAiGenerationSettings settings)
    {
        return settings.HasRotate && !UsesMechanicSearch(settings);
    }

    private static bool UsesMechanicSearch(MapAiGenerationSettings settings)
    {
        return settings.HasIce || settings.HasTunnel || settings.HasCurrent;
    }

    private static MapAiGenerationResult GeneratePuzzle(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings)
    {
        if (!MapAiPuzzleSearch.TryCreate(current, locks, settings, out string[] rows,
            out MapAiAnalysisResult analysis, out string issue))
            return Failure(current.ToRows(), issue, settings);
        return Searched("bộ tạo câu đố xoáy nước", rows, analysis, settings);
    }

    private static MapAiGenerationResult GenerateMechanic(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings)
    {
        if (!MapAiMechanicSearch.TryCreate(current, locks, settings, out string[] rows,
            out MapAiAnalysisResult analysis, out string issue))
            return Failure(current.ToRows(), issue, settings);
        return Searched("bộ tạo băng, hang, dòng chảy", rows, analysis, settings);
    }

    private static MapAiGenerationResult Searched(string builder, string[] rows,
        MapAiAnalysisResult analysis, MapAiGenerationSettings settings)
    {
        float score = MapAiDifficultyProfile.Score(MapAiDifficultyProfile.Measure(analysis)).Total;
        return new MapAiGenerationResult(true,
            $"Hạt giống {settings.Seed}, {builder} v{VERSION}; điểm độ khó {score:0}.",
            rows, analysis);
    }

    // Closer to the tier's difficulty band is better; ugly layouts cost points.
    private static int ScoreCandidate(MapAiAnalysisResult analysis,
        MapAiDifficulty difficulty, string[] rows)
    {
        float difficultyScore = MapAiDifficultyProfile.Score(
            MapAiDifficultyProfile.Measure(analysis)).Total;
        int score = -Mathf.RoundToInt(MapAiDifficultyProfile.Distance(difficultyScore, difficulty))
            - MapAiLayoutRules.Penalty(rows, analysis, difficulty);
        if (analysis.SearchLimited) score--;
        return score;
    }

    private static string Validate(MapAiMapData current, bool[] locks,
        MapAiGenerationSettings settings)
    {
        if (locks.Length != current.Width * current.Height)
            return "Dữ liệu khóa ô không khớp kích thước document.";
        if (settings.Columns != current.Width || settings.Rows != current.Height)
            return "Hãy resize document theo kích thước đã chọn trước khi sinh map.";
        if (settings.Columns < MapBuilderLimits.MIN_SIZE
            || settings.Columns > MapBuilderLimits.MAX_COLUMNS
            || settings.Rows < MapBuilderLimits.MIN_SIZE
            || settings.Rows > MapBuilderLimits.MAX_ROWS)
            return "Kích thước nằm ngoài giới hạn project hiện tại.";
        int totalCells = settings.Columns * settings.Rows;
        if (settings.TargetCount < 0 || settings.TargetCount > totalCells - 2)
            return "Số target vượt quá số ô có thể sử dụng.";
        if (!IsRatio(settings.RockRatio) || !IsRatio(settings.RotateRatio)
            || !IsRatio(settings.StraightOneWayRatio)
            || !IsRatio(settings.CornerOneWayRatio))
            return "Các tỷ lệ sinh map phải nằm trong khoảng 0% đến 100%.";
        int rockCount = Mathf.RoundToInt(totalCells * settings.RockRatio);
        if (totalCells - rockCount < settings.TargetCount + 2)
            return "Tỷ lệ đá không chừa đủ chỗ cho S, F và target.";
        float specialRatio = settings.RotateRatio + settings.StraightOneWayRatio
            + settings.CornerOneWayRatio;
        return specialRatio <= 1f
            ? string.Empty : "Tổng tỷ lệ ô xoay và one-way không được vượt 100%.";
    }

    private static bool IsRatio(float value)
    {
        return value >= 0f && value <= 1f;
    }

    private static MapAiGenerationResult Failure(string[] rows, string issue,
        MapAiGenerationSettings settings)
    {
        MapAiAnalysisResult analysis = MapAiAnalyzer.Analyze(
            new MapAiMapData(rows), settings.SearchBudget, settings.Difficulty);
        return new MapAiGenerationResult(false, issue, rows, analysis);
    }
}
