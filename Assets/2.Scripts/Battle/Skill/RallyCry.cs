using System.Collections.Generic;
using UnityEngine;

// 호령: 우리 판에 있는 동료 모두(자기 포함)에게 쉴드를 준다. 쓰러진 유닛은 판에서 이미 빠져 있다.
// 맞으면 기본 쉴드부터 깎인다(BattleUnit.TakeDamage).
[CreateAssetMenu(fileName = "RallyCrySkill", menuName = "Battle/Skills/Rally Cry")]
public class RallyCry : BattleSkill
{
    [Tooltip("동료마다 주는 쉴드")]
    [Min(1)]
    [SerializeField] private int shieldAmount = 15;

    [Tooltip("쓴 라운드를 포함해 몇 라운드 동안 남는지")]
    [Min(1)]
    [SerializeField] private int shieldRounds = 2;

    [Tooltip("걸 받은 쉴드 상태 (SOs/Battle/Status)")]
    [SerializeField] private BonusShieldStatus shieldStatus;

    public override SkillTargetSide TargetSide { get { return SkillTargetSide.Own; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, shieldAmount, shieldRounds);
    }

    // 우리 판 전부. 가운데 칸과 상관없다.
    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        int count = 0;
        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                cells[count++] = new GridPosition((GridLine)line, lane);
            }
        }

        return count;
    }

    // 가운데가 자기 칸인지는 BattleSkillCaster가 본다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center);
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        if (shieldStatus == null)
        {
            Debug.LogError($"받은 쉴드 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        GridPosition[] area = AreaBuffer;
        int areaCount = GetArea(center, area);
        for (int i = 0; i < areaCount; i++)
        {
            BattleUnit target = targetGrid.GetUnit(area[i]);
            if (target == null)
            {
                continue;
            }

            target.AddStatus(shieldStatus, shieldAmount, shieldRounds);
            results.Add(AttackResult.ShieldGained(target, shieldAmount, shieldStatus));
        }
    }
}
