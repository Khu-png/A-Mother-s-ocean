using System;
using System.Collections.Generic;
using UnityEngine;

public partial class GridMap
{
    private Action<BlockTile, Vector2> hammerTargetCallback;
    private bool hammerSelecting;
    private bool hammerImpactPending;
    private RockDebris rockDebris;

    public bool IsHammerSelecting => hammerSelecting;
    public bool IsPowerUpBusy => hammerSelecting || hammerImpactPending;
    public bool HasBlocks => blocks.Count > 0;

    public void FillHammerTargetScreenPositions(List<Vector2> positions)
    {
        positions.Clear();
        foreach (BlockTile block in blocks.Values)
            positions.Add(cameraController.WorldToScreen(block.Tile.WorldPosition));
    }

    public bool BeginHammerSelection(Action<BlockTile, Vector2> selected)
    {
        if (IsPowerUpBusy || blocks.Count == 0 || player.IsBusy || AreTilesRotating())
            return false;
        hammerSelecting = true;
        hammerTargetCallback = selected;
        inputReader.Reset();
        return true;
    }

    public void CancelHammerSelection()
    {
        if (!IsPowerUpBusy) return;
        hammerSelecting = false;
        hammerImpactPending = false;
        hammerTargetCallback = null;
        inputReader.Reset();
    }

    public void BreakBlock(BlockTile target)
    {
        Vector2Int cell = target.Tile.Cell;
        if (!blocks.TryGetValue(cell, out BlockTile registered) || registered != target)
            throw GameErrors.Create(GameError.HammerTargetInvalid, "Hammer target is not a registered obstacle.");
        blocks.Remove(cell);
        hammerImpactPending = false;
        target.PlayBreak(() => PlayRockBreak(cell));
        cameraController.PlayImpactImpulse(0.24f, 0.08f);
    }

    // The rock bursts: stone and silt fly and a shock ring runs.
    private void PlayRockBreak(Vector2Int cell)
    {
        feedback.Vibrate(HapticStrength.Medium);
        Vector3 position = CellToLocalPosition(cell);
        rockDebris.Play(position);
        bubbles.PlayRing(position, 1.5f, new Color(1f, 1f, 1f, 0.7f));
        SoundManager.Ins.PlaySound(GameConstants.ROCK_BREAK_SOUND);
    }

    private void ReadHammerInput()
    {
        bool canSelect = GameManager.IsState(GameState.Gameplay)
            && player != null && !player.IsBusy && !AreTilesRotating();
        if (!inputReader.TryReadRelease(canSelect, out Vector2 screenPosition, out bool onUI)) return;
        // Only a rock takes the hammer; a tap anywhere else, buttons too, puts it away.
        if (!onUI && TryGetBlockAt(screenPosition, out BlockTile target)) SelectHammerTarget(target);
        else CancelHammerSelection();
    }

    private bool TryGetBlockAt(Vector2 screenPosition, out BlockTile block)
    {
        block = null;
        Vector3 world = cameraController.ScreenToWorld(screenPosition, runtimeRoot.position.z);
        Vector2 local = runtimeRoot.InverseTransformPoint(world);
        return boardLayout.TryGetCell(local, out Vector2Int cell) && blocks.TryGetValue(cell, out block);
    }

    private void SelectHammerTarget(BlockTile target)
    {
        hammerSelecting = false;
        hammerImpactPending = true;
        inputReader.Reset();
        Vector2 screenPosition = cameraController.WorldToScreen(target.Tile.WorldPosition);
        Action<BlockTile, Vector2> callback = hammerTargetCallback;
        hammerTargetCallback = null;
        callback(target, screenPosition);
    }
}
