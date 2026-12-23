using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CounterStanceStatus", menuName = "Battle/Status/Counter Stance")]
public class CounterStanceStatus : StatusEffect
{
    public override void OnHitByAttack(in StatusInstance status, BattleUnit owner, BattleUnit attacker, int damage, DamageSettings settings, List<AttackResult> results)
    {
        int counterDamage = DamageCalculator.CalculateCounter(damage, status.Power, owner.Team, settings);
        attacker.TakeDamage(counterDamage);
        results.Add(AttackResult.Countered(attacker, counterDamage));
    }
}
