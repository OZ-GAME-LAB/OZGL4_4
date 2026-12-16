using UnityEngine;

public static class DamageCalculator
{
    private const float RoundingTolerance = 0.001f; // 38이 38.000001로 계산되어 39로 올림되는 것을 막음

    public static bool RollCritical(BattleUnit attacker)
    {
        return Random.value * 100f < attacker.Data.CritChance;
    }

    public static int Calculate(BattleUnit attacker, BattleUnit target, bool isCritical, DamageSettings settings)
    {
        float damage = attacker.Data.Attack;

        if (isCritical)
        {
            damage *= attacker.Data.CritDamage / 100f;
        }

        return ApplyDefense(damage, attacker.Team, target, settings);
    }

    // 스킬 피해: 마법 공격력 × (스킬 기본 위력 + 시전자 스킬 위력)% 뒤 방어를 적용한다. 치명타는 없다.
    public static int CalculateSkill(BattleUnit caster, BattleUnit target, float basePower, DamageSettings settings)
    {
        float damage = caster.Data.MagicAttack * (basePower + caster.Data.SkillPower) / 100f;
        return ApplyDefense(damage, caster.Team, target, settings);
    }

    private static int ApplyDefense(float damage, BattleTeam attackerTeam, BattleUnit target, DamageSettings settings)
    {
        float defenseConstant = settings.DefenseConstant;
        damage *= defenseConstant / (defenseConstant + target.Data.Defense);

        return Mathf.Max(RoundForPlayer(damage, attackerTeam), settings.MinDamage);
    }

    private static int RoundForPlayer(float damage, BattleTeam attackerTeam)
    {
        if (attackerTeam == BattleTeam.Ally)
        {
            return Mathf.CeilToInt(damage - RoundingTolerance);
        }

        return Mathf.FloorToInt(damage + RoundingTolerance);
    }
}
