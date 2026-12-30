using System;
using UnityEngine;

public class UnitPointer : MonoBehaviour
{
    [SerializeField] private BattleFieldView fieldView;
    [SerializeField] private BattleGridView allyGrid;
    [SerializeField] private BattleGridView enemyGrid;

    private BattleUnit orderUnit; // 행동 순서 칸에서 가리킨 유닛
    private BattleUnit fieldUnit; // 전장에서 가리킨 유닛
    private BattleUnit unit;
    private bool hasCell;
    private GridPosition cell;

    public event Action Changed;

    // 순서 칸이나 전장에서 마우스로 가리키고 있는 유닛. 없으면 null
    public BattleUnit Unit { get { return unit; } }

    private void OnDisable()
    {
        orderUnit = null;
        fieldUnit = null;
        // 씬이 닫힐 때는 판이 먼저 사라질 수 있다.
        if (allyGrid != null && enemyGrid != null)
        {
            Point(null, false, default);
        }
    }

    private void Update()
    {
        // 가리키는 동안 유닛이 자리를 옮길 수 있어 칸도 함께 본다.
        BattleUnit newUnit = orderUnit ?? fieldUnit;
        GridPosition newCell = default;
        bool isOnGrid = newUnit != null && fieldView.TryGetCell(newUnit, out newCell);
        if (newUnit != unit || isOnGrid != hasCell || newCell != cell)
        {
            Point(newUnit, isOnGrid, newCell);
        }
    }

    // null이면 순서 칸에서 벗어난 것
    public void PointFromOrder(BattleUnit orderedUnit)
    {
        orderUnit = orderedUnit;
    }

    // null이면 유닛 위에 있지 않은 것
    public void PointFromField(BattleUnit hoveredUnit)
    {
        fieldUnit = hoveredUnit;
    }

    private void Point(BattleUnit newUnit, bool isOnGrid, GridPosition newCell)
    {
        allyGrid.HidePointed();
        enemyGrid.HidePointed();
        bool isOtherUnit = newUnit != unit;
        unit = newUnit;
        hasCell = isOnGrid;
        cell = newCell;
        if (hasCell)
        {
            BattleGridView grid = unit.Team == BattleTeam.Ally ? allyGrid : enemyGrid;
            grid.ShowPointed(cell);
        }

        if (isOtherUnit)
        {
            Changed?.Invoke();
        }
    }
}
