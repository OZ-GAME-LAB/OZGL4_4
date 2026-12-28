using System.Collections.Generic;
using UnityEngine;

public class CounterStanceStatus : StatusEffect
{
    public override void OnHitByAttack(in StatusInstance status, BattleUnit owner, BattleUnit attacker, int damage, DamageSettings settings, List<AttackResult> results)
    {
        int counterDamage = DamageCalculator.CalculateCounter(owner, attacker, damage, status.Power, settings);
        attacker.TakeDamage(counterDamage);
        results.Add(AttackResult.Countered(attacker, counterDamage));
    }
}
