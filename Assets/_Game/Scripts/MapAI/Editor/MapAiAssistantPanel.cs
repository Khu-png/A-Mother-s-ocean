using System;
using UnityEditor;
using UnityEngine;

// The Gemini section of the AI Map Designer: the key, the request built from the ticked
// settings with an optional note, and Gemini's answer. "Gemini tạo map" in the left panel
// asks for a layout; "AI giải thích map" here asks Gemini to describe the shown map.
[Serializable]
public sealed class MapAiAssistantPanel
{
    [SerializeField] private string note = string.Empty;
    [SerializeField] private string answer = string.Empty;
    // A request in flight does not survive a script reload, so this is not serialized.
    [NonSerialized] private bool waiting;

    public bool Ready => MapAiGeminiClient.HasKey && !waiting;

    // Returns true when "AI giải thích map" was pressed.
    public bool Draw(MapAiGenerationSettings settings)
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Trợ lý AI (Gemini)", EditorStyles.boldLabel);
        DrawKey();
        EditorGUILayout.LabelField("Yêu cầu gửi Gemini (từ các ô bên trái)", EditorStyles.miniBoldLabel);
        EditorGUILayout.HelpBox(MapAiAssistantPrompts.Request(settings), MessageType.None);
        EditorGUILayout.LabelField("Ghi chú thêm (không bắt buộc)");
        note = EditorGUILayout.TextArea(note, GUILayout.MinHeight(36f));
        bool explain;
        using (new EditorGUI.DisabledScope(!Ready))
        {
            explain = GUILayout.Button("AI giải thích map");
        }
        if (waiting) EditorGUILayout.HelpBox("Đang hỏi Gemini...", MessageType.Info);
        if (answer != string.Empty) EditorGUILayout.HelpBox(answer, MessageType.None);
        return explain;
    }

    private static void DrawKey()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string key = EditorGUILayout.PasswordField("Khoá API", MapAiGeminiClient.ApiKey);
        if (EditorGUI.EndChangeCheck()) MapAiGeminiClient.ApiKey = key;
        if (GUILayout.Button("Lấy khoá", GUILayout.Width(70f))) Application.OpenURL(MapAiGeminiClient.KEY_PAGE);
        EditorGUILayout.EndHorizontal();
        EditorGUI.BeginChangeCheck();
        string model = EditorGUILayout.DelayedTextField("Model", MapAiGeminiClient.Model);
        if (EditorGUI.EndChangeCheck()) MapAiGeminiClient.Model = model;
        if (!MapAiGeminiClient.HasKey) EditorGUILayout.HelpBox(MapAiGeminiClient.MissingKeyMessage, MessageType.Warning);
    }

    // Asks Gemini where the key cells of a map with these settings go; onLayout places them.
    public void Layout(MapAiGenerationSettings settings, Action<MapAiAssistantLayout> onLayout, Action repaint)
    {
        Ask(MapAiAssistantPrompts.Layout(settings, note.Trim()), true, reply =>
        {
            bool usable = MapAiAssistantPrompts.TryReadLayout(reply, settings,
                out MapAiAssistantLayout layout, out string message);
            answer = message;
            if (usable) onLayout(layout);
        }, repaint);
    }

    public void Explain(string[] rows, MapAiAnalysisResult analysis,
        MapAiGenerationSettings settings, Action repaint)
    {
        Ask(MapAiAssistantPrompts.Explain(rows, analysis, settings), false, reply => answer = reply, repaint);
    }

    private void Ask(string prompt, bool json, Action<string> onReply, Action repaint)
    {
        waiting = true;
        answer = string.Empty;
        MapAiGeminiClient.Send(MapAiAssistantPrompts.System(), prompt, json, reply =>
        {
            waiting = false;
            onReply(reply);
            repaint();
        }, error =>
        {
            waiting = false;
            answer = error;
            repaint();
        });
    }
}
