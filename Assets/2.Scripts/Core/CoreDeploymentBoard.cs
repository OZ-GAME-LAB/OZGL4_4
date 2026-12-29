using System.Collections.Generic;
using UnityEngine;

internal sealed class CoreDeploymentBoard
{
    // Match the unit placement in BattleField.prefab.
    private static readonly Vector3 footOffset = new Vector3(0f, -0.38f, 0f);
    private const float UnitScale = 0.9f;

    private readonly BattleManager battle;
    private readonly BattleGridView allyGrid;
    private readonly BattleGridView enemyGrid;
    private readonly UnitStatusView statusPrefab;
    private readonly Dictionary<BattleUnit, BattleUnitView> previews = new();
    private readonly List<BattleUnit> removed = new();
    private bool showing;

    internal Bounds Bounds { get; }

    internal CoreDeploymentBoard(BattleManager battle, BattleGridView allyGrid, BattleGridView enemyGrid,
        UnitStatusView statusPrefab)
    {
        this.battle = battle;
        this.allyGrid = allyGrid;
        this.enemyGrid = enemyGrid;
        this.statusPrefab = statusPrefab;

        var bounds = new Bounds(allyGrid.GetCellPosition(default), Vector3.zero);
        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                var cell = new GridPosition((GridLine)line, lane);
                bounds.Encapsulate(allyGrid.GetCellPosition(cell));
                bounds.Encapsulate(enemyGrid.GetCellPosition(cell));
            }
        }
        // Include the tile edges and the status icons above the units.
        bounds.Expand(new Vector3(1.6f, 2.2f, 0f));
        Bounds = bounds;
    }

    internal bool TryGetAllyCell(Vector2 worldPoint, out GridPosition position) =>
        allyGrid.TryGetCell(worldPoint, out position);

    internal Vector3 GetAllyCellPosition(GridPosition position) => allyGrid.GetCellPosition(position);

    internal Vector3 GetTeamLabelPosition(BattleTeam team)
    {
        BattleGridView grid = team == BattleTeam.Ally ? allyGrid : enemyGrid;
        return (grid.GetCellPosition(new GridPosition(GridLine.Front, 0))
            + grid.GetCellPosition(new GridPosition(GridLine.Back, 0))) * 0.5f + Vector3.up * 1.17f;
    }

    internal void Show(BattleDeployment deployment, BattleUnit selected, GridPosition? focus)
    {
        allyGrid.gameObject.SetActive(true);
        enemyGrid.gameObject.SetActive(true);
        foreach (var pair in previews)
        {
            BattleGrid grid = pair.Key.Team == BattleTeam.Ally ? deployment.Grid : battle.Enemies.Grid;
            if (!grid.TryGetPosition(pair.Key, out _))
            {
                RemovePreview(pair.Value);
                removed.Add(pair.Key);
            }
        }
        foreach (BattleUnit unit in removed) previews.Remove(unit);
        removed.Clear();

        ShowUnits(deployment.DeployedUnits, deployment.Grid, allyGrid, selected);
        ShowUnits(battle.Enemies.Units, battle.Enemies.Grid, enemyGrid, null);
        MarkAllyCells(deployment, selected, focus);
    }

    internal void Clear()
    {
        foreach (BattleUnitView view in previews.Values) RemovePreview(view);
        previews.Clear();
        if (showing && allyGrid != null)
            MarkAllyCells(null, null, null);
        showing = false;
    }

    private void MarkAllyCells(BattleDeployment deployment, BattleUnit selected, GridPosition? focus)
    {
        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                var cell = new GridPosition((GridLine)line, lane);
                BattleCellMark mark = BattleCellMark.None;
                if (cell == focus) mark = BattleCellMark.Affected;
                else if (selected != null && deployment.Grid.GetUnit(cell) != selected && deployment.CanPlace(selected, cell))
                    mark = BattleCellMark.Selectable;
                allyGrid.SetMark(cell, mark);
            }
        }
        showing = deployment != null;
    }

    private void ShowUnits(IReadOnlyList<BattleUnit> units, BattleGrid grid, BattleGridView gridView, BattleUnit selected)
    {
        foreach (BattleUnit unit in units)
        {
            if (!grid.TryGetPosition(unit, out GridPosition cell)) continue;
            if (!previews.TryGetValue(unit, out BattleUnitView view))
            {
                battle.TryGetBody(unit, out UnitMotionAnimator body);
                view = BattleUnitView.Create(gridView.transform, Vector3.zero, statusPrefab);
                view.name = "Deployment preview";
                view.transform.localScale = Vector3.one * UnitScale;
                view.Bind(unit, body);
                previews.Add(unit, view);
            }
            view.transform.position = gridView.GetCellPosition(cell) + footOffset;
            view.SetSelection(unit == selected ? UnitSelectionMark.Ally : UnitSelectionMark.None);
        }
    }

    private static void RemovePreview(BattleUnitView view)
    {
        if (view == null) return;
        view.gameObject.SetActive(false);
        Object.Destroy(view.gameObject);
    }
}
