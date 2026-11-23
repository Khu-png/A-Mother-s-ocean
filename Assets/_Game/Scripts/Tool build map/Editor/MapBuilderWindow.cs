using UnityEditor;
using UnityEngine;

public class MapBuilderWindow : EditorWindow
{
    private readonly string[] brushNames =
    {
        "Empty .", "Start S", "Finish F", "Target T", "Block X", "Rotate O",
        "Straight |", "Straight -", "Corner A LD", "Corner B LU", "Corner C UR", "Corner E RD",
        "Current v down", "Current > right", "Current ^ up", "Current < left", "Ice baby 1-9",
        "Tunnel in", "Tunnel out"
    };

    private const int ICE_BRUSH = 16;
    private const int TUNNEL_ENTRANCE_BRUSH = 17;
    private const int TUNNEL_EXIT_BRUSH = 18;

    private readonly char[] brushCodes = { '.', 'S', 'F', 'T', 'X', 'O', '|', '-', 'A', 'B', 'C', 'E', 'v', '>', '^', '<' };
    private MapBuilderGridState grid = new MapBuilderGridState(6, 5);
    private LevelData levelData;
    [SerializeField] private LevelManager levelManager;
    private Vector2 scroll;
    private int selectedBrush;
    private int iceCounter = 2;
    private int tunnelPair = 1;
    private int width = 6;
    private int height = 5;
    private int timeLimitSeconds = 120;
    private bool createLevel;
    private int levelNumber = 1;
    private string saveMessage = string.Empty;

    [MenuItem("Tools/A Mother's Ocean/Map Builder")]
    public static void Open()
    {
        GetWindow<MapBuilderWindow>("Map Builder");
    }

    private void OnGUI()
    {
        DrawTarget();
        DrawSizeTools();
        DrawPalette();
        DrawGrid();
        DrawOutputTools();
    }

    private void DrawTarget()
    {
        EditorGUILayout.LabelField("Level Data", EditorStyles.boldLabel);
        levelData = (LevelData)EditorGUILayout.ObjectField("Level", levelData, typeof(LevelData), false);
        levelManager = (LevelManager)EditorGUILayout.ObjectField("Level Manager", levelManager, typeof(LevelManager), true);

        using (new EditorGUI.DisabledScope(levelData == null))
        {
            if (GUILayout.Button("Load From Level Data")) LoadFromLevelData();
        }
    }

    private void DrawSizeTools()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Size", EditorStyles.boldLabel);
        width = EditorGUILayout.IntSlider("Columns", width,
            MapBuilderLimits.MIN_SIZE, MapBuilderLimits.MAX_COLUMNS);
        height = EditorGUILayout.IntSlider("Rows", height,
            MapBuilderLimits.MIN_SIZE, MapBuilderLimits.MAX_ROWS);

