using UnityEngine;

public static class CombatValueCalculator
{
    public static bool TryCalculate(OwnedUnit unit, CombatValueTable table, string displayName, BattleSkill skill, out BattleUnitData data)
    {
        if (!table.TryGetBaseValues(unit.UnitTypeId, out UnitTypeBaseValues baseValues))
        {
            data = default;
            return false;
        }

        float strength = unit.Strength;
        float agility = unit.Agility;
        float intelligence = unit.Intelligence;
        float luck = unit.Luck;

        int maxHealth = Round(baseValues.Health + strength * table.HealthPerStrength);
        int attack = Round(baseValues.Attack + strength * table.AttackPerStrength + agility * table.AttackPerAgility + luck * table.AttackPerLuck);
        int defense = Round(strength * table.DefensePerStrength);
        int speed = Round(baseValues.Speed + agility * table.SpeedPerAgility + intelligence * table.SpeedPerIntelligence + luck * table.SpeedPerLuck);
        int shield = Round(baseValues.Shield + strength * baseValues.ShieldPerStrength + agility * baseValues.ShieldPerAgility);

        float critChance = Mathf.Min(agility * table.CritChancePerAgility, table.MaxCritChance);
        float critDamage = table.BaseCritDamage + luck * table.CritDamagePerLuck;

        int magicAttack = Round(intelligence * table.MagicAttackPerIntelligence);
        float skillPower = intelligence * table.SkillPowerPerIntelligence;

        data = new BattleUnitData(
            id: unit.InstanceId.ToString(),
            unitTypeId: unit.UnitTypeId,
            displayName: displayName,
            maxHealth: maxHealth,
            attack: attack,
            defense: defense,
            speed: speed,
            critChance: critChance,
            critDamage: critDamage,
            magicAttack: magicAttack,
            skillPower: skillPower,
            shield: shield,
            skill: skill);
        return true;
    }

    private static int Round(float value)
    {
        return Mathf.FloorToInt(value + 0.5f);
    }
}
