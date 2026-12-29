using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "VitalStrikeSkill", menuName = "Battle/Skills/Vital Strike")]
public class VitalStrike : BattleSkill
{
    [Tooltip("단위: %. 피해 = 공격력 × 이 값 ÷ 100 × 치명타 피해, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float power = 100f;

    public override string GetDescription(BattleUnit caster)
    {
        float criticalPower = DamageCalculator.GetCriticalPower(caster, power);
        return string.Format(Description, DamageCalculator.PreviewPhysicalSkill(caster, criticalPower));
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    // 도적의 일반 공격처럼 앞 유닛에 막히지 않는다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && targetGrid.GetUnit(center) != null;
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        BattleUnit target = targetGrid.GetUnit(center);
        float criticalPower = DamageCalculator.GetCriticalPower(caster, power);
        int damage = DamageCalculator.CalculatePhysicalSkill(caster, target, criticalPower, damageSettings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, true));
    }
}
