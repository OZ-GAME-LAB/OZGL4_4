using UnityEngine;

// 점수 판정 이동: 가장 높은 칸으로 (제자리 0점)
public static class EnemyMovement
{
    private const int CellCount = BattleGrid.LineCount * BattleGrid.LaneCount;
    private const int ReachScore = 10;

    public static bool TryPickBestMove(IBattleQuery battle, int guardScore, out GridPosition destination)
    {
        destination = default;
        BattleUnit unit = battle.CurrentUnit;
        if (unit == null || !battle.TryGetPosition(unit, out GridPosition current))
        {
            return false;
        }

        int bestScore = 0;
        int tieCount = 0;
        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (!battle.CanMoveCurrentUnit(cell))
            {
                continue;
            }

            int score = ScoreMove(battle, unit, current, cell, guardScore);
            if (score > bestScore)
            {
                bestScore = score;
                tieCount = 1;
                destination = cell;
            }
            else if (tieCount > 0 && score == bestScore)
            {
                tieCount++;
                if (Random.Range(0, tieCount) == 0)
                {
                    destination = cell;
                }
            }
        }

        return tieCount > 0;
    }

    private static int ScoreMove(IBattleQuery battle, BattleUnit unit, GridPosition from, GridPosition to, int guardScore)
    {
        int score = GetReachChange(battle, unit, from, to) * ReachScore;

        BattleUnit teammate = battle.GetTeammateAt(to);
        if (teammate != null)
        {
            score += GetReachChange(battle, teammate, to, from) * ReachScore;
        }

        if (guardScore > 0)
        {
            int guarded = CountExposedBackLine(battle, from, to, false) - CountExposedBackLine(battle, from, to, true);
            score += guarded * guardScore;
        }

        return score;
    }

    private static int GetReachChange(IBattleQuery battle, BattleUnit unit, GridPosition from, GridPosition to)
    {
        bool before = battle.CanAttackFrom(unit, from);
        bool after = battle.CanAttackFrom(unit, to);
        if (before == after)
        {
            return 0;
        }

        return after ? 1 : -1;
    }

    private static int CountExposedBackLine(IBattleQuery battle, GridPosition from, GridPosition to, bool swapped)
    {
        int count = 0;
        for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
        {
            BattleUnit back = GetTeammate(battle, new GridPosition(GridLine.Back, lane), from, to, swapped);
            bool hasBack = back != null && back != battle.CurrentUnit;
            bool hasFront = GetTeammate(battle, new GridPosition(GridLine.Front, lane), from, to, swapped) != null;
            if (hasBack && !hasFront)
            {
                count++;
            }
        }

        return count;
    }

    private static BattleUnit GetTeammate(IBattleQuery battle, GridPosition cell, GridPosition from, GridPosition to, bool swapped)
    {
        if (swapped)
        {
            if (IsSame(cell, from))
            {
                cell = to;
            }
            else if (IsSame(cell, to))
            {
                cell = from;
            }
        }

        return battle.GetTeammateAt(cell);
    }

    private static bool IsSame(GridPosition a, GridPosition b)
    {
        return a.Line == b.Line && a.Lane == b.Lane;
    }

    private static GridPosition GetCell(int index)
    {
        return new GridPosition((GridLine)(index / BattleGrid.LaneCount), index % BattleGrid.LaneCount);
    }
}
