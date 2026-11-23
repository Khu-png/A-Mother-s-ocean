using UnityEngine;

public static class MapCode
{
    public static bool IsStart(char code)
    {
        return code == 'S';
    }

    public static bool IsFinish(char code)
    {
        return code == 'F';
    }

    public static bool IsTarget(char code)
    {
        return code == 'T' || IsIce(code);
    }

    // A digit is a baby shark frozen until that many other babies have been rescued.
    public static bool IsIce(char code)
    {
        return code >= '1' && code <= '9';
    }

    public static int IceThreshold(char code)
    {
        return code - '0';
    }

    public static bool IsBlock(char code)
    {
        return code == 'X';
    }

    public static bool IsOneWay(char code)
    {
        return code == 'U' || code == 'R' || code == 'D' || code == 'L'
            || code == '|' || code == '-' || code == 'A' || code == 'B'
            || code == 'C' || code == 'E';
    }

    public static bool IsRotator(char code)
    {
        return code == 'O';
    }

    // Current tiles: 'v' > '^' '<' carry the shark down, right, up and left. The art points
    // down at 0 degrees and the tile turns counterclockwise, so the quarter turns are 0..3.
    public static bool IsConveyor(char code)
    {
        return code == 'v' || code == '>' || code == '^' || code == '<';
    }

    public static int ConveyorQuarterTurns(char code)
    {
        if (code == '>') return 1;
        if (code == '^') return 2;
        if (code == '<') return 3;
        return 0;
    }

    public static Vector2Int ConveyorDirection(char code)
    {
        int turns = ConveyorQuarterTurns(code);
        if (turns == 1) return Vector2Int.right;
        if (turns == 2) return Vector2Int.up;
        if (turns == 3) return Vector2Int.left;
        return Vector2Int.down;
    }

    // Tunnels come in pairs: entrances 'a'..'d' lead to the exit 'w'..'z' of the same number.
    public static bool IsTunnelEntrance(char code)
    {
        return code >= 'a' && code <= 'd';
    }

    public static bool IsTunnelExit(char code)
    {
        return code >= 'w' && code <= 'z';
    }

    public static bool IsTunnel(char code)
    {
        return IsTunnelEntrance(code) || IsTunnelExit(code);
    }

    public static int TunnelPair(char code)
    {
        return IsTunnelEntrance(code) ? code - 'a' : code - 'w';
    }

    public static char TunnelExitCode(int pair)
    {
        return (char)('w' + pair);
    }

    public static OneWayPathKind PathKind(char code)
    {
        if (code == 'A' || code == 'B' || code == 'C' || code == 'E') return OneWayPathKind.Corner;
        return OneWayPathKind.Straight;
    }

    public static OneWayPathState PathState(char code)
    {
        if (code == 'R' || code == 'L' || code == '-') return OneWayPathState.Horizontal;
        if (code == 'A') return OneWayPathState.LeftDown;
        if (code == 'B') return OneWayPathState.LeftUp;
        if (code == 'C') return OneWayPathState.UpRight;
        if (code == 'E') return OneWayPathState.RightDown;
        return OneWayPathState.Vertical;
    }
}
