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

    private int round;
    private BattleUnit currentUnit;
    private bool hasMoved;
    private GridPosition moveFrom; // hasMoved일 때만 쓴다.
    private BattleResult result = BattleResult.None;

    public event Action<BattleResult> Finished;
    public event Action Moved;
    // 쉴드·상태가 바뀌기 직전. 1라운드는 전투를 만들 때 시작해서 알림이 없다.
    public event Action RoundStarting;
    // 결과 목록은 다음 행동 때 다시 쓰이므로 들고 있지 않는다.
    public event Action<BattleUnit, IReadOnlyList<AttackResult>> Attacked;
    // SkillUsed보다 먼저 부른다. 화면이 연출 전에 유닛을 만들어 둔다.
    public event Action<BattleUnit> Summoned;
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
    // 공격·스킬·턴 종료는 차례를 바로 넘기므로, 이동만 한 동안에만 true다.
    public bool CanUndoMove { get { return hasMoved; } }
    public IReadOnlyList<BattleUnit> Allies { get { return field.Allies; } }
    public IReadOnlyList<BattleUnit> Enemies { get { return field.Enemies; } }
    public IReadOnlyList<BattleUnit> Order { get { return turnOrder.Order; } }
    public BattleResult Result { get { return result; } }
    public bool IsFinished { get { return result != BattleResult.None; } }

    private bool CanCurrentUnitAct { get { return currentUnit != null && !currentUnit.IsTurnBlocked; } }

    public bool CanMoveCurrentUnit(GridPosition destination)
    {
        if (!CanCurrentUnitAct || hasMoved)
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

        field.TryGetPosition(currentUnit, out moveFrom);
        field.GetGrid(currentUnit.Team).Move(currentUnit, destination);
        hasMoved = true;
        Moved?.Invoke();
        return true;
    }

    // 자리를 바꾼 동료도 함께 돌아간다.
    public bool UndoMove()
    {
        if (!CanUndoMove)
        {
            Debug.LogError($"되돌릴 이동이 없음: {currentUnit?.Team} ID {currentUnit?.Id}");
            return false;
        }

        field.GetGrid(currentUnit.Team).Move(currentUnit, moveFrom);
        hasMoved = false;
        Moved?.Invoke();
        return true;
    }

    public bool TryGetAttackTarget(GridPosition targetPosition, out BattleUnit target)
    {
        if (!CanCurrentUnitAct)
        {
            target = null;
            return false;
        }

        return attack.TryGetTarget(currentUnit, field, targetPosition, out target);
    }

    public bool TryGetAttackTargetFrom(GridPosition from, GridPosition targetPosition, out BattleUnit target)
    {
        if (!CanCurrentUnitAct)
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
        return CanCurrentUnitAct && skillCaster.CanTarget(currentUnit, skillIndex, field, center);
    }

    public bool CanUseSkillAtFrom(int skillIndex, GridPosition from, GridPosition center)
    {
        return CanCurrentUnitAct && skillCaster.CanTargetFrom(currentUnit, skillIndex, field, from, center);
    }

    public int CountSkillTargets(int skillIndex, GridPosition center)
    {
        if (currentUnit == null)
        {
            return 0;
        }

        return skillCaster.CountTargets(currentUnit, skillIndex, field, center);
    }

    // 지금 차례인 유닛이 때렸을 때의 피해. 치명타와 대상의 쉴드는 넣지 않는다.
    public int GetExpectedAttackDamage(BattleUnit target)
    {
        return CanCurrentUnitAct && target != null ? attack.GetExpectedDamage(currentUnit, target) : 0;
    }

    public int GetExpectedSkillDamage(int skillIndex, BattleUnit target)
    {
        return CanCurrentUnitAct ? skillCaster.GetDamage(currentUnit, skillIndex, target) : 0;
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
        AddSummons(results);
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

        if (currentUnit != null && currentUnit.IsTurnBlocked)
        {
            currentUnit.EndBlockedTurn();
        }

        StartNextTurn();
    }

    private void AddSummons(List<AttackResult> results)
    {
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].Kind == AttackResultKind.Summoned)
            {
                field.AddSummon(results[i].Target);
                Summoned?.Invoke(results[i].Target);
            }
        }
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
        RoundStarting?.Invoke();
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
