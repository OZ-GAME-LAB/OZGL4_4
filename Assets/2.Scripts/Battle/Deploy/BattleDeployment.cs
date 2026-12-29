using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleDeployment
{
    private const int CellCount = BattleGrid.LineCount * BattleGrid.LaneCount;

    private readonly BattleGrid grid = new BattleGrid(BattleTeam.Ally);
    private readonly List<BattleUnit> units = new List<BattleUnit>();
    private readonly List<BattleUnit> deployedUnits = new List<BattleUnit>();
    private readonly int maxUnits;
    private bool isLocked;

    public event Action Changed;

    public BattleDeployment(IReadOnlyList<BattleUnitData> unitDatas, int maxUnits)
    {
        if (maxUnits < 1 || maxUnits > CellCount)
        {
            Debug.LogError($"최대 배치 수가 1~{CellCount} 밖이라 맞춤: {maxUnits}");
        }

        this.maxUnits = Mathf.Clamp(maxUnits, 1, CellCount);

        for (int i = 0; i < unitDatas.Count; i++)
        {
            units.Add(new BattleUnit(unitDatas[i], BattleTeam.Ally));
        }
    }

    public BattleGrid Grid { get { return grid; } }
    public IReadOnlyList<BattleUnit> Units { get { return units; } }
    public IReadOnlyList<BattleUnit> DeployedUnits { get { return deployedUnits; } }
    public int MaxUnits { get { return maxUnits; } }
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
            bool moved = grid.Reposition(unit, position);
            if (moved)
            {
                Changed?.Invoke();
            }

            return moved;
        }

        grid.Place(unit, position);
        deployedUnits.Add(unit);
        Changed?.Invoke();
        return true;
    }

    // 놓지 않은 유닛을, 이미 놓인 유닛과 바꿀 수 있는지
    public bool CanReplace(BattleUnit unit, GridPosition position)
    {
        if (isLocked || !units.Contains(unit) || deployedUnits.Contains(unit))
        {
            return false;
        }

        return BattleGrid.IsInside(position) && grid.GetUnit(position) != null;
    }

    public bool Replace(BattleUnit unit, GridPosition position)
    {
        if (!CanReplace(unit, position))
        {
            return false;
        }

        BattleUnit previous = grid.GetUnit(position);
        grid.Remove(previous);
        grid.Place(unit, position);
        deployedUnits[deployedUnits.IndexOf(previous)] = unit;
        Changed?.Invoke();
        return true;
    }

    public bool Remove(BattleUnit unit)
    {
        if (isLocked || !deployedUnits.Contains(unit))
        {
            return false;
        }

        grid.Remove(unit);
        deployedUnits.Remove(unit);
        Changed?.Invoke();
        return true;
    }

    public bool ApplyAbsorption(BattleUnitData updatedData, string materialId)
    {
        if (isLocked)
        {
            Debug.LogError($"전투가 시작된 뒤에는 흡수를 반영할 수 없음: ID {updatedData.Id}");
            return false;
        }

        if (updatedData.Id == materialId)
        {
            Debug.LogError($"자기 자신을 흡수할 수 없음: ID {materialId}");
            return false;
        }

        int targetIndex = IndexOfUnit(updatedData.Id);
        int materialIndex = IndexOfUnit(materialId);
        if (targetIndex < 0 || materialIndex < 0)
        {
            Debug.LogError($"배치 목록에 없는 유닛: 강화 ID {updatedData.Id} ({targetIndex}), 재료 ID {materialId} ({materialIndex})");
            return false;
        }

        BattleUnit oldTarget = units[targetIndex];
        BattleUnit material = units[materialIndex];

        RemoveMaterial(material);
        ReplaceUnit(oldTarget, new BattleUnit(updatedData, BattleTeam.Ally));
        Changed?.Invoke();
        return true;
    }

    public void Lock()
    {
        isLocked = true;
    }

    private void RemoveMaterial(BattleUnit material)
    {
        if (deployedUnits.Remove(material))
        {
            grid.Remove(material);
        }

        units.Remove(material);
    }

    private void ReplaceUnit(BattleUnit oldUnit, BattleUnit newUnit)
    {
        units[units.IndexOf(oldUnit)] = newUnit;

        int deployedIndex = deployedUnits.IndexOf(oldUnit);
        if (deployedIndex < 0)
        {
            return;
        }

        grid.TryGetPosition(oldUnit, out GridPosition position);
        grid.Remove(oldUnit);
        grid.Place(newUnit, position);
        deployedUnits[deployedIndex] = newUnit;
    }

    private int IndexOfUnit(string id)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
