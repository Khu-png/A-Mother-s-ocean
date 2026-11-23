using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Current tiles: stepping onto one carries the shark on, tile by tile, until it reaches a
// tile that is not a current or something in the way stops it. Backtracking never triggers it.
public partial class GridMap
{
    [Header("Conveyor")]
    [SerializeField, Min(0.05f)] private float conveyorStepDelay = 0.17f;
    [SerializeField, Min(0.05f)] private float conveyorRewindDelay = 0.13f;
    private readonly Dictionary<Vector2Int, ConveyorTile> conveyors = new Dictionary<Vector2Int, ConveyorTile>();
    private Coroutine autoMoveRoutine;

    private const int WIND_STREAK_COUNT = 3;
    private bool IsSliding => autoMoveRoutine != null || tunnelRoutine != null;

    // A shark standing on a current can only leave along it, and cannot enter one head-on.
    private bool ConveyorAllows(Vector2Int fromCell, Vector2Int toCell, Vector2Int direction)
    {
        if (conveyors.TryGetValue(fromCell, out ConveyorTile source) && source.Direction != direction) return false;
        return !conveyors.TryGetValue(toCell, out ConveyorTile target) || target.Direction != -direction;
    }

    // The current tile that refused this move, so it can flash.
    private bool TryGetConveyorBlocker(Vector2Int direction, out Vector2Int cell)
    {
        cell = playerCell;
        if (conveyors.TryGetValue(playerCell, out ConveyorTile source) && source.Direction != direction) return true;
        cell = playerCell + direction;
        return conveyors.ContainsKey(cell);
    }

    // Each tile the shark enters dips and springs back, so a long ride sends a wave along
    // the current, and a gust of wind streaks past the shark.
    private void EnterConveyor()
    {
        if (!conveyors.TryGetValue(playerCell, out ConveyorTile current)) return;
        if (autoMoveRoutine == null) SendWave(current);
        bubbles.PlayWind(CellToLocalPosition(playerCell), current.Direction, WIND_STREAK_COUNT, 1.1f);
        BeginConveyorSlide();
    }

    // The dip runs ahead along the whole current, timed to meet the shark tile by tile.
    private void SendWave(ConveyorTile first)
    {
        Vector2Int cell = first.Tile.Cell;
        for (int step = 0; step < conveyors.Count && conveyors.TryGetValue(cell, out ConveyorTile next); step++)
        {
            next.PlayDip(step * conveyorStepDelay);
            cell += next.Direction;
        }
    }

    // Backing out of a current rewinds the whole of it, tile by tile at a steady pace.
    private void ContinueRewind()
    {
        if (autoMoveRoutine != null || !NeedsRewind()) return;
        autoMoveRoutine = StartCoroutine(RewindAlongCurrent());
    }

    private IEnumerator RewindAlongCurrent()
    {
        while (NeedsRewind())
        {
            yield return new WaitForSeconds(conveyorRewindDelay);
            bool throughTunnel = IsOnTunnelExit();
            Vector2Int origin = playerCell;
            UndoLastRouteCell();
            playerCell = currentRoute[currentRoute.Count - 1];
            if (throughTunnel) yield return TeleportPlayer(origin, playerCell);
            else player.MoveTo(playerCell, CellToLocalPosition(playerCell));
            MarkCurrentCell();
            feedback.PlayBacktrack();
        }
        autoMoveRoutine = null;
    }

    private void BeginConveyorSlide()
    {
        if (autoMoveRoutine != null || !conveyors.ContainsKey(playerCell)) return;
        autoMoveRoutine = StartCoroutine(SlideAlongCurrent());
    }

    // Backing up never rests on a current, on an exit that was come out of, or on an entrance.
    private bool NeedsRewind()
    {
        return conveyors.ContainsKey(playerCell) || IsOnTunnelExit() || IsOnTunnelEntrance();
    }

    private void StopConveyorSlide()
    {
        if (autoMoveRoutine != null) StopCoroutine(autoMoveRoutine);
        if (tunnelRoutine != null) StopCoroutine(tunnelRoutine);
        autoMoveRoutine = null;
        tunnelRoutine = null;
    }

    private IEnumerator SlideAlongCurrent()
    {
        while (conveyors.TryGetValue(playerCell, out ConveyorTile current))
        {
            yield return new WaitForSeconds(conveyorStepDelay);
            Vector2Int next = playerCell + current.Direction;
            if (!GameManager.IsState(GameState.Gameplay) || !CanSlideTo(next, current.Direction)) break;
            TryMove(current.Direction);
        }
        autoMoveRoutine = null;
    }

    // The current stops quietly when its way on is blocked, already swum, or still locked.
    private bool CanSlideTo(Vector2Int next, Vector2Int direction)
    {
        return BlockReason(playerCell, next, direction) == MoveBlockReason.None && !pathTrail.HasMark(next);
    }
}
