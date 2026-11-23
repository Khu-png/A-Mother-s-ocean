using UnityEngine;

// Editor-side tile colours for tunnel pairs, matching the pair colours in the game.
public static class MapTunnelColors
{
    private static readonly Color[] PAIR_COLORS =
    {
        new Color(0.55f, 0.35f, 0.9f),
        new Color(0.88f, 0.3f, 0.6f),
        new Color(0.2f, 0.7f, 0.4f),
        new Color(0.85f, 0.65f, 0.15f)
    };

    public static Color For(char code)
    {
        return PAIR_COLORS[MapCode.TunnelPair(code)];
    }
}
