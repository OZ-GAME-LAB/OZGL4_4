using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FrostPrisonSkill", menuName = "Battle/Skills/Frost Prison")]
public class FrostPrison : BattleSkill
{
    [Tooltip("단위: %. 피해 = 마법 공격력 × (이 값 + 스킬 위력) ÷ 100, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float basePower = 60f;
    [Tooltip("걸 빙결 상태 (SOs/Battle/Status)")]
    [SerializeField] private FrozenStatus frozenStatus;

    public override bool UsesMagicAttack { get { return true; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewSkill(caster, basePower), frozenStatus.GuardRounds);
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    // 비전 폭발처럼 앞에 유닛이 있어도 뒤 유닛을 겨눌 수 있다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && targetGrid.GetUnit(center) != null;
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        if (frozenStatus == null)
        {
            Debug.LogError($"빙결 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        BattleUnit target = targetGrid.GetUnit(center);
        int damage = DamageCalculator.CalculateSkill(caster, target, basePower, damageSettings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, false));

        if (!target.IsDead && frozenStatus.TryFreeze(target))
        {
            results.Add(AttackResult.StatusApplied(target, frozenStatus));
        }
    }
}
