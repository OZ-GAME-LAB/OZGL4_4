using System.Collections.Generic;
using UnityEngine;

// 관통 사격: 쏘는 유닛과 같은 행의 전열·후열 칸을 한 번에 맞힌다(공격력 기반 물리 스킬).
// 피해는 DamageCalculator.CalculatePhysicalSkill이 계산한다.
[CreateAssetMenu(fileName = "PiercingShotSkill", menuName = "Battle/Skills/Piercing Shot")]
public class PiercingShot : BattleSkill
{
    [Tooltip("단위: %. 맞는 칸마다 피해 = 공격력 × 이 값 ÷ 100, 그 뒤 방어 적용")]
    [Min(0)]
    [SerializeField] private float power = 60f;

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, DamageCalculator.PreviewPhysicalSkill(caster, power));
    }

    // 가운데 칸과 같은 높이의 맞은편 열(전열↔후열) 칸
    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        GridLine otherLine = center.Line == GridLine.Front ? GridLine.Back : GridLine.Front;
        cells[0] = center;
        cells[1] = new GridPosition(otherLine, center.Lane);
        return 2;
    }

    // 가운데 칸에는 유닛이 있어야 한다. 맞은편 칸은 비어 있어도 된다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && targetGrid.GetUnit(center) != null;
    }

    // 일직선으로 쏘므로 같은 행만 겨눈다.
    public override bool CanAimFrom(GridPosition from, GridPosition center)
    {
        return from.Lane == center.Lane;
    }

    // 범위 공격이라 앞 유닛이 대신 맞는 규칙과 반격을 쓰지 않는다.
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

            int damage = DamageCalculator.CalculatePhysicalSkill(caster, target, power, damageSettings);
            target.TakeDamage(damage);
            results.Add(new AttackResult(target, damage, false));
        }
    }
}
