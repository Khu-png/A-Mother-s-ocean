using System;
using UnityEditor;
using UnityEngine;

public sealed class MapAiEditorWindow : EditorWindow
{
    private const float LEFT_WIDTH = 320f;
    private const float RIGHT_WIDTH = 310f;
    private const float GAP = 4f;
    private const string TILE_ART_PATH = "Assets/_Game/Scripts/MapAI/Editor/MapAiTileArt.asset";
    // The grid pictures, loaded on every enable so a window restored by Unity gets them too.
    [NonSerialized] private MapAiTileArt tileArt;
    [SerializeField] private LevelData levelData;
    [SerializeField] private MapAiGridDocument document = new MapAiGridDocument();
    [SerializeField] private MapAiGenerationSettings generation = new MapAiGenerationSettings();
    [SerializeField] private MapAiControlPanel controls = new MapAiControlPanel();
    [SerializeField] private MapAiAnalysisPanel analysisPanel = new MapAiAnalysisPanel();
    [SerializeField] private MapAiGridViewport viewport = new MapAiGridViewport();
    [SerializeField] private MapAiPreviewCollection previewCollection = new MapAiPreviewCollection();
    [SerializeField] private string[] previewRows = Array.Empty<string>();
    [SerializeField] private bool hasPreview;
    [SerializeField] private bool previewCanApply;
    [SerializeField] private string status = string.Empty;
    private MapAiAnalysisResult analysis = new MapAiAnalysisResult();
    private MapAiAnalysisResult previewAnalysis = new MapAiAnalysisResult();
    [MenuItem("Tools/A Mother's Ocean/AI Map Designer")]
    public static void Open()
    {
        GetWindow<MapAiEditorWindow>("AI Map Designer");
    }
    void OnEnable()
    {
        tileArt = AssetDatabase.LoadAssetAtPath<MapAiTileArt>(TILE_ART_PATH);
        document.Initialize();
        generation.Columns = document.Width;
        generation.Rows = document.Height;
        Undo.undoRedoPerformed += HandleUndoRedo;
        AnalyzeCurrent();
        if (hasPreview && previewCollection.Count > 0) SelectPreview();
        else hasPreview = false;
    }
    void OnDisable()
    {
        Undo.undoRedoPerformed -= HandleUndoRedo;
    }
    void OnGUI()
    {
        DrawToolbar();
        Rect content = new Rect(0f, EditorGUIUtility.singleLineHeight + 7f,
            position.width, position.height - EditorGUIUtility.singleLineHeight - 7f);
        Rect left = new Rect(content.x, content.y, LEFT_WIDTH, content.height);
        Rect right = new Rect(content.xMax - RIGHT_WIDTH, content.y, RIGHT_WIDTH, content.height);
        Rect center = new Rect(left.xMax + GAP, content.y,
            Mathf.Max(40f, right.xMin - left.xMax - GAP * 2f), content.height);

        MapAiEditorCommand command = controls.Draw(left, generation,
            hasPreview, previewCanApply, previewCollection.SelectedIndex,
            previewCollection.Count, status, analysisPanel.Assistant.Ready);
        Execute(command);
        MapAiAnalysisResult displayedAnalysis = hasPreview ? previewAnalysis : analysis;
        MapAiGridOverlay overlay = MapAiGridOverlay.Build(displayedAnalysis, analysisPanel);
        string[] displayedRows = hasPreview ? previewRows : document.ToRows();
        if (viewport.Draw(center, document, displayedRows, hasPreview,
            controls.BrushCode, controls.LockMode, overlay, tileArt, this))
        {
            controls.AfterPaint();
            AnalyzeCurrent();
        }
        AskGemini(analysisPanel.Draw(right, displayedAnalysis, displayedRows, generation),
            displayedRows, displayedAnalysis);
    }

