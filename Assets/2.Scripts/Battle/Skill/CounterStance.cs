using System.Collections.Generic;
using UnityEngine;

// 반격 자세: 정한 라운드 동안 일반 공격에 맞을 때마다 때린 유닛에게 되받아친다.
[CreateAssetMenu(fileName = "CounterStanceSkill", menuName = "Battle/Skills/Counter Stance")]
public class CounterStance : BattleSkill
{
    [Tooltip("단위: %. 반격 피해 = 이번에 받은 피해 × 이 값 ÷ 100. 방어는 보지 않는다")]
    [Min(1)]
    [SerializeField] private float counterPercent = 30f;
    [Tooltip("쓴 라운드를 포함해 몇 라운드 동안 자세가 남는지. 2면 쓴 라운드와 그다음 라운드. 쿨타임보다 짧게 두면 자세 없는 라운드가 생긴다")]
    [Min(1)]
    [SerializeField] private int durationRounds = 2;
    [Tooltip("걸 반격 자세 상태 (SOs/Battle/Status)")]
    [SerializeField] private CounterStanceStatus stanceStatus;

    public override SkillTargetSide TargetSide { get { return SkillTargetSide.Own; } }

    public override string GetDescription(BattleUnit caster)
    {
        return string.Format(Description, counterPercent, durationRounds);
    }

    // 자기 칸 하나
    public override int GetArea(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        cells[0] = center;
        return 1;
    }

    // 가운데가 자기 칸인지는 BattleSkillCaster가 본다. 적 AI는 옮겨 갈 칸을 미리 묻기도 해서(아직 비어 있음) 판 안인지만 본다.
    public override bool CanTarget(BattleGrid targetGrid, GridPosition center)
    {
        return BattleGrid.IsInside(center);
    }

    public override void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results)
    {
        if (stanceStatus == null)
        {
            Debug.LogError($"반격 자세 상태가 연결되지 않은 스킬: {name}", this);
            return;
        }

        caster.AddStatus(stanceStatus, counterPercent, durationRounds);
        results.Add(AttackResult.StanceTaken(caster, stanceStatus));
    }
}
