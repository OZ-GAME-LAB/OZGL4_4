using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ArcaneBurstSkill", menuName = "Battle/Skills/Arcane Burst")]
public class ArcaneBurst : BattleSkill
{
    [Tooltip("단위: %. 맞는 칸마다 피해 = 마법 공격력 × (이 값 + 스킬 위력) ÷ 100, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float basePower = 100f;

    public override bool UsesMagicAttack { get { return true; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewSkill(caster, basePower));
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

    // 가운데 칸에는 유닛이 있어야 한다. 나머지 칸은 비어 있어도 된다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && targetGrid.GetUnit(center) != null;
    }

    // 범위 공격이라 앞 유닛이 대신 맞는 규칙을 쓰지 않는다.
    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        GridPosition[] area = AreaBuffer;
        int areaCount = GetArea(center, area);
        for (int i = 0; i < areaCount; i++)
        {
            BattleUnit target = targetGrid.GetUnit(area[i]);
            if (target == null)
            {
                continue;
            }

            int damage = DamageCalculator.CalculateSkill(caster, target, basePower, damageSettings);
            target.TakeDamage(damage);
            results.Add(new AttackResult(target, damage, false));
        }
    }
}