        if (GUILayout.Button("Resize Grid"))
        {
            grid.Resize(width, height);
            width = grid.Width;
            height = grid.Height;
        }
    }

    private void DrawPalette()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
        selectedBrush = GUILayout.SelectionGrid(selectedBrush, brushNames, 3);
        if (selectedBrush == ICE_BRUSH)
            iceCounter = EditorGUILayout.IntSlider("Ice counter", iceCounter, 1, 9);
        if (selectedBrush == TUNNEL_ENTRANCE_BRUSH || selectedBrush == TUNNEL_EXIT_BRUSH)
            tunnelPair = EditorGUILayout.IntSlider("Tunnel pair", tunnelPair, 1, 4);
    }

    private void DrawGrid()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Grid", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);

        for (int y = 0; y < grid.Height; y++)
        {
            EditorGUILayout.BeginHorizontal();
            for (int x = 0; x < grid.Width; x++)
            {
                DrawCellButton(x, y);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawCellButton(int x, int y)
    {
        char code = grid.GetCell(x, y);
        GUI.backgroundColor = CellColor(code);
        if (GUILayout.Button(CellLabel(code), GUILayout.Width(46f), GUILayout.Height(34f)))
        {
            grid.SetCell(x, y, BrushCodeFor(selectedBrush));
        }

        GUI.backgroundColor = Color.white;
    }

    private void DrawOutputTools()
    {
        EditorGUILayout.Space(8f);

        using (new EditorGUI.DisabledScope(levelData == null))
        {
            if (GUILayout.Button("Apply To Level Data")) ApplyToLevelData();
        }

        createLevel = EditorGUILayout.Toggle("Create this as level", createLevel);
        timeLimitSeconds = Mathf.Max(1, EditorGUILayout.IntField("Time (seconds)", timeLimitSeconds));
        using (new EditorGUI.DisabledScope(!createLevel)) levelNumber = EditorGUILayout.IntField("Which Level", levelNumber);
        using (new EditorGUI.DisabledScope(!createLevel || EditorApplication.isPlaying))
        {
            if (GUILayout.Button("Create Level Data")) SaveLevelData();
        }

        if (saveMessage != string.Empty)
        {
            GUIStyle saveStyle = new GUIStyle(EditorStyles.label);
            saveStyle.normal.textColor = new Color(0.2f, 0.8f, 0.3f);
            EditorGUILayout.LabelField(saveMessage, saveStyle);
        }

        if (GUILayout.Button("Copy mapRows")) EditorGUIUtility.systemCopyBuffer = grid.ToCSharpRows();
        EditorGUILayout.HelpBox("A=left+down, B=left+up, C=up+right, E=right+down. Digit 1-9 = baby frozen until that many other babies are rescued.", MessageType.Info);
        EditorGUILayout.TextArea(grid.ToCSharpRows(), GUILayout.MinHeight(90f));
    }

    private void LoadFromLevelData()
    {
        grid.LoadRows(levelData.MapRows);
        timeLimitSeconds = levelData.TimeLimitSeconds;
        width = grid.Width;
        height = grid.Height;
    }

    private void ApplyToLevelData()
    {
        Undo.RecordObject(levelData, "Apply Map Layout");
        levelData.SetMapRows(grid.ToRows());
        levelData.SetTimeLimit(timeLimitSeconds);
        EditorUtility.SetDirty(levelData);
        AssetDatabase.SaveAssets();
        saveMessage = $"Save thành công vào level data: {AssetDatabase.GetAssetPath(levelData)}";
    }

    private void SaveLevelData()
    {
        saveMessage = string.Empty;
        saveMessage = MapLevelRegistration.Create(levelManager, levelNumber,
            grid.ToRows(), timeLimitSeconds, out levelData);
    }

    private char BrushCodeFor(int brush)
    {
        if (brush == ICE_BRUSH) return (char)('0' + iceCounter);
        if (brush == TUNNEL_ENTRANCE_BRUSH) return (char)('a' + tunnelPair - 1);
        if (brush == TUNNEL_EXIT_BRUSH) return MapCode.TunnelExitCode(tunnelPair - 1);
        return brushCodes[brush];
    }

    private string CellLabel(char code)
    {
        if (code == '.') return ".";
        if (code == '|') return "|";
        if (code == '-') return "-";
        return code.ToString();
    }

    private Color CellColor(char code)
    {
        if (code == 'S') return new Color(0.35f, 1f, 0.65f);
        if (code == 'F') return new Color(0.45f, 0.65f, 1f);
        if (code == 'T') return new Color(1f, 0.72f, 0.15f);
        if (MapCode.IsIce(code)) return new Color(0.45f, 0.85f, 1f);
        if (MapCode.IsConveyor(code)) return new Color(0.2f, 0.78f, 0.55f);
        if (MapCode.IsTunnel(code)) return MapTunnelColors.For(code);
        if (code == 'X') return new Color(0.12f, 0.12f, 0.12f);
        if (code == 'O') return new Color(1f, 0.48f, 0.12f);
        if (MapCode.IsOneWay(code)) return new Color(0.1f, 0.55f, 0.75f);
        return new Color(0.25f, 0.32f, 0.35f);
    }
}
