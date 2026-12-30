using UnityEngine;

public static class DamageCalculator
{
    private const float RoundingTolerance = 0.001f; // 38이 38.000001로 계산되어 39로 올림되는 것을 막음

    public static bool RollCritical(BattleUnit attacker)
    {
        // Random.value는 1.0도 나오므로 쓰지 않는다. 0.01% 단위로 굴려서 0%는 절대 안 터지고 100%는 늘 터진다.
        return Random.Range(0, 10000) < Mathf.RoundToInt(attacker.CritChance * 100f);
    }

    public static int Calculate(BattleUnit attacker, BattleUnit target, bool isCritical, DamageSettings settings)
    {
        float damage = attacker.Attack;

        if (isCritical)
        {
            damage *= attacker.Data.CritDamage / 100f;
        }

        return ApplyDefense(damage, attacker, target, settings);
    }

    // 설명에 보여 줄 피해. 맞는 쪽 방어력과 치명타는 빼고 계산한다.
    public static int PreviewAttack(BattleUnit attacker)
    {
        return RoundForPlayer(attacker.Attack * attacker.DamageDealtMultiplier, attacker.Team);
    }

    public static int PreviewSkill(BattleUnit caster, float basePower, MainStatScaling scaling)
    {
        return RoundForPlayer(GetSkillDamage(caster, basePower, scaling) * caster.DamageDealtMultiplier, caster.Team);
    }

    public static int PreviewPhysicalSkill(BattleUnit caster, float power, MainStatScaling scaling, float bonusPercent)
    {
        return RoundForPlayer(GetPhysicalSkillDamage(caster, power, scaling, bonusPercent) * caster.DamageDealtMultiplier, caster.Team);
    }

    // 스킬 피해: 마법 공격력 × (스킬 기본 위력 + 시전자 스킬 위력)% + 주스탯 추가 피해, 그 뒤 방어를 적용한다. 치명타는 없다.
    public static int CalculateSkill(BattleUnit caster, BattleUnit target, float basePower, MainStatScaling scaling, DamageSettings settings)
    {
        return ApplyDefense(GetSkillDamage(caster, basePower, scaling), caster, target, settings);
    }

    // 물리 스킬 피해: (공격력 × 위력% + 주스탯 추가 피해) × (100 + bonusPercent)%, 그 뒤 방어를 적용한다.
    public static int CalculatePhysicalSkill(BattleUnit caster, BattleUnit target, float power, MainStatScaling scaling,
        float bonusPercent, DamageSettings settings)
    {
        return ApplyDefense(GetPhysicalSkillDamage(caster, power, scaling, bonusPercent), caster, target, settings);
    }

    // 무조건 치명타인 물리 스킬에 넘기는 bonusPercent. 치명타 피해 150%면 50
    public static float GetCriticalBonusPercent(BattleUnit caster)
    {
        return caster.Data.CritDamage - 100f;
    }

    // 반격 피해: 이번에 받은 피해 × 반격 세기%. 방어는 보지 않는다.
    public static int CalculateCounter(BattleUnit owner, BattleUnit attacker, int receivedDamage, float counterPercent, DamageSettings settings)
    {
        float damage = receivedDamage * counterPercent / 100f;
        return Finish(damage, owner, attacker, settings);
    }

    private static float GetSkillDamage(BattleUnit caster, float basePower, MainStatScaling scaling)
    {
        return caster.MagicAttack * (basePower + caster.Data.SkillPower) / 100f + scaling.GetDamage(caster.Data.MainStats);
    }

    private static float GetPhysicalSkillDamage(BattleUnit caster, float power, MainStatScaling scaling, float bonusPercent)
    {
        float damage = caster.Attack * power / 100f + scaling.GetDamage(caster.Data.MainStats);
        return damage * (100f + bonusPercent) / 100f;
    }

    private static int ApplyDefense(float damage, BattleUnit attacker, BattleUnit target, DamageSettings settings)
    {
        float defenseConstant = settings.DefenseConstant;
        damage *= defenseConstant / (defenseConstant + target.Defense);
        return Finish(damage, attacker, target, settings);
    }

    // 모든 피해가 마지막에 거친다: 주고받는 피해 배율을 곱한 뒤 한 번만 반올림한다.
    private static int Finish(float damage, BattleUnit attacker, BattleUnit target, DamageSettings settings)
    {
        damage *= attacker.DamageDealtMultiplier * target.DamageTakenMultiplier;
        return Mathf.Max(RoundForPlayer(damage, attacker.Team), settings.MinDamage);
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
