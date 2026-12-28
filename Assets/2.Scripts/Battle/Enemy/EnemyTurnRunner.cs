using System.Collections.Generic;
using UnityEngine;

// 적 차례 하나를 진행한다: AI가 고른 이동·행동을 전투 흐름에 실행한다.
// 전투를 시작할 때 BattleManager가 만들고, 전투가 끝나면 버린다.
public class EnemyTurnRunner
{
    private readonly BattleFlow flow;
    private readonly EnemyParty enemies;

    public EnemyTurnRunner(BattleFlow flow, EnemyParty enemies)
    {
        this.flow = flow;
        this.enemies = enemies;
    }

    // 적 차례가 아니면 false. 그 밖엔 늘 차례가 넘어간다.
    // results: 비우고 채움(공격이면 피해 한 줄 + 반격이 있으면 반격 한 줄)
    public bool PlayTurn(out EnemyAction action, List<AttackResult> results)
    {
        action = EnemyAction.Pass();
        results.Clear();
        if (flow.CurrentUnit == null || flow.CurrentUnit.Team != BattleTeam.Enemy)
        {
            Debug.LogError("적 차례가 아닌데 적 행동을 실행하려 함");
            return false;
        }

        if (!enemies.TryGetBehaviour(flow.CurrentUnit, out EnemyBehaviour behaviour))
        {
            flow.EndTurn();
            return true;
        }

        EnemyAction chosen = behaviour.ChooseAction(flow);
        if (chosen.HasMoved)
        {
            if (TryMove(behaviour, chosen.MoveTo, out GridPosition moveFrom))
            {
                chosen = chosen.WithMove(moveFrom, chosen.MoveTo);
            }
            else
            {
                chosen = chosen.WithoutMove();
            }
        }

        // 못 하는 행동이면 에러 남기고 넘김 (차례 멈춤 방지). 이동은 이미 했으므로 결과에 남긴다.
        switch (chosen.Type)
        {
            case EnemyActionType.Attack:
                if (!flow.TryGetAttackTarget(chosen.TargetPosition, out _))
                {
                    Debug.LogError($"{behaviour.name}이(가) 칠 수 없는 칸을 골라 차례를 넘김: {chosen}", behaviour);
                    return PassTurn(chosen, out action);
                }

                flow.AttackWithCurrentUnit(chosen.TargetPosition, results);
                action = chosen;
                return true;

            case EnemyActionType.Skill:
                if (!flow.CanUseSkillAt(chosen.SkillIndex, chosen.TargetPosition))
                {
                    Debug.LogError($"{behaviour.name}이(가) 쓸 수 없는 스킬 칸을 골라 차례를 넘김: {chosen}", behaviour);
                    return PassTurn(chosen, out action);
                }

                flow.UseSkillWithCurrentUnit(chosen.SkillIndex, chosen.TargetPosition, results);
                action = chosen;
                return true;

            default:
                action = chosen;
                flow.EndTurn();
                return true;
        }
    }

    private bool PassTurn(EnemyAction chosen, out EnemyAction action)
    {
        action = chosen.HasMoved ? EnemyAction.Pass().WithMove(chosen.MoveFrom, chosen.MoveTo) : EnemyAction.Pass();
        flow.EndTurn();
        return true;
    }

    private bool TryMove(EnemyBehaviour behaviour, GridPosition to, out GridPosition from)
    {
        from = default;
        if (!flow.CanMoveCurrentUnit(to))
        {
            Debug.LogError($"{behaviour.name}이(가) 갈 수 없는 칸을 골라 이동을 건너뜀: {to}", behaviour);
            return false;
        }

        flow.TryGetPosition(flow.CurrentUnit, out from);
        flow.MoveCurrentUnit(to);
        return true;
    }
}
