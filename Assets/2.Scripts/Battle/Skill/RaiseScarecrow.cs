using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RaiseScarecrowSkill", menuName = "Battle/Skills/Raise Scarecrow")]
public class RaiseScarecrow : BattleSkill
{
    [Tooltip("단위: %. 허수아비 체력 = 시전자 최대 체력 × 이 값 ÷ 100. 방어력은 시전자와 같다")]
    [Min(1)]
    [SerializeField] private float healthPercent = 40f;
    [Tooltip("허수아비의 이름과 몸이 적힌 직업 표(UnitTraitTable)의 ID")]
    [SerializeField] private string scarecrowTypeId = "scarecrow";
    [Tooltip("전투 기록에 보일 이름")]
    [SerializeField] private string scarecrowName = "허수아비";

    public override SkillTargetSide TargetSide { get { return SkillTargetSide.OwnCell; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, GetHealth(caster));
    }

    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        return GetSingleCell(center, cells);
    }

    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center) && center.Line == GridLine.Front && targetGrid.GetUnit(center) == null;
    }

    // 시전자마다 하나만 세운다. 다시 쓰면 먼저 세운 것을 치운다.
    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        BattleUnit previous = FindScarecrow(caster, targetGrid);
        if (previous != null)
        {
            previous.Dismiss();
            results.Add(AttackResult.Dismissed(previous));
        }

        CombatStats stats = new CombatStats(GetHealth(caster), 0, caster.Data.Defense, 0, 0f, 0f, 0, 0, 0f);
        BattleUnitData data = new BattleUnitData($"{caster.Id}-{scarecrowTypeId}", scarecrowTypeId, scarecrowName, stats, skill: null);
        BattleUnit scarecrow = new BattleUnit(data, caster);
        if (targetGrid.Place(scarecrow, center))
        {
            results.Add(AttackResult.Summoned(scarecrow));
        }
    }

    private int GetHealth(BattleUnit caster)
    {
        return Mathf.Max(Mathf.RoundToInt(caster.Data.MaxHealth * healthPercent / 100f), 1);
    }

    private static BattleUnit FindScarecrow(BattleUnit caster, BattleGrid grid)
    {
        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                BattleUnit unit = grid.GetUnit(new GridPosition((GridLine)line, lane));
                if (unit != null && unit.Summoner == caster)
                {
                    return unit;
                }
            }
        }

        return null;
    }
}
