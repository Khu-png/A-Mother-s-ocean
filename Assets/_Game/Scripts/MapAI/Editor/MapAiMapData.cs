using System.Collections.Generic;
using UnityEngine;

public sealed class MapAiMapData
{
    private const int TUNNEL_PAIRS = 4;
    private readonly string[] rows;
    private readonly Vector2Int[] tunnelEntrances = new Vector2Int[TUNNEL_PAIRS];
    private readonly Vector2Int[] tunnelExits = new Vector2Int[TUNNEL_PAIRS];
    private readonly bool[] hasEntrance = new bool[TUNNEL_PAIRS];
    private readonly bool[] hasExit = new bool[TUNNEL_PAIRS];

    public int Width { get; }
    public int Height => rows.Length;
    public int Version { get; }

    public MapAiMapData(string[] sourceRows, int version = 0)
    {
        Width = 0;
        for (int y = 0; y < sourceRows.Length; y++) Width = Mathf.Max(Width, sourceRows[y].Length);
        rows = new string[sourceRows.Length];
        for (int y = 0; y < sourceRows.Length; y++) rows[y] = sourceRows[y].PadRight(Width, '.');
        Version = version;
        FindTunnels();
    }

    public char GetCell(Vector2Int cell) { return rows[cell.y][cell.x]; }

    public bool Contains(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < Width && cell.y < Height;
    }

    public List<Vector2Int> Find(char code)
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (rows[y][x] == code) cells.Add(new Vector2Int(x, y));
            }
        }
        return cells;
    }

    public bool TryGetTunnelExit(Vector2Int entrance, out Vector2Int exit)
    {
        exit = default;
        char code = rows[entrance.y][entrance.x];
        if (!MapCode.IsTunnelEntrance(code) || !hasExit[MapCode.TunnelPair(code)]) return false;
        exit = tunnelExits[MapCode.TunnelPair(code)];
        return true;
    }

    public bool TryGetTunnelEntrance(Vector2Int exit, out Vector2Int entrance)
    {
        entrance = default;
        char code = rows[exit.y][exit.x];
        if (!MapCode.IsTunnelExit(code) || !hasEntrance[MapCode.TunnelPair(code)]) return false;
        entrance = tunnelEntrances[MapCode.TunnelPair(code)];
        return true;
    }

    // An entrance cannot be used when its exit is missing or was already swum through.
    public bool IsTunnelBlocked(Vector2Int cell, bool[,] visited)
    {
        if (!MapCode.IsTunnelEntrance(rows[cell.y][cell.x])) return false;
        return !TryGetTunnelExit(cell, out Vector2Int exit) || visited[exit.x, exit.y];
    }

    // Pairs that lack one end, for the analyzer to report.
    public string TunnelIssue()
    {
        for (int pair = 0; pair < TUNNEL_PAIRS; pair++)
        {
            if (hasEntrance[pair] && !hasExit[pair]) return $"Đường hầm {pair + 1} có ô vào nhưng thiếu ô ra.";
            if (hasExit[pair] && !hasEntrance[pair]) return $"Đường hầm {pair + 1} có ô ra nhưng thiếu ô vào.";
        }
        return string.Empty;
    }

    public List<Vector2Int> FindTargets()
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (MapCode.IsTarget(rows[y][x])) cells.Add(new Vector2Int(x, y));
            }
        }
        return cells;
    }

    // A baby sealed in ice can only be entered once enough other babies are rescued.
    public bool IsFrozenAt(Vector2Int cell, int rescuedOthers)
    {
        char code = rows[cell.y][cell.x];
        return MapCode.IsIce(code) && rescuedOthers < MapCode.IceThreshold(code);
    }

    private void FindTunnels()
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                char code = rows[y][x];
                if (!MapCode.IsTunnel(code)) continue;
                int pair = MapCode.TunnelPair(code);
                if (MapCode.IsTunnelEntrance(code))
                {
                    tunnelEntrances[pair] = new Vector2Int(x, y);
                    hasEntrance[pair] = true;
                }
                else
                {
                    tunnelExits[pair] = new Vector2Int(x, y);
                    hasExit[pair] = true;
                }
            }
        }
    }

    public string[] ToRows() { return (string[])rows.Clone(); }
}
