using UnityEngine;

public static class EnemyTargeting
{
    private const int CellCount = BattleGrid.LineCount * BattleGrid.LaneCount;

    public static bool TryPickRandom(IBattleQuery battle, out GridPosition targetPosition)
    {
        targetPosition = default;
        int candidateCount = 0;

        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (!TryGetTargetAt(battle, cell, out _))
            {
                continue;
            }

            // n번째 후보를 1/n 확률로 바꿔 끼우면 모든 후보가 같은 확률로 남는다.
            candidateCount++;
            if (Random.Range(0, candidateCount) == 0)
            {
                targetPosition = cell;
            }
        }

        return candidateCount > 0;
    }

    public static bool TryPickLowestHealth(IBattleQuery battle, bool backLineOnly, out GridPosition targetPosition)
    {
        targetPosition = default;
        int lowestHealth = int.MaxValue;
        int tieCount = 0;

        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (backLineOnly && cell.Line != GridLine.Back)
            {
                continue;
            }

            if (!TryGetTargetAt(battle, cell, out BattleUnit target))
            {
                continue;
            }

            int health = target.CurrentHealth;
            if (health < lowestHealth)
            {
                lowestHealth = health;
                tieCount = 1;
                targetPosition = cell;
            }
            else if (health == lowestHealth)
            {
                tieCount++;
                if (Random.Range(0, tieCount) == 0)
                {
                    targetPosition = cell;
                }
            }
        }

        return tieCount > 0;
    }

    public static bool TryPickBestSkillCenter(IBattleQuery battle, out GridPosition center)
    {
        center = default;
        int bestCount = 0;
        int tieCount = 0;

        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (!battle.CanUseSkillAt(cell))
            {
                continue;
            }

            int count = battle.CountSkillTargets(cell);
            if (count > bestCount)
            {
                bestCount = count;
                tieCount = 1;
                center = cell;
            }
            else if (count == bestCount)
            {
                tieCount++;
                if (Random.Range(0, tieCount) == 0)
                {
                    center = cell;
                }
            }
        }

        return tieCount > 0;
    }

    // 이 칸을 공격하면 그 칸에 서 있는 유닛이 맞을 때만 후보로 친다.
    // 앞 유닛이 대신 맞는 칸은 빼야 같은 유닛이 두 번 세어지지 않는다.
    private static bool TryGetTargetAt(IBattleQuery battle, GridPosition cell, out BattleUnit target)
    {
        if (!battle.TryGetAttackTarget(cell, out target))
        {
            return false;
        }

        if (!battle.TryGetPosition(target, out GridPosition targetPosition))
        {
            return false;
        }

        return targetPosition.Line == cell.Line && targetPosition.Lane == cell.Lane;
    }

    private static GridPosition GetCell(int index)
    {
        return new GridPosition((GridLine)(index / BattleGrid.LaneCount), index % BattleGrid.LaneCount);
    }
}
