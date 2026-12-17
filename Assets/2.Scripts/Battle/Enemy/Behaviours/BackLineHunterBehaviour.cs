using UnityEngine;

// 앞 유닛이 대신 맞는 규칙을 무시하는 직업(도적)이어야 후열을 직접 칠 수 있다.
[CreateAssetMenu(fileName = "BackLineHunterBehaviour", menuName = "Battle/Enemy AI/Back Line Hunter")]
public class BackLineHunterBehaviour : EnemyBehaviour
{
    public override EnemyAction ChooseAction(IBattleQuery battle)
    {
        if (EnemyTargeting.TryPickLowestHealth(battle, true, out GridPosition backTarget))
        {
            return EnemyAction.Attack(backTarget);
        }

        if (EnemyTargeting.TryPickLowestHealth(battle, false, out GridPosition anyTarget))
        {
            return EnemyAction.Attack(anyTarget);
        }

        return EnemyAction.Pass();
    }
}
