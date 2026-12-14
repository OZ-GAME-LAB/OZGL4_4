using System.Collections.Generic;

public class BattleDeployment
{
    public const int MaxUnits = 3;

    private readonly BattleGrid grid = new BattleGrid(BattleTeam.Ally);
    private readonly List<BattleUnit> units = new List<BattleUnit>();
    private readonly List<BattleUnit> deployedUnits = new List<BattleUnit>();
    private bool isLocked;

    public BattleDeployment(IReadOnlyList<BattleUnitData> unitDatas)
    {
        for (int i = 0; i < unitDatas.Count; i++)
        {
            units.Add(new BattleUnit(unitDatas[i], BattleTeam.Ally));
        }
    }

    public BattleGrid Grid { get { return grid; } }
    public IReadOnlyList<BattleUnit> Units { get { return units; } }
    public IReadOnlyList<BattleUnit> DeployedUnits { get { return deployedUnits; } }
    public bool IsFull { get { return deployedUnits.Count >= MaxUnits; } }
    public bool CanStartBattle { get { return deployedUnits.Count > 0; } }

    public bool CanPlace(BattleUnit unit, GridPosition position)
    {
        if (isLocked)
        {
            return false;
        }

        if (!units.Contains(unit) || !BattleGrid.IsInside(position))
        {
            return false;
        }

        if (deployedUnits.Contains(unit))
        {
            return true;
        }

        return !IsFull && grid.GetUnit(position) == null;
    }

    public bool Place(BattleUnit unit, GridPosition position)
    {
        if (!CanPlace(unit, position))
        {
            return false;
        }

        if (deployedUnits.Contains(unit))
        {
            return grid.Reposition(unit, position);
        }

        grid.Place(unit, position);
        deployedUnits.Add(unit);
        return true;
    }

    public bool Remove(BattleUnit unit)
    {
        if (isLocked)
        {
            return false;
        }

        bool removed = grid.Remove(unit);
        if (!removed)
        {
            return false;
        }

        deployedUnits.Remove(unit);
        return true;
    }

    public void Lock()
    {
        isLocked = true;
    }
}