    private void AskGemini(MapAiAssistantAction action, string[] rows, MapAiAnalysisResult shown)
    {
        if (action == MapAiAssistantAction.Explain)
            analysisPanel.Assistant.Explain(rows, shown, generation, Repaint);
        else if (action == MapAiAssistantAction.Revise)
            analysisPanel.Assistant.Revise(rows, shown, generation, GenerateFromLayout, Repaint);
    }
    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        levelData = (LevelData)EditorGUILayout.ObjectField(levelData,
            typeof(LevelData), false, GUILayout.Width(180f));
        using (new EditorGUI.DisabledScope(levelData == null))
        {
            if (GUILayout.Button("Mở", EditorStyles.toolbarButton)) LoadLevel();
            if (GUILayout.Button("Lưu", EditorStyles.toolbarButton)) SaveLevel();
        }
        if (GUILayout.Button("Lưu thành", EditorStyles.toolbarButton)) SaveAsLevel();
        if (GUILayout.Button("Hoàn tác", EditorStyles.toolbarButton)) Undo.PerformUndo();
        if (GUILayout.Button("Làm lại", EditorStyles.toolbarButton)) Undo.PerformRedo();
        if (GUILayout.Button("Phân tích", EditorStyles.toolbarButton)) AnalyzeCurrent();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Chạy cảnh", EditorStyles.toolbarButton)) EditorApplication.isPlaying = true;
        EditorGUILayout.EndHorizontal();
    }
    private void Execute(MapAiEditorCommand command)
    {
        if (command == MapAiEditorCommand.Resize) Resize();
        else if (command == MapAiEditorCommand.Generate) GeneratePreview();
        else if (command == MapAiEditorCommand.ApplyPreview) ApplyPreview();
        else if (command == MapAiEditorCommand.DiscardPreview) DiscardPreview();
        else if (command == MapAiEditorCommand.CreateLevel) status = MapLevelRegistration.Create(
            controls.LevelManager, controls.LevelNumber, document.ToRows(),
            controls.TimeLimitSeconds, out levelData);
        else if (command == MapAiEditorCommand.PreviousPreview) SelectAdjacentPreview(-1);
        else if (command == MapAiEditorCommand.NextPreview) SelectAdjacentPreview(1);
        else if (command == MapAiEditorCommand.GeminiGenerate)
            analysisPanel.Assistant.Layout(generation, GenerateFromLayout, Repaint);
    }

    private void Resize()
    {
        Undo.RecordObject(this, "Đổi kích thước lưới bản đồ");
        document.Resize(generation.Columns, generation.Rows);
        DiscardPreview();
        AnalyzeCurrent();
    }

    private void GeneratePreview()
    {
        if (generation.Columns != document.Width || generation.Rows != document.Height)
        {
            Undo.RecordObject(this, "Đổi kích thước lưới để tạo bản đồ");
            document.Resize(generation.Columns, generation.Rows);
        }
        status = previewCollection.Generate(document.Snapshot(),
            document.ToLocks(), generation, controls.SampleCount);
        hasPreview = previewCollection.Count > 0;
        if (hasPreview) SelectPreview();
        else DiscardPreview();
        Repaint();
    }

    private void SelectAdjacentPreview(int direction)
    {
        if (!previewCollection.Move(direction)) return;
        SelectPreview();
        status = $"Bản {previewCollection.SelectedIndex + 1}/{previewCollection.Count}. {previewCollection.Current.Message}";
    }

    private void SelectPreview()
    {
        previewRows = previewCollection.Current.Rows;
        previewAnalysis = MapAiAnalyzer.Analyze(new MapAiMapData(previewRows),
            generation.SearchBudget, generation.Difficulty);
        hasPreview = true;
        previewCanApply = previewAnalysis.IsValid && previewAnalysis.CanComplete;
    }

    private void ApplyPreview()
    {
        Undo.RecordObject(this, "Áp dụng bản đồ đã tạo");
        document.ApplyPreview(previewRows);
        DiscardPreview();
        AnalyzeCurrent();
    }

    private void DiscardPreview()
    {
        previewCollection.Clear();
        previewRows = Array.Empty<string>();
        previewAnalysis = new MapAiAnalysisResult();
        hasPreview = false;
        previewCanApply = false;
    }

    private void AnalyzeCurrent()
    {
        analysis = MapAiAnalyzer.Analyze(document.Snapshot(),
            generation.SearchBudget, generation.Difficulty);
        status = analysis.IsValid && analysis.CanComplete
            ? "Bản đồ có thể chơi được." : "Bản đồ cần được kiểm tra trước khi lưu.";
        Repaint();
    }

    private void LoadLevel()
    {
        if (!FitsSupportedSize(levelData.MapRows))
        {
            status = $"Màn chơi vượt quá giới hạn kích thước {MapBuilderLimits.MAX_COLUMNS}x{MapBuilderLimits.MAX_ROWS}.";
            return;
        }
        Undo.RecordObject(this, "Mở dữ liệu màn chơi");
        document.Replace(levelData.MapRows);
        controls.TimeLimitSeconds = levelData.TimeLimitSeconds;
        generation.Columns = document.Width;
        generation.Rows = document.Height;
        DiscardPreview();
        AnalyzeCurrent();
    }

    private void SaveLevel()
    {
        Undo.RecordObject(levelData, "Lưu bố cục bản đồ");
        levelData.SetMapRows(document.ToRows());
        levelData.SetTimeLimit(controls.TimeLimitSeconds);
        EditorUtility.SetDirty(levelData);
        AssetDatabase.SaveAssets();
        status = $"Đã lưu {AssetDatabase.GetAssetPath(levelData)}";
    }

    private void SaveAsLevel()
    {
        string path = EditorUtility.SaveFilePanelInProject("Lưu dữ liệu màn chơi",
            "Level_AI", "asset", "Chọn vị trí lưu dữ liệu màn chơi trong dự án.");
        if (path == string.Empty) return;
        MapLevelRegistration.ValidateSlot(controls.LevelManager, controls.LevelNumber);
        LevelData asset = CreateInstance<LevelData>();
        asset.SetMapRows(document.ToRows());
        asset.SetTimeLimit(controls.TimeLimitSeconds);
        AssetDatabase.CreateAsset(asset, path);
        levelData = asset;
        status = MapLevelRegistration.Register(controls.LevelManager, controls.LevelNumber, asset);
    }

    // Gemini's key cells go on an empty grid locked, so the puzzle generator fills the rest
    // around them. They stay locked afterwards: "Tạo bản đồ mẫu" then gives more maps on them.
    private void GenerateFromLayout(MapAiAssistantLayout layout)
    {
        Undo.RecordObject(this, "Đặt bố cục Gemini");
        document.Resize(generation.Columns, generation.Rows);
        document.LoadLocked(layout.ToRows(generation.Columns, generation.Rows),
            layout.ToLocks(generation.Columns, generation.Rows));
        controls.TimeLimitSeconds = layout.Seconds;
        generation.Seed = Environment.TickCount;
        GeneratePreview();
    }

    private static bool FitsSupportedSize(string[] rows)
    {
        if (rows.Length < MapBuilderLimits.MIN_SIZE
            || rows.Length > MapBuilderLimits.MAX_ROWS) return false;
        int width = 0;
        for (int y = 0; y < rows.Length; y++) width = Mathf.Max(width, rows[y].Length);
        return width >= MapBuilderLimits.MIN_SIZE && width <= MapBuilderLimits.MAX_COLUMNS;
    }

    private void HandleUndoRedo()
    {
        DiscardPreview();
        AnalyzeCurrent();
    }
}
