using UnityEngine;

[CreateAssetMenu(fileName = "FinisherBehaviour", menuName = "Battle/Enemy AI/Finisher")]
public class FinisherBehaviour : EnemyBehaviour
{
    public override EnemyAction ChooseAction(IBattleQuery battle)
    {
        if (EnemyTargeting.TryPickLowestHealth(battle, false, out GridPosition target))
        {
            return EnemyAction.Attack(target);
        }

        return EnemyAction.Pass();
    }
}
