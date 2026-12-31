using System.Collections.Generic;
using UnityEngine;

public abstract class DamageSkill : BattleSkill
{
    [Header("주스탯 추가 피해 (적은 주스탯이 없어서 0)")]
    [SerializeField] private MainStatScaling statScaling;

    protected MainStatScaling StatScaling { get { return statScaling; } }

    public abstract override int GetDamage(BattleUnit caster, BattleUnit target, DamageSettings damageSettings);

    // 앞에 유닛이 있어도 뒤 유닛을 겨눌 수 있다. 앞이 막는 스킬은 IsReachable로 덮어쓴다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return HasUnit(targetGrid, center);
    }

    protected static bool HasUnit(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && targetGrid.GetUnit(center) != null;
    }

    // 유닛이 있고, 그 앞을 막는 유닛이 없는 칸
    protected static bool IsReachable(BattleGrid targetGrid, GridPosition center)
    {
        if (!HasUnit(targetGrid, center))
        {
            return false;
        }

        return center.Line == GridLine.Front || targetGrid.GetUnit(new GridPosition(GridLine.Front, center.Lane)) == null;
    }

    protected void Hit(BattleUnit caster, BattleUnit target, bool isCritical, DamageSettings damageSettings, List<AttackResult> results)
    {
        int damage = GetDamage(caster, target, damageSettings);
        target.TakeDamage(damage);
        results.Add(new AttackResult(target, damage, isCritical));
    }

    // 범위 안의 유닛을 모두 때린다. 앞 유닛이 대신 맞는 규칙과 반격은 쓰지 않는다.
    protected void HitArea(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        GridPosition[] area = AreaBuffer;
        int areaCount = GetArea(center, area);
        for (int i = 0; i < areaCount; i++)
        {
            BattleUnit target = targetGrid.GetUnit(area[i]);
            if (target != null)
            {
                Hit(caster, target, false, damageSettings, results);
            }
        }
    }
}
