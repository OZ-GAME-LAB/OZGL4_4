using System;
using UnityEngine;

public static class CombatValueCalculator
{
    public static bool TryCalculate(OwnedUnit unit, CombatValueTable table, string displayName, BattleSkill skill, out BattleUnitData data)
    {
        return TryCalculate(unit, table, displayName, skill, Array.Empty<BattleSkill>(), out data);
    }

    public static bool TryCalculate(OwnedUnit unit, CombatValueTable table, string displayName, BattleSkill skill, BattleSkill[] extraSkills, out BattleUnitData data)
    {
        if (!TryCalculateParts(unit, table, out CombatStatParts parts))
        {
            data = default;
            return false;
        }

        CombatStats stats = new CombatStats(
            maxHealth: parts.MaxHealth.Total,
            attack: parts.Attack.Total,
            defense: parts.Defense.Total,
            speed: parts.Speed.Total,
            critChance: parts.CritChance,
            critDamage: table.BaseCritDamage + parts.CritDamageBonus,
            shield: parts.Shield.Total,
            magicAttack: parts.MagicAttack.Total,
            skillPower: parts.SkillPower);
        MainStats mainStats = new MainStats(unit.Strength, unit.Agility, unit.Intelligence, unit.Luck);
        data = new BattleUnitData(unit.InstanceId.ToString(), unit.UnitTypeId, displayName, stats, mainStats, skill, extraSkills);
        return true;
    }

    public static bool TryCalculateParts(OwnedUnit unit, CombatValueTable table, out CombatStatParts parts)
    {
        if (!table.TryGetBaseValues(unit.UnitTypeId, out UnitTypeBaseValues baseValues))
        {
            parts = default;
            return false;
        }

        float strength = unit.Strength;
        float agility = unit.Agility;
        float intelligence = unit.Intelligence;
        float luck = unit.Luck;

        StatParts maxHealth = new StatParts(baseValues.Health, strength: strength * table.HealthPerStrength);

        StatParts attack = new StatParts(baseValues.Attack,
            strength: strength * table.AttackPerStrength,
            agility: agility * table.AttackPerAgility,
            luck: luck * table.AttackPerLuck);

        StatParts defense = new StatParts(0f, strength: strength * table.DefensePerStrength);

        StatParts speed = new StatParts(baseValues.Speed,
            agility: agility * table.SpeedPerAgility,
            intelligence: intelligence * table.SpeedPerIntelligence,
            luck: luck * table.SpeedPerLuck);

        StatParts shield = new StatParts(baseValues.Shield,
            strength: strength * baseValues.ShieldPerStrength,
            agility: agility * baseValues.ShieldPerAgility);

        StatParts magicAttack = new StatParts(0f, intelligence: intelligence * table.MagicAttackPerIntelligence);

        float critChance = Mathf.Min(agility * table.CritChancePerAgility, table.MaxCritChance);

        float critDamageBonus = luck * table.CritDamagePerLuck;

        float skillPower = intelligence * table.SkillPowerPerIntelligence;

        parts = new CombatStatParts(maxHealth, attack, defense, speed, shield,
            critChance, critDamageBonus, magicAttack, skillPower);
        return true;
    }
}
