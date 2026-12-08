using System.Collections.Generic;
using UnityEngine;

public partial class GridMap
{
    private bool tutorialInputLocked;
    private bool tutorialAdvancePending;

    // While a tutorial page is up, the shark does not move and a tap or a swipe turns the page.
    public void SetTutorialLock(bool locked)
    {
        tutorialInputLocked = locked;
        tutorialAdvancePending = false;
        inputReader.Reset();
    }

    public bool ConsumeTutorialAdvance()
    {
        bool advanced = tutorialAdvancePending;
        tutorialAdvancePending = false;
        return advanced;
    }

    private void ReadTutorialAdvance()
    {
        bool canAdvance = !LoadingManager.Ins.IsLoading && GameManager.IsState(GameState.Gameplay);
        if (inputReader.TryReadAdvance(canAdvance)) tutorialAdvancePending = true;
    }

    public TutorialFocusData GetTutorialFocus(TutorialFocusKind kind)
    {
        switch (kind)
        {
            case TutorialFocusKind.Player:
                return CreateFocus(player.WorldPosition,
                    player.DisplaySprite, player.DisplayColor);
            case TutorialFocusKind.Target:
                return TargetFocus();
            case TutorialFocusKind.Finish:
                return CreateFocus(finishPoint.WorldPosition,
                    finishPoint.DisplaySprite, finishPoint.DisplayColor);
            case TutorialFocusKind.Rock:
                return CellFocus(blocks, "cục đá");
            case TutorialFocusKind.OneWay:
                return CellFocus(oneWayPaths, "ô một chiều");
            case TutorialFocusKind.Whirlpool:
                return CellFocus(rotateButtons, "xoáy nước");
            case TutorialFocusKind.Ice:
                return IceFocus();
            case TutorialFocusKind.Current:
                return CellFocus(conveyors, "ô dòng chảy");
            case TutorialFocusKind.TunnelEntrance:
                return TunnelFocus(true);
            case TutorialFocusKind.TunnelExit:
                return TunnelFocus(false);
            default:
                throw GameErrors.Create(GameError.TutorialFocusUnknown, "Loại mục tiêu tutorial không hợp lệ.");
        }
    }

    private TutorialFocusData TargetFocus()
    {
        foreach (TargetPoint target in targets.Values)
        {
            return CreateFocus(target.WorldPosition,
                target.DisplaySprite, target.DisplayColor);
        }
        throw GameErrors.Create(GameError.TutorialBabyMissing, "Level tutorial cần có một cá mập con.");
    }

    // Copies the nearest tile's look so it can be drawn above the dim overlay.
    private TutorialFocusData CellFocus<T>(Dictionary<Vector2Int, T> cells, string label)
    {
        MapTile tile = tiles[NearestCell(cells, label)];
        return TileFocus(tile, tile.DisplaySprite, tile.DisplayColor, tile.WorldRotation);
    }

    // The ice is drawn over its baby, so it is shown with the ice's own picture.
    private TutorialFocusData IceFocus()
    {
        Vector2Int cell = NearestCell(iceCovers, "ô băng");
        return TileFocus(tiles[cell], iceCovers[cell].DisplaySprite, Color.white, 0f);
    }

    // Both tunnel pages show one pair: the nearest entrance, then the exit of its colour.
    private TutorialFocusData TunnelFocus(bool entrance)
    {
        Vector2Int cell = NearestTunnelEntrance();
        if (!entrance) cell = tunnelExits[tunnels[cell].Pair];
        return TileFocus(tiles[cell], tunnels[cell].FocusSprite, Color.white, 0f);
    }

    private Vector2Int NearestTunnelEntrance()
    {
        bool found = false;
        Vector2Int nearest = default;
        int nearestDistance = int.MaxValue;
        foreach (KeyValuePair<Vector2Int, TunnelTile> pair in tunnels)
        {
            int distance = (pair.Key - playerCell).sqrMagnitude;
            if (!pair.Value.IsEntrance || distance >= nearestDistance) continue;
            nearest = pair.Key;
            nearestDistance = distance;
            found = true;
        }
        if (!found) throw GameErrors.Create(GameError.TutorialTunnelMissing, "Level tutorial cần có ít nhất một ô đường hầm.");
        return nearest;
    }

    private TutorialFocusData TileFocus(MapTile tile, Sprite sprite, Color color, float rotationDegrees)
    {
        Vector3 center = tile.WorldPosition;
        Vector2 worldSize = tile.WorldSize;
        Vector2 origin = cameraController.WorldToScreen(center);
        Vector2 right = cameraController.WorldToScreen(center + Vector3.right * worldSize.x);
        Vector2 up = cameraController.WorldToScreen(center + Vector3.up * worldSize.y);
        Vector2 screenSize = new Vector2(Mathf.Abs(right.x - origin.x), Mathf.Abs(up.y - origin.y));
        return new TutorialFocusData(origin, sprite, color, screenSize, rotationDegrees);
    }

    private Vector2Int NearestCell<T>(Dictionary<Vector2Int, T> cells, string label)
    {
        bool found = false;
        Vector2Int nearest = default;
        int nearestDistance = int.MaxValue;
        foreach (Vector2Int cell in cells.Keys)
        {
            int distance = (cell - playerCell).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = cell;
            nearestDistance = distance;
            found = true;
        }
        if (!found) throw GameErrors.Create(GameError.TutorialTileMissing, $"Level tutorial cần có ít nhất một {label}.");
        return nearest;
    }

    private TutorialFocusData CreateFocus(Vector3 worldPosition,
        Sprite sprite, Color color)
    {
        Vector2 screenPosition = cameraController.WorldToScreen(worldPosition);
        return new TutorialFocusData(screenPosition, sprite, color);
    }
}
