using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FrostPrisonSkill", menuName = "Battle/Skills/Frost Prison")]
public class FrostPrison : DamageSkill
{
    [Tooltip("단위: %. 피해 = 마법 공격력 × (이 값 + 스킬 위력) ÷ 100 + 주스탯 추가 피해, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float basePower = 60f;
    [Tooltip("걸 빙결 상태 (SOs/Battle/Status)")]
    [SerializeField] private FrozenStatus frozenStatus;

    public override bool UsesMagicAttack { get { return true; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewSkill(caster, basePower, StatScaling), frozenStatus.GuardRounds);
    }

    public override int GetDamage(BattleUnit caster, BattleUnit target, DamageSettings damageSettings)
    {
        return DamageCalculator.CalculateSkill(caster, target, basePower, StatScaling, damageSettings);
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        if (frozenStatus == null)
        {
            Debug.LogError($"빙결 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        BattleUnit target = targetGrid.GetUnit(center);
        Hit(caster, target, false, damageSettings, results);

        if (!target.IsDead && frozenStatus.TryFreeze(target))
        {
            results.Add(AttackResult.StatusApplied(target, frozenStatus));
        }
    }
}
