using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ArcaneBurstSkill", menuName = "Battle/Skills/Arcane Burst")]
public class ArcaneBurst : DamageSkill
{
    [Tooltip("단위: %. 맞는 칸마다 피해 = 마법 공격력 × (이 값 + 스킬 위력) ÷ 100 + 주스탯 추가 피해, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float basePower = 100f;

    public override bool UsesMagicAttack { get { return true; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewSkill(caster, basePower, StatScaling));
    }

    public override int GetDamage(BattleUnit caster, BattleUnit target, DamageSettings damageSettings)
    {
        return DamageCalculator.CalculateSkill(caster, target, basePower, StatScaling, damageSettings);
    }

    // 가운데 칸, 그 위아래 칸, 같은 높이의 맞은편 열(전열↔후열) 칸
    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        int count = 0;
        cells[count++] = center;

        if (center.Lane > 0)
        {
            cells[count++] = new GridPosition(center.Line, center.Lane - 1);
        }

        if (center.Lane < BattleGrid.LaneCount - 1)
        {
            cells[count++] = new GridPosition(center.Line, center.Lane + 1);
        }

        GridLine otherLine = center.Line == GridLine.Front ? GridLine.Back : GridLine.Front;
        cells[count++] = new GridPosition(otherLine, center.Lane);
        return count;
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        HitArea(caster, targetGrid, center, damageSettings, results);
    }
}
