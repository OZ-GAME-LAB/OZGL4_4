using UnityEngine;

// 점수 판정: (제자리·옮길 칸) × (공격·스킬·넘김) 후보 중 최고점 (동점은 무작위)
public static class EnemyScoring
{
    private const int CellCount = BattleGrid.LineCount * BattleGrid.LaneCount;

    private struct Pick
    {
        public int Score;
        public int TieCount;
        public EnemyCandidate Candidate;
    }

    public static EnemyAction PickBest(IBattleQuery battle, EnemyBehaviour behaviour)
    {
        BattleUnit unit = battle.CurrentUnit;
        if (unit == null || !battle.TryGetPosition(unit, out GridPosition current))
        {
            return EnemyAction.Pass();
        }

        Pick pick = default;
        ScoreAt(battle, behaviour, unit, current, current, ref pick);
        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (battle.CanMoveCurrentUnit(cell))
            {
                ScoreAt(battle, behaviour, unit, current, cell, ref pick);
            }
        }

        return pick.Candidate.Action;
    }

    private static void ScoreAt(IBattleQuery battle, EnemyBehaviour behaviour, BattleUnit unit, GridPosition from, GridPosition at, ref Pick pick)
    {
        bool isMove = from != at;
        int teammateReach = 0;
        int guard = 0;
        if (isMove)
        {
            BattleUnit teammate = battle.GetTeammateAt(at);
            if (teammate != null)
            {
                teammateReach = GetReachChange(battle, teammate, at, from);
            }

            guard = CountExposedBackLine(battle, from, at, false) - CountExposedBackLine(battle, from, at, true);
        }

        Consider(behaviour, new EnemyCandidate(WithMove(EnemyAction.Pass(), isMove, from, at), null, null, 0, teammateReach, guard), ref pick);

        for (int i = 0; i < CellCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (TryGetTargetAt(battle, at, cell, out BattleUnit target))
            {
                Consider(behaviour, new EnemyCandidate(WithMove(EnemyAction.Attack(cell), isMove, from, at), target, null, 0, teammateReach, guard), ref pick);
            }
        }

        for (int skillIndex = 0; skillIndex < unit.Data.SkillCount; skillIndex++)
        {
            for (int i = 0; i < CellCount; i++)
            {
                GridPosition cell = GetCell(i);
                if (battle.CanUseSkillAtFrom(skillIndex, at, cell))
                {
                    // 맞히는 수는 옮기기 전 판으로 센다. 지금 스킬은 겨눈 칸이 같으면 맞는 칸도 같아 괜찮지만,
                    // 자리에 따라 범위가 바뀌는 우리 편 스킬이 생기면 옮긴 뒤 판으로 세는 IBattleQuery 함수가 필요하다.
                    int hits = battle.CountSkillTargets(skillIndex, cell);
                    EnemyAction action = WithMove(EnemyAction.Skill(skillIndex, cell), isMove, from, at);
                    Consider(behaviour, new EnemyCandidate(action, battle.GetSkillTarget(skillIndex, cell), unit.Data.GetSkill(skillIndex), hits, teammateReach, guard), ref pick);
                }
            }
        }
    }

    private static void Consider(EnemyBehaviour behaviour, in EnemyCandidate candidate, ref Pick pick)
    {
        int score = behaviour.Score(candidate);
        if (pick.TieCount == 0 || score > pick.Score)
        {
            pick.Score = score;
            pick.TieCount = 1;
            pick.Candidate = candidate;
        }
        else if (score == pick.Score)
        {
            pick.TieCount++;
            if (Random.Range(0, pick.TieCount) == 0)
            {
                pick.Candidate = candidate;
            }
        }
    }

    private static EnemyAction WithMove(EnemyAction action, bool isMove, GridPosition from, GridPosition to)
    {
        return isMove ? action.WithMove(from, to) : action;
    }

    // 그 칸에 서 있는 유닛만 후보 (대신 맞는 칸까지 세면 중복)
    private static bool TryGetTargetAt(IBattleQuery battle, GridPosition from, GridPosition cell, out BattleUnit target)
    {
        if (!battle.TryGetAttackTargetFrom(from, cell, out target))
        {
            return false;
        }

        return battle.TryGetPosition(target, out GridPosition targetPosition) && targetPosition == cell;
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

    // 앞이 빈 우리 후열 유닛 수 (swapped: 자리 바꾼 뒤 기준)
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
            if (cell == from)
            {
                cell = to;
            }
            else if (cell == to)
            {
                cell = from;
            }
        }

        return battle.GetTeammateAt(cell);
    }

    private static GridPosition GetCell(int index)
    {
        return new GridPosition((GridLine)(index / BattleGrid.LaneCount), index % BattleGrid.LaneCount);
    }
}
