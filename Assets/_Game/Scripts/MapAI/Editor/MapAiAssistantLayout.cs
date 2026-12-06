using System;
using System.Collections.Generic;
using UnityEngine;

public enum MapAiAssistantAction
{
    None,
    Explain,
    Revise
}

// The key cells Gemini places for a map: start, gate, babies and whirlpools, plus a play time.
// They go on the grid locked, and the generator fills every other cell around them. The maze
// builder (ice, caves, currents, or no whirlpools) puts babies on its own route, so for those
// maps Gemini places only the start and the gate.
// Field names must match the JSON asked for in MapAiAssistantPrompts.Layout.
[Serializable]
public sealed class MapAiAssistantLayout
{
    // Level times are whole or half minutes, as in the hand-made levels.
    private const int TIME_STEP = 30;
    private const int LONGEST_TIME = 600;

    public MapAiLayoutCell start = new MapAiLayoutCell();
    public MapAiLayoutCell finish = new MapAiLayoutCell();
    public MapAiLayoutCell[] babies = new MapAiLayoutCell[0];
    public MapAiLayoutCell[] whirlpools = new MapAiLayoutCell[0];
    public int seconds;
    public string note = string.Empty;

    public int Seconds => Mathf.Clamp(Mathf.RoundToInt(seconds / (float)TIME_STEP) * TIME_STEP,
        TIME_STEP, LONGEST_TIME);

    // Empty when the layout fits the ticked settings, otherwise what is wrong with it.
    public string Problem(MapAiGenerationSettings settings, int mostBabies, int mostWhirlpools)
    {
        if (babies.Length > mostBabies)
            return $"Gemini đặt {babies.Length} cá con, nhiều hơn {mostBabies} được phép.";
        if (whirlpools.Length > mostWhirlpools)
            return "Gemini đặt quá nhiều xoáy nước.";
        HashSet<Vector2Int> used = new HashSet<Vector2Int>();
        foreach (KeyValuePair<MapAiLayoutCell, char> placed in Placements())
        {
            Vector2Int cell = placed.Key.Cell;
            if (cell.x < 0 || cell.y < 0 || cell.x >= settings.Columns || cell.y >= settings.Rows)
                return $"Gemini đặt ô ({cell.x},{cell.y}) nằm ngoài bảng.";
            if (!used.Add(cell)) return $"Gemini đặt hai thứ vào cùng ô ({cell.x},{cell.y}).";
        }
        return string.Empty;
    }

    public string[] ToRows(int columns, int rowCount)
    {
        char[][] grid = new char[rowCount][];
        for (int y = 0; y < rowCount; y++) grid[y] = new string('.', columns).ToCharArray();
        foreach (KeyValuePair<MapAiLayoutCell, char> placed in Placements())
            grid[placed.Key.y][placed.Key.x] = placed.Value;
        string[] rows = new string[rowCount];
        for (int y = 0; y < rowCount; y++) rows[y] = new string(grid[y]);
        return rows;
    }

    public bool[] ToLocks(int columns, int rowCount)
    {
        bool[] locks = new bool[columns * rowCount];
        foreach (KeyValuePair<MapAiLayoutCell, char> placed in Placements())
            locks[placed.Key.y * columns + placed.Key.x] = true;
        return locks;
    }

    private IEnumerable<KeyValuePair<MapAiLayoutCell, char>> Placements()
    {
        yield return new KeyValuePair<MapAiLayoutCell, char>(start, 'S');
        yield return new KeyValuePair<MapAiLayoutCell, char>(finish, 'F');
        foreach (MapAiLayoutCell baby in babies) yield return new KeyValuePair<MapAiLayoutCell, char>(baby, 'T');
        foreach (MapAiLayoutCell pool in whirlpools) yield return new KeyValuePair<MapAiLayoutCell, char>(pool, 'O');
    }
}

// A cell as Gemini writes it: x is the column from the left, y the row from the top, both from 0.
// Missing coordinates read as -1 so a forgotten cell is caught as off the board.
[Serializable]
public sealed class MapAiLayoutCell
{
    public int x = -1;
    public int y = -1;

    public Vector2Int Cell => new Vector2Int(x, y);
}
