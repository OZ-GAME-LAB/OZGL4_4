using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleFlow : IBattleQuery
{
    private const int FirstSkill = 0;

    private readonly BattleField field;
    private readonly BattleAttack attack;
    private readonly BattleSkillCaster skillCaster;
    private readonly RoundStartEffects roundStartEffects = new RoundStartEffects();
    private readonly TurnOrder turnOrder = new TurnOrder();
    private readonly List<AttackResult> legacyResults = new List<AttackResult>(2); // 옛 AttackWithCurrentUnit 전용

    private int round;
    private BattleUnit currentUnit;
    private bool hasMoved;
    private BattleResult result = BattleResult.None;

    public event Action<BattleResult> Finished;
    public event Action Moved;
    // 결과 목록은 다음 행동 때 다시 쓰이므로 들고 있지 않는다.
    public event Action<BattleUnit, IReadOnlyList<AttackResult>> Attacked;
    public event Action<BattleUnit, BattleSkill, IReadOnlyList<AttackResult>> SkillUsed;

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
        Moved?.Invoke();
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
        return currentUnit != null && skillCaster.CanCast(currentUnit, FirstSkill, field);
    }

    public bool CanUseSkillAt(GridPosition center)
    {
        return CanUseSkillAt(FirstSkill, center);
    }

    public bool CanUseSkillAt(int skillIndex, GridPosition center)
    {
        return currentUnit != null && skillCaster.CanTarget(currentUnit, skillIndex, field, center);
    }

    public bool CanUseSkillAtFrom(int skillIndex, GridPosition from, GridPosition center)
    {
        return currentUnit != null && skillCaster.CanTargetFrom(currentUnit, skillIndex, field, from, center);
    }

    public int CountSkillTargets(int skillIndex, GridPosition center)
    {
        if (currentUnit == null)
        {
            return 0;
        }

        return skillCaster.CountTargets(currentUnit, skillIndex, field, center);
    }

    public BattleUnit GetSkillTarget(int skillIndex, GridPosition center)
    {
        return skillCaster.GetTarget(currentUnit, skillIndex, field, center);
    }

    // results: 비우고 채움. [0] = 맞은 유닛의 피해, 반격이 있으면 [1] = 공격한 유닛이 받은 반격
    public bool AttackWithCurrentUnit(GridPosition targetPosition, List<AttackResult> results)
    {
        results.Clear();
        if (!TryGetAttackTarget(targetPosition, out BattleUnit target))
        {
            Debug.LogError($"공격할 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {targetPosition}");
            return false;
        }

        attack.Attack(currentUnit, target, results);
        Attacked?.Invoke(currentUnit, results);
        ResolveAfterAction();
        return true;
    }

    // 옛 모양 (코어 데모용). 피해 줄만 돌려준다. 반격은 일어나지만 결과에는 안 담긴다.
    [Obsolete("AttackWithCurrentUnit(targetPosition, List<AttackResult> results)를 쓸 것")]
    public bool AttackWithCurrentUnit(GridPosition targetPosition, out AttackResult result)
    {
        bool attacked = AttackWithCurrentUnit(targetPosition, legacyResults);
        result = attacked ? legacyResults[0] : default;
        return attacked;
    }

    // results: 비우고 채움(스킬을 맞거나 받은 유닛마다 한 줄)
    public bool UseSkillWithCurrentUnit(GridPosition center, List<AttackResult> results)
    {
        return UseSkillWithCurrentUnit(FirstSkill, center, results);
    }

    public bool UseSkillWithCurrentUnit(int skillIndex, GridPosition center, List<AttackResult> results)
    {
        results.Clear();
        if (!CanUseSkillAt(skillIndex, center))
        {
            Debug.LogError($"스킬을 쓸 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, 스킬 {skillIndex}, {center}");
            return false;
        }

        skillCaster.Cast(currentUnit, skillIndex, field, center, results);
        SkillUsed?.Invoke(currentUnit, currentUnit.Data.GetSkill(skillIndex), results);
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
        roundStartEffects.Apply(field); // 끝난 속도 버프가 순서에 남지 않게, 상태를 먼저 줄이고 차례를 정한다.
        turnOrder.StartRound(field.Allies, field.Enemies);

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
