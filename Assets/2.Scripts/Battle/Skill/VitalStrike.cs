using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "VitalStrikeSkill", menuName = "Battle/Skills/Vital Strike")]
public class VitalStrike : DamageSkill
{
    [Tooltip("단위: %. 피해 = (공격력 × 이 값 ÷ 100 + 주스탯 추가 피해) × 치명타 피해, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float power = 100f;

    public override string GetDescription(BattleUnit caster)
    {
        float criticalBonus = DamageCalculator.GetCriticalBonusPercent(caster);
        return string.Format(Description, DamageCalculator.PreviewPhysicalSkill(caster, power, StatScaling, criticalBonus));
    }

    public override int GetDamage(BattleUnit caster, BattleUnit target, DamageSettings damageSettings)
    {
        float criticalBonus = DamageCalculator.GetCriticalBonusPercent(caster);
        return DamageCalculator.CalculatePhysicalSkill(caster, target, power, StatScaling, criticalBonus, damageSettings);
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        Hit(caster, targetGrid.GetUnit(center), true, damageSettings, results);
    }
}
