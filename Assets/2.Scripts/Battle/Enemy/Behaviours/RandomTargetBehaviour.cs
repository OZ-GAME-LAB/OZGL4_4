using UnityEngine;

[CreateAssetMenu(fileName = "RandomTargetBehaviour", menuName = "Battle/Enemy AI/Random Target")]
public class RandomTargetBehaviour : EnemyBehaviour
{
    public override EnemyAction ChooseAction(IBattleQuery battle)
    {
        if (EnemyTargeting.TryPickRandom(battle, out GridPosition target))
        {
            return EnemyAction.Attack(target);
        }

        return EnemyAction.Pass();
    }
}
