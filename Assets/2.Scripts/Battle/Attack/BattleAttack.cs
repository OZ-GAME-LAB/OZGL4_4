using System.Collections.Generic;

public class BattleAttack
{
    private readonly DamageSettings settings;
    private readonly UnitTraitTable traitTable;

    public BattleAttack(DamageSettings settings, UnitTraitTable traitTable)
    {
        this.settings = settings;
        this.traitTable = traitTable;
    }

    public bool TryGetTarget(BattleUnit attacker, BattleField field, GridPosition targetPosition, out BattleUnit target)
    {
        if (!field.TryGetPosition(attacker, out GridPosition from))
        {
            target = null;
            return false;
        }

        return TryGetTargetFrom(attacker, field, from, targetPosition, out target);
    }

    // from 칸에 있다고 가정 (적 AI용)
    public bool TryGetTargetFrom(BattleUnit attacker, BattleField field, GridPosition from, GridPosition targetPosition, out BattleUnit target)
    {
        target = null;
        if (!traitTable.TryGetTraits(attacker.Data.UnitTypeId, out UnitTraits traits))
        {
            return false;
        }

        if (!traits.CanAttackFrom(from.Line) || !BattleGrid.IsInside(targetPosition))
        {
            return false;
        }

        BattleGrid targetGrid = field.GetOpponentGrid(attacker.Team);
        target = targetGrid.GetUnit(targetPosition);
        if (target == null)
        {
            return false;
        }

        if (traits.IgnoresFrontUnit)
        {
            return true;
        }

        BattleUnit frontUnit = targetGrid.GetUnit(new GridPosition(GridLine.Front, targetPosition.Lane));
        if (frontUnit != null)
        {
            target = frontUnit;
        }

        return true;
    }

    // results 뒤에 더한다: 피해 한 줄, 맞은 유닛이 살아 있고 반격 자세면 반격 한 줄(Target = 공격한 유닛).
    // 쓰러짐 처리는 BattleFlow가 한다.
    public void Attack(BattleUnit attacker, BattleUnit target, List<AttackResult> results)
    {
        bool isCritical = DamageCalculator.RollCritical(attacker);
        int damage = DamageCalculator.Calculate(attacker, target, isCritical, settings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, isCritical));

        bool canCounter = !target.IsDead && target.IsInCounterStance;
        if (!canCounter)
        {
            return;
        }

        int counterDamage = DamageCalculator.CalculateCounter(damage, target.CounterPercent, target.Team, settings);
        attacker.TakeDamage(counterDamage);
        results.Add(AttackResult.Countered(attacker, counterDamage));
    }

    public bool CanAttackFrom(BattleUnit unit, GridPosition position)
    {
        if (unit == null || !traitTable.TryGetTraits(unit.Data.UnitTypeId, out UnitTraits traits))
        {
            return false;
        }

        return traits.CanAttackFrom(position.Line);
    }
}
