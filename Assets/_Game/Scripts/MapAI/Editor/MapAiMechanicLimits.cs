using System.Collections.Generic;
using UnityEngine;

// What an ice, cave or current map is made of: the items it must have exactly, and how many
// pipes, whirlpools and rocks the search may use around them.
public sealed class MapAiMechanicLimits
{
    private const float PIPE_SHARE = 0.12f;
    private const float MOST_ROCKS = 0.25f;
    private const string PIPES = "|-ABCE";

    public int FewestPipes { get; }
    public int FewestPools { get; }
    public int FewestRocks { get; }

    private readonly MapAiGenerationSettings settings;
    private readonly int mostPipes;
    private readonly int mostPools;
    private readonly int mostRocks;

    public MapAiMechanicLimits(MapAiGenerationSettings settings)
    {
        this.settings = settings;
        int area = settings.Columns * settings.Rows;
        // Whirlpools need pipes to turn, even when one-way tiles are not ticked.
        bool pipes = settings.HasOneWay || settings.HasRotate;
        FewestPipes = pipes ? Mathf.Max(3, Mathf.RoundToInt(area * PIPE_SHARE)) : 0;
        mostPipes = pipes ? FewestPipes + 3 : 0;
        FewestPools = !settings.HasRotate ? 0 : settings.Difficulty == MapAiDifficulty.Easy ? 1 : 2;
        mostPools = settings.HasRotate ? FewestPools + 2 : 0;
        int rocks = Mathf.RoundToInt(area * Mathf.Min(settings.RockRatio, MOST_ROCKS));
        FewestRocks = settings.HasRocks ? Mathf.Max(0, rocks - 2) : 0;
        mostRocks = settings.HasRocks ? rocks + 1 : 0;
    }

    // Start, gate, babies and caves not already on a locked cell. With ice, every baby but one
    // is frozen with a different number, so they can only be rescued in one order.
    public List<char> FixedItems(char[,] cells)
    {
        List<char> items = new List<char> { 'S', 'F' };
        int frozen = settings.HasIce ? Mathf.Clamp(settings.TargetCount - 1, 0, 9) : 0;
        for (int i = 0; i < settings.TargetCount; i++)
            items.Add(i < frozen ? (char)('1' + i) : 'T');
        for (int pair = 0; pair < settings.TunnelCount; pair++)
        {
            items.Add((char)('a' + pair));
            items.Add(MapCode.TunnelExitCode(pair));
        }
        foreach (char locked in cells) items.Remove(locked);
        return items;
    }

    // Whether turning one floor, rock, pipe or whirlpool cell into another keeps the counts.
    public bool Allows(char[,] cells, char from, char to)
    {
        if (Kind(from) == Kind(to)) return true;
        return Count(cells, Kind(from)) > Fewest(Kind(from)) && Count(cells, Kind(to)) < Most(Kind(to));
    }

    private static char Kind(char code)
    {
        return PIPES.IndexOf(code) >= 0 ? '|' : code;
    }

    private static int Count(char[,] cells, char kind)
    {
        int count = 0;
        foreach (char cell in cells)
            if (Kind(cell) == kind) count++;
        return count;
    }

    private int Fewest(char kind)
    {
        return kind == '|' ? FewestPipes : kind == 'O' ? FewestPools : kind == 'X' ? FewestRocks : 0;
    }

    private int Most(char kind)
    {
        return kind == '|' ? mostPipes : kind == 'O' ? mostPools : kind == 'X' ? mostRocks : int.MaxValue;
    }
}
