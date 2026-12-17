using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleFlow : IBattleQuery
{
    private readonly BattleField field;
    private readonly BattleAttack attack;
    private readonly BattleSkillCaster skillCaster;
    private readonly RoundStartEffects roundStartEffects = new RoundStartEffects();
    private readonly List<AttackResult> skillResults = new List<AttackResult>(BattleGrid.LineCount * BattleGrid.LaneCount); // 스킬마다 다시 채워 쓴다
    private readonly TurnOrder turnOrder = new TurnOrder();

    private int round;
    private BattleUnit currentUnit;
    private bool hasMoved;
    private BattleResult result = BattleResult.None;

    public event Action<BattleResult> Finished;

    public BattleFlow(BattleField field, BattleAttack attack, BattleSkillCaster skillCaster)
    {
        this.field = field;
        this.attack = attack;
        this.skillCaster = skillCaster;

        StartNextTurn();
    }

    public int Round { get { return round; } }
    public BattleUnit CurrentUnit { get { return currentUnit; } }
    public bool HasMoved { get { return hasMoved; } }
    public IReadOnlyList<BattleUnit> Order { get { return turnOrder.Order; } }
    public BattleResult Result { get { return result; } }
    public bool IsFinished { get { return result != BattleResult.None; } }

    public bool CanMoveCurrentUnit(GridPosition destination)
    {
        if (currentUnit == null || hasMoved)
        {
            return false;
        }

        return field.GetGrid(currentUnit.Team).CanMove(currentUnit, destination);
    }

    public bool MoveCurrentUnit(GridPosition destination)
    {
        if (!CanMoveCurrentUnit(destination))
        {
            Debug.LogError($"이동할 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {destination}, 이미 이동함 {hasMoved}");
            return false;
        }

        field.GetGrid(currentUnit.Team).Move(currentUnit, destination);
        hasMoved = true;
        return true;
    }

    public bool TryGetAttackTarget(GridPosition targetPosition, out BattleUnit target)
    {
        if (currentUnit == null)
        {
            target = null;
            return false;
        }

        return attack.TryGetTarget(currentUnit, field, targetPosition, out target);
    }

    public bool TryGetAttackTargetFrom(GridPosition from, GridPosition targetPosition, out BattleUnit target)
    {
        if (currentUnit == null)
        {
            target = null;
            return false;
        }

        return attack.TryGetTargetFrom(currentUnit, field, from, targetPosition, out target);
    }

    public bool TryGetPosition(BattleUnit unit, out GridPosition position)
    {
        return field.TryGetPosition(unit, out position);
    }

    public BattleUnit GetTeammateAt(GridPosition position)
    {
        if (currentUnit == null || !BattleGrid.IsInside(position))
        {
            return null;
        }

        return field.GetGrid(currentUnit.Team).GetUnit(position);
    }

    public bool CanAttackFrom(BattleUnit unit, GridPosition position)
    {
        return attack.CanAttackFrom(unit, position);
    }

    public bool CanUseSkill()
    {
        return currentUnit != null && skillCaster.CanCast(currentUnit, field);
    }

    public bool CanUseSkillAt(GridPosition center)
    {
        return currentUnit != null && skillCaster.CanTarget(currentUnit, field, center);
    }

    public bool CanUseSkillAtFrom(GridPosition from, GridPosition center)
    {
        return currentUnit != null && skillCaster.CanTargetFrom(currentUnit, field, from, center);
    }

    public int CountSkillTargets(GridPosition center)
    {
        if (currentUnit == null)
        {
            return 0;
        }

        return skillCaster.CountTargets(currentUnit, field, center);
    }

    public bool AttackWithCurrentUnit(GridPosition targetPosition, out AttackResult result)
    {
        if (!TryGetAttackTarget(targetPosition, out BattleUnit target))
        {
            Debug.LogError($"공격할 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {targetPosition}");
            result = default;
            return false;
        }

        result = attack.Attack(currentUnit, target);
        ResolveAfterAction();
        return true;
    }

    // results는 다음 스킬을 쓸 때 다시 채워지므로, 필요하면 그 전에 읽어 둔다.
    public bool UseSkillWithCurrentUnit(GridPosition center, out IReadOnlyList<AttackResult> results)
    {
        results = skillResults;
        if (!CanUseSkillAt(center))
        {
            Debug.LogError($"스킬을 쓸 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {center}, 남은 쿨타임 {currentUnit?.SkillCooldown}");
            skillResults.Clear();
            return false;
        }

        skillCaster.Cast(currentUnit, field, center, skillResults);
        ResolveAfterAction();
        return true;
    }

    public void EndTurn()
    {
        if (IsFinished)
        {
            Debug.LogError($"이미 끝난 전투의 차례를 넘기려 함: {result}");
            return;
        }

        StartNextTurn();
    }

    // 공격·스킬 뒤 공통: 쓰러진 유닛을 빼고, 전투가 끝나지 않았으면 차례를 넘긴다.
    private void ResolveAfterAction()
    {
        RemoveDeadUnits(field.Allies);
        RemoveDeadUnits(field.Enemies);

        if (TryFinish())
        {
            return;
        }

        EndTurn();
    }

    private void RemoveDeadUnits(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            BattleUnit unit = units[i];
            if (unit.IsDead && field.TryGetPosition(unit, out _))
            {
                field.Remove(unit);
                turnOrder.Remove(unit);
            }
        }
    }

    private void StartNextTurn()
    {
        hasMoved = false;

        if (turnOrder.TryGetNext(out currentUnit))
        {
            return;
        }

        round++;
        turnOrder.StartRound(field.Allies, field.Enemies);
        roundStartEffects.Apply(field);

        if (!turnOrder.TryGetNext(out currentUnit))
        {
            Debug.LogError("행동할 유닛이 하나도 없음");
        }
    }

    private bool TryFinish()
    {
        if (field.AreAllDead(BattleTeam.Enemy))
        {
            result = BattleResult.Victory;
        }
        else if (field.AreAllDead(BattleTeam.Ally))
        {
            result = BattleResult.Defeat;
        }
        else
        {
            return false;
        }

        currentUnit = null;
        hasMoved = false;
        Finished?.Invoke(result);
        return true;
    }
}
