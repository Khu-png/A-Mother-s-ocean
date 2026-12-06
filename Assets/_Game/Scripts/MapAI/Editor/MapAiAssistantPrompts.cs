using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// What the map assistant tells Gemini. The ticked settings become a request template; Gemini
// answers with where the key cells go, the puzzle generator builds the rest of the map around
// them and the analyzer checks it, so every map handed out is still playable.
public static class MapAiAssistantPrompts
{
    private const string KNOWLEDGE_FILE = "Docs/MapAiKnowledge.md";

    // The designer's knowledge file goes with every question so Gemini knows the game.
    public static string System()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string knowledge = File.ReadAllText(Path.Combine(root, KNOWLEDGE_FILE));
        return "Bạn là trợ lý thiết kế level cho game giải đố A Mother's Ocean. Luôn trả lời bằng "
            + "tiếng Việt, ngắn gọn, dễ hiểu với người không chuyên. Dưới đây là toàn bộ kiến thức "
            + "về luật chơi và cách đánh giá bản đồ:\n\n" + knowledge;
    }

    // The ticked settings as one line, shown in the panel and sent to Gemini.
    public static string Request(MapAiGenerationSettings settings)
    {
        string rocks = settings.HasRocks ? $"{Mathf.RoundToInt(settings.RockRatio * 100f)}%" : "không có";
        return $"Tạo map {settings.Columns}x{settings.Rows}, độ khó: {DifficultyName(settings.Difficulty)}, "
            + $"số cá con: {settings.TargetCount}, tỉ lệ đá: {rocks}, ô chức năng: {Features(settings)}.";
    }

    public static string Layout(MapAiGenerationSettings settings, string note)
    {
        string extra = note.Length > 0 ? $"\nGhi chú thêm của người thiết kế: \"{note}\"" : string.Empty;
        return Request(settings) + extra + "\n" + LayoutRules(settings);
    }

    // The map on the grid plus the designer's request: Gemini answers with a better layout of key cells.
    public static string Revise(string[] rows, MapAiAnalysisResult analysis,
        MapAiGenerationSettings settings, string note)
    {
        string request = note.Length > 0 ? $"\"{note}\""
            : "không có, hãy tự cải thiện map cho đúng độ khó đã chọn";
        return Describe(rows, analysis, settings) + "\n\n"
            + $"Người thiết kế muốn SỬA map này. Yêu cầu sửa: {request}\n"
            + "Mục tiêu sau khi sửa: " + Request(settings) + "\n" + LayoutRules(settings);
    }

    private static string LayoutRules(MapAiGenerationSettings settings)
    {
        MapAiPuzzleGoal goal = new MapAiPuzzleGoal(settings.Difficulty, settings.Columns, settings.Rows);
        string cells = MapAiGenerator.UsesPuzzleSearch(settings)
            ? $"1 xuất phát, 1 cổng đích, đúng {settings.TargetCount} cá con và từ {goal.RotatorsNeeded} đến "
              + $"{goal.RotatorsPlaced} xoáy nước gom gần nhau để người chơi phải chọn giẫm hay không"
            : "chỉ 1 xuất phát và 1 cổng đích; để mảng babies và whirlpools rỗng, bộ sinh map tự đặt cá con";
        return $"Bảng có {settings.Columns} cột (x từ 0 bên trái) và {settings.Rows} hàng (y từ 0 trên cùng).\n"
            + $"Hãy đặt các ô chính: {cells}. "
            + "Bộ sinh map sẽ tự xếp ống, đá và ô trống xung quanh, nên chỉ chọn vị trí sao cho lời giải phải "
            + "đi khắp bảng (cả nửa trái lẫn nửa phải), xuất phát và đích xa nhau, có chỗ để bẫy như level 3.\n"
            + "Thời gian chơi là bội của 30 giây. Level làm tay: Dễ 60-120 giây, Khó 120-180 giây, "
            + "Siêu khó 180-240 giây; bảng to hoặc nhiều cá con thì cho thêm.\n"
            + "Chỉ trả về một đối tượng JSON đúng dạng:\n"
            + "{\"start\": {\"x\": 0, \"y\": 0}, \"finish\": {\"x\": 0, \"y\": 0}, \"babies\": [{\"x\": 0, \"y\": 0}], "
            + "\"whirlpools\": [{\"x\": 0, \"y\": 0}], \"seconds\": 120, \"note\": \"một câu giải thích ý tưởng bố cục\"}";
    }

    // Reads Gemini's layout; false with the reason when it cannot be used.
    public static bool TryReadLayout(string json, MapAiGenerationSettings settings,
        out MapAiAssistantLayout layout, out string message)
    {
        try
        {
            layout = JsonUtility.FromJson<MapAiAssistantLayout>(json);
        }
        catch (ArgumentException)
        {
            layout = null;
            message = "Gemini trả lời sai định dạng. Hãy bấm lại.";
            return false;
        }
        MapAiPuzzleGoal goal = new MapAiPuzzleGoal(settings.Difficulty, settings.Columns, settings.Rows);
        bool puzzle = MapAiGenerator.UsesPuzzleSearch(settings);
        message = layout.Problem(settings, puzzle ? settings.TargetCount : 0, puzzle ? goal.RotatorsPlaced : 0);
        if (message != string.Empty) return false;
        message = $"Gemini: {layout.note} Thời gian: {DescribeTime(layout.Seconds)}.";
        return true;
    }

    public static string Explain(string[] rows, MapAiAnalysisResult analysis, MapAiGenerationSettings settings)
    {
        return Describe(rows, analysis, settings) + "\n\nGiải thích cho người thiết kế: bản đồ này chơi ra sao, "
            + "đường giải đi thế nào, người chơi dễ đi sai ở đâu và vì sao, điểm yếu nếu có và một hai gợi ý "
            + "sửa cụ thể theo toạ độ. Tối đa khoảng 200 chữ, dùng gạch đầu dòng.";
    }

    // The map and what the analyzer found, as Gemini reads it.
    private static string Describe(string[] rows, MapAiAnalysisResult analysis, MapAiGenerationSettings settings)
    {
        StringBuilder prompt = new StringBuilder("Bản đồ (hàng trên cùng trước, toạ độ (cột,hàng) tính từ 0):\n");
        foreach (string row in rows) prompt.AppendLine(row);
        prompt.AppendLine().AppendLine("Kết quả bộ phân tích:");
        prompt.AppendLine($"- Chơi được: {(analysis.IsValid && analysis.CanComplete ? "có" : "không")}");
        foreach (string issue in analysis.Issues) prompt.AppendLine($"- Lỗi: {issue}");
        if (analysis.CanComplete) AppendSolution(prompt, rows, analysis, settings);
        return prompt.ToString().TrimEnd();
    }

    private static void AppendSolution(StringBuilder prompt, string[] rows, MapAiAnalysisResult analysis,
        MapAiGenerationSettings settings)
    {
        MapAiDifficultyScore score = MapAiDifficultyProfile.Score(MapAiDifficultyProfile.Measure(analysis));
        MapAiRotationMetrics rotation = MapAiRotationPuzzle.Measure(rows, settings.SearchBudget,
            settings.Difficulty, analysis);
        prompt.AppendLine($"- Điểm độ khó {Mathf.RoundToInt(score.Total)}/100, xếp loại "
            + DifficultyName(MapAiDifficultyProfile.Classify(score.Total)));
        prompt.AppendLine($"- Số lời giải: {analysis.Paths.Count}, số ngõ cụt: {analysis.DeadEnds.Count}, "
            + $"ngõ cụt sâu nhất: {analysis.DeepestDeadEnd} bước");
        prompt.AppendLine($"- Xoáy nước trên lời giải: {rotation.RotatorsOnRouteMin}-{rotation.RotatorsOnRouteMax}, "
            + $"lựa chọn giẫm xoáy: {rotation.RotatorChoices}, ống/xoáy thừa: {rotation.FillerSpecials}");
        prompt.Append("- Lời giải ngắn nhất:");
        foreach (Vector2Int cell in analysis.CompletionPath) prompt.Append($" ({cell.x},{cell.y})");
        prompt.AppendLine();
    }

    private static string Features(MapAiGenerationSettings settings)
    {
        List<string> names = new List<string>();
        if (settings.HasOneWay) names.Add("ống một chiều");
        if (settings.HasRotate) names.Add("xoáy nước (ô đổi chiều)");
        if (settings.HasIce) names.Add("cá con đóng băng");
        if (settings.HasTunnel) names.Add($"{settings.TunnelCount} cặp hang đá");
        if (settings.HasCurrent) names.Add($"{settings.CurrentCount} ô dòng chảy");
        return names.Count == 0 ? "không có" : string.Join(", ", names);
    }

    private static string DifficultyName(MapAiDifficulty difficulty)
    {
        return difficulty == MapAiDifficulty.Easy ? "Dễ" : difficulty == MapAiDifficulty.Hard ? "Khó" : "Siêu khó";
    }

    // "2 phút 30 giây" rather than "150 giây".
    private static string DescribeTime(int seconds)
    {
        int minutes = seconds / 60;
        int rest = seconds % 60;
        if (minutes == 0) return $"{rest} giây";
        return rest == 0 ? $"{minutes} phút" : $"{minutes} phút {rest} giây";
    }
}
