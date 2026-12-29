using System.Collections.Generic;
using UnityEngine;

// 방패 부수기: 한 명을 때리고 방어력을 낮춘다. 때리기 직전에 쉴드가 남아 있으면 더 아프다.
[CreateAssetMenu(fileName = "ShieldBreakerSkill", menuName = "Battle/Skills/Shield Breaker")]
public class ShieldBreaker : BattleSkill
{
    [Tooltip("단위: %. 피해 = 공격력 × 이 값 ÷ 100, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float power = 100f;
    [Tooltip("단위: %. 쉴드가 남은 대상이면 피해를 이만큼 늘린다. 50이면 1.5배")]
    [Min(0)]
    [SerializeField] private float shieldBonusPercent = 50f;

    [Header("방어력 감소")]
    [Tooltip("대상의 방어력에서 이 수치를 그대로 뺀다. 0보다 낮아지지는 않는다")]
    [Min(1)]
    [SerializeField] private int defenseDownAmount = 10;
    [Tooltip("쓴 라운드를 포함해 몇 라운드 동안 남는지")]
    [Min(1)]
    [SerializeField] private int defenseDownRounds = 3;
    [Tooltip("걸 방어력 감소 상태 (SOs/Battle/Status)")]
    [SerializeField] private StatChangeStatus defenseDownStatus;

    public override string GetDescription(BattleUnit caster)
    {
        int damage = DamageCalculator.PreviewPhysicalSkill(caster, power);
        return string.Format(Description, damage, shieldBonusPercent, defenseDownAmount, defenseDownRounds);
    }

    public override bool HasBonusAgainst(BattleUnit target)
    {
        return target.Shield > 0;
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        cells[0] = center;
        return 1;
    }

    // 앞에 유닛이 있으면 뒤 유닛은 겨눌 수 없다.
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
        if (defenseDownStatus == null)
        {
            Debug.LogError($"방어력 감소 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        BattleUnit target = targetGrid.GetUnit(center);
        float usedPower = HasBonusAgainst(target) ? power * (100f + shieldBonusPercent) / 100f : power;
        int damage = DamageCalculator.CalculatePhysicalSkill(caster, target, usedPower, damageSettings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, false));

        if (!target.IsDead)
        {
            target.AddStatus(defenseDownStatus, defenseDownAmount, defenseDownRounds);
            results.Add(AttackResult.StatusApplied(target, defenseDownStatus));
        }
    }
}
