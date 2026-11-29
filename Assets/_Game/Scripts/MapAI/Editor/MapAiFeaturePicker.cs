using UnityEditor;

// The tile choices of the map generator. Rocks are plain terrain; of the feature tiles a map
// may hold at most MAXIMUM_FEATURES kinds, so once that many are ticked the others are hidden.
public static class MapAiFeaturePicker
{
    public const int MAXIMUM_FEATURES = 3;

    public static void Draw(MapAiGenerationSettings settings)
    {
        settings.HasRocks = EditorGUILayout.ToggleLeft("Có ô đá", settings.HasRocks);
        if (settings.HasRocks) settings.RockRatio = RatioField("Tỷ lệ đá", settings.RockRatio, 0.75f);
        EditorGUILayout.LabelField($"Ô chức năng ({Count(settings)}/{MAXIMUM_FEATURES})",
            EditorStyles.boldLabel);
        DrawOneWay(settings);
        DrawRotate(settings);
        if (Offer(settings, settings.HasIce))
            settings.HasIce = EditorGUILayout.ToggleLeft("Có cá con đóng băng", settings.HasIce);
        DrawTunnel(settings);
        DrawCurrent(settings);
        if (Count(settings) >= MAXIMUM_FEATURES)
            EditorGUILayout.HelpBox($"Không được để quá {MAXIMUM_FEATURES} ô chức năng. "
                + "Bỏ tích một ô để chọn ô khác.", MessageType.Info);
    }

    private static int Count(MapAiGenerationSettings settings)
    {
        return (settings.HasOneWay ? 1 : 0) + (settings.HasRotate ? 1 : 0) + (settings.HasIce ? 1 : 0)
            + (settings.HasTunnel ? 1 : 0) + (settings.HasCurrent ? 1 : 0);
    }

    // A ticked feature stays visible; an unticked one only while there is room for it.
    private static bool Offer(MapAiGenerationSettings settings, bool ticked)
    {
        return ticked || Count(settings) < MAXIMUM_FEATURES;
    }

    private static void DrawOneWay(MapAiGenerationSettings settings)
    {
        if (!Offer(settings, settings.HasOneWay)) return;
        settings.HasOneWay = EditorGUILayout.ToggleLeft("Có ô một chiều", settings.HasOneWay);
        if (!settings.HasOneWay) return;
        settings.StraightOneWayRatio = RatioField("Tỷ lệ ống thẳng", settings.StraightOneWayRatio, 0.5f);
        settings.CornerOneWayRatio = RatioField("Tỷ lệ ống góc", settings.CornerOneWayRatio, 0.5f);
    }

    private static void DrawRotate(MapAiGenerationSettings settings)
    {
        if (!Offer(settings, settings.HasRotate)) return;
        settings.HasRotate = EditorGUILayout.ToggleLeft("Có ô đổi chiều", settings.HasRotate);
        if (settings.HasRotate)
            settings.RotateRatio = RatioField("Tỷ lệ ô đổi chiều", settings.RotateRatio, 0.5f);
    }

    private static void DrawTunnel(MapAiGenerationSettings settings)
    {
        if (!Offer(settings, settings.HasTunnel)) return;
        settings.HasTunnel = EditorGUILayout.ToggleLeft("Có hang đá", settings.HasTunnel);
        if (!settings.HasTunnel) return;
        EditorGUI.indentLevel++;
        settings.TunnelCount = EditorGUILayout.IntSlider(
            "Số cặp hang (tối đa 3)", settings.TunnelCount, 1, 3);
        if (settings.TunnelCount > 1)
            EditorGUILayout.HelpBox("Từ 2 cặp hang nên dùng bảng 6x7 trở lên.", MessageType.Info);
        EditorGUI.indentLevel--;
    }

    private static void DrawCurrent(MapAiGenerationSettings settings)
    {
        if (!Offer(settings, settings.HasCurrent)) return;
        settings.HasCurrent = EditorGUILayout.ToggleLeft("Có dòng chảy", settings.HasCurrent);
        if (!settings.HasCurrent) return;
        EditorGUI.indentLevel++;
        settings.CurrentCount = EditorGUILayout.IntSlider("Số ô mũi tên", settings.CurrentCount, 1, 8);
        EditorGUI.indentLevel--;
    }

    private static float RatioField(string label, float value, float maximum)
    {
        EditorGUI.indentLevel++;
        float result = EditorGUILayout.Slider(label, value, 0f, maximum);
        EditorGUI.indentLevel--;
        return result;
    }
}
