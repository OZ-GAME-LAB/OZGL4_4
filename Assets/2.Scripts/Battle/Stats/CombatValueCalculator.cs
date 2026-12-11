using UnityEngine;

/// <summary>
/// 코어 유닛의 주스탯을 설정표에 따라 전투 수치로 변환
/// </summary>
public static class CombatValueCalculator
{
    public static bool TryCalculate(OwnedUnit unit, CombatValueTable table, out BattleUnitData data)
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

        // 체력, 공격력, 방어력, 속도는 정수로 사용
        int maxHealth = Round(baseValues.Health + strength * table.HealthPerStrength);
        int attack = Round(baseValues.Attack + strength * table.AttackPerStrength + agility * table.AttackPerAgility + luck * table.AttackPerLuck);
        int defense = Round(strength * table.DefensePerStrength);
        int speed = Round(baseValues.Speed + agility * table.SpeedPerAgility + intelligence * table.SpeedPerIntelligence + luck * table.SpeedPerLuck);

        // 최댓값을 넘는 치명타 확률은 버림
        float critChance = Mathf.Min(agility * table.CritChancePerAgility, table.MaxCritChance);
        float critDamage = table.BaseCritDamage + luck * table.CritDamagePerLuck;

        int magicAttack = Round(intelligence * table.MagicAttackPerIntelligence);
        float skillPower = intelligence * table.SkillPowerPerIntelligence;

        data = new BattleUnitData(
            id: unit.InstanceId.ToString(),
            unitTypeId: unit.UnitTypeId,
            maxHealth: maxHealth,
            attack: attack,
            defense: defense,
            speed: speed,
            critChance: critChance,
            critDamage: critDamage,
            magicAttack: magicAttack,
            skillPower: skillPower);
        return true;
    }

    private static int Round(float value)
    {
        return Mathf.FloorToInt(value + 0.5f);
    }
}
