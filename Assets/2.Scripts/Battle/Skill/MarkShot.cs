using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MarkShotSkill", menuName = "Battle/Skills/Mark Shot")]
public class MarkShot : BattleSkill
{
    [Tooltip("단위: %. 피해 = 공격력 × 이 값 ÷ 100, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float power = 100f;

    [Header("표식")]
    [Tooltip("단위: %. 표식이 있는 동안 받는 피해가 이만큼 늘어난다")]
    [Min(1)]
    [SerializeField] private int damageTakenPercent = 30;
    [Tooltip("쓴 라운드를 포함해 몇 라운드 동안 남는지")]
    [Min(1)]
    [SerializeField] private int markRounds = 2;
    [Tooltip("걸 표식 상태 (SOs/Battle/Status)")]
    [SerializeField] private MarkedStatus markedStatus;

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewPhysicalSkill(caster, power), damageTakenPercent, markRounds);
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    // 궁수의 일반 공격처럼 앞에 유닛이 있으면 뒤 유닛은 겨눌 수 없다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        if (!BattleGrid.IsInside(center) || targetGrid.GetUnit(center) == null)
        {
            return false;
        }

        return center.Line == GridLine.Front || targetGrid.GetUnit(new GridPosition(GridLine.Front, center.Lane)) == null;
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        if (markedStatus == null)
        {
            Debug.LogError($"표식 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        BattleUnit target = targetGrid.GetUnit(center);
        int damage = DamageCalculator.CalculatePhysicalSkill(caster, target, power, damageSettings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, false));

        if (!target.IsDead)
        {
            target.AddStatus(markedStatus, damageTakenPercent, markRounds);
            results.Add(AttackResult.StatusApplied(target, markedStatus));
        }
    }
}
