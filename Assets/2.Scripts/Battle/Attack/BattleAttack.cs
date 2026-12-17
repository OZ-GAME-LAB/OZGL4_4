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

    public AttackResult Attack(BattleUnit attacker, BattleUnit target)
    {
        bool isCritical = DamageCalculator.RollCritical(attacker);
        int damage = DamageCalculator.Calculate(attacker, target, isCritical, settings);
        target.TakeDamage(damage);
        return new AttackResult(target, damage, isCritical);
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

public readonly struct AttackResult
{
    private readonly BattleUnit target;
    private readonly int damage;
    private readonly bool isCritical;

    public AttackResult(BattleUnit target, int damage, bool isCritical)
    {
        this.target = target;
        this.damage = damage;
        this.isCritical = isCritical;
    }

    public BattleUnit Target { get { return target; } }
    public int Damage { get { return damage; } }
    public bool IsCritical { get { return isCritical; } }
}
