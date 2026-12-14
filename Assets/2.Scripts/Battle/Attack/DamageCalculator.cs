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

        float defenseConstant = settings.DefenseConstant;
        damage *= defenseConstant / (defenseConstant + target.Data.Defense);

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
