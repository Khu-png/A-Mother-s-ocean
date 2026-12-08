using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Tunnels: stepping onto an entrance puts the shark out of the exit of the same pair. The
// shark shrinks and fades into the cave, and swells and fades back in at the other end.
// Backing up onto an exit carries on through the entrance and one tile further, in one go.
public partial class GridMap
{
    [Header("Tunnel")]
    [SerializeField, Min(0.05f)] private float tunnelSuckDuration = 0.6f;
    [SerializeField, Min(0.05f)] private float tunnelPopDuration = 0.5f;
    private const float TUNNEL_MIN_SCALE = 0.04f;
    private const float BACK_OVERSHOOT = 1.70158f;
    private readonly Dictionary<Vector2Int, TunnelTile> tunnels = new Dictionary<Vector2Int, TunnelTile>();
    private readonly Dictionary<int, Vector2Int> tunnelEntrances = new Dictionary<int, Vector2Int>();
    private readonly Dictionary<int, Vector2Int> tunnelExits = new Dictionary<int, Vector2Int>();
    private Coroutine tunnelRoutine;

    // An entrance cannot be used while its exit was already swum through.
    private bool IsTunnelBlocked(Vector2Int cell)
    {
        return tunnels.TryGetValue(cell, out TunnelTile tunnel) && tunnel.IsEntrance
            && pathTrail.HasMark(tunnelExits[tunnel.Pair]);
    }

    private void RegisterTunnel(Vector2Int cell, TunnelTile tunnel)
    {
        tunnels.Add(cell, tunnel);
        if (tunnel.IsEntrance) tunnelEntrances.Add(tunnel.Pair, cell);
        else tunnelExits.Add(tunnel.Pair, cell);
    }

    private void EnterTile()
    {
        if (IsOnTunnelEntrance()) EnterTunnel();
        else EnterConveyor();
    }

    // The shark has just stepped onto an entrance: it comes out of the exit.
    private void EnterTunnel()
    {
        Vector2Int entrance = playerCell;
        playerCell = tunnelExits[tunnels[entrance].Pair];
        currentRoute.Add(playerCell);
        pathTrail.Mark(playerCell, CellToLocalPosition(playerCell));
        tunnelRoutine = StartCoroutine(RunTeleport(entrance, playerCell));
    }

    private IEnumerator RunTeleport(Vector2Int origin, Vector2Int destination)
    {
        yield return TeleportPlayer(origin, destination);
        tunnelRoutine = null;
    }

    private IEnumerator TeleportPlayer(Vector2Int origin, Vector2Int destination)
    {
        while (player.IsMoving) yield return null;
        yield return SuckIntoCave(origin);
        player.SetCell(destination, CellToLocalPosition(destination), cellSize);
        yield return PopOutOfCave(destination);
    }

    // Shrinks and fades away, slowly at first and then fast, as the cave swallows it.
    private IEnumerator SuckIntoCave(Vector2Int cell)
    {
        TunnelTile tunnel = tunnels[cell];
        tunnel.PlayGulp();
        bubbles.PlaySwirl(CellToLocalPosition(cell), 8, 0.5f, feedback.SwirlTurnsPerSecond * 1.6f,
            feedback.BubbleSize * 0.8f, tunnel.PairColor);
        for (float elapsed = 0f; elapsed < tunnelSuckDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / tunnelSuckDuration;
            player.SetRootScale(Mathf.Lerp(1f, TUNNEL_MIN_SCALE, Mathf.SmoothStep(0f, 1f, progress)));
            player.ApplyWinFade(progress);
            yield return null;
        }
        player.SetRootScale(TUNNEL_MIN_SCALE);
        player.ApplyWinFade(1f);
    }

    // Swells out of the cave with a little overshoot, fading in to full opacity.
    private IEnumerator PopOutOfCave(Vector2Int cell)
    {
        player.SetRootScale(TUNNEL_MIN_SCALE);
        player.ApplyWinFade(1f);
        PlayCaveBurst(cell);
        for (float elapsed = 0f; elapsed < tunnelPopDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / tunnelPopDuration;
            player.SetRootScale(Mathf.LerpUnclamped(TUNNEL_MIN_SCALE, 1f, EaseOutBack(progress)));
            player.ApplyWinFade(1f - progress);
            yield return null;
        }
        player.SetRootScale(1f);
        player.ApplyWinFade(0f);
    }

    private void PlayCaveBurst(Vector2Int cell)
    {
        Vector3 position = CellToLocalPosition(cell);
        Color tint = tunnels[cell].PairColor;
        tunnels[cell].PlayBurst();
        bubbles.PlayRing(position, 1.5f, tint);
        bubbles.Play(position, feedback.RescueBubbleCount, feedback.RescueBubbleSpread, feedback.BubbleSize, tint);
        bubbles.PlaySparkles(position, 6, feedback.RescueBubbleSpread * 0.9f, 0.26f);
    }

    private static float EaseOutBack(float progress)
    {
        float shifted = progress - 1f;
        return 1f + (BACK_OVERSHOOT + 1f) * shifted * shifted * shifted + BACK_OVERSHOOT * shifted * shifted;
    }

    // Now and then the caves breathe: bubbles are drawn into a mouth, or drift out of an exit.
    private void PlayTunnelAmbience()
    {
        Vector2Int cell = RandomCell(tunnels.Keys);
        TunnelTile tunnel = tunnels[cell];
        Vector3 position = CellToLocalPosition(cell);
        if (tunnel.IsEntrance)
            bubbles.PlaySwirl(position, 4, 0.45f, feedback.SwirlTurnsPerSecond, feedback.BubbleSize * 0.6f, tunnel.PairColor);
        else
            bubbles.Play(position, 3, feedback.RescueBubbleSpread * 0.4f, feedback.BubbleSize * 0.7f, tunnel.PairColor);
    }

    // Standing on an exit the shark came out of: the route's last two cells are exit and entrance.
    private bool IsOnTunnelExit()
    {
        return currentRoute.Count >= 3 && tunnels.TryGetValue(playerCell, out TunnelTile tunnel)
            && !tunnel.IsEntrance && tunnelEntrances[tunnel.Pair] == currentRoute[currentRoute.Count - 2];
    }

    private bool IsOnTunnelEntrance()
    {
        return tunnels.TryGetValue(playerCell, out TunnelTile tunnel) && tunnel.IsEntrance;
    }

    // Right after coming out, pressing the way opposite to how the entrance was entered rewinds,
    // unless open water lies that way: swimming on always wins. Backing up onto the exit from
    // there still rewinds through the cave.
    private bool TryTunnelUndo(Vector2Int direction)
    {
        if (!IsOnTunnelExit()) return false;
        Vector2Int entrance = currentRoute[currentRoute.Count - 2];
        if (direction != currentRoute[currentRoute.Count - 3] - entrance) return false;
        if (CanSlideTo(playerCell + direction, direction)) return false;
        autoMoveRoutine = StartCoroutine(RewindAlongCurrent());
        return true;
    }

    private void FadeTunnels(float progress)
    {
        foreach (TunnelTile tunnel in tunnels.Values) tunnel.ApplyFade(progress);
    }
}
