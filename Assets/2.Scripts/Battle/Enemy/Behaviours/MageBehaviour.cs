using UnityEngine;

[CreateAssetMenu(fileName = "MageBehaviour", menuName = "Battle/Enemy AI/Mage")]
public class MageBehaviour : EnemyBehaviour
{
    public override EnemyAction ChooseAction(IBattleQuery battle)
    {
        if (EnemyTargeting.TryPickBestSkillCenter(battle, out GridPosition center))
        {
            return EnemyAction.Skill(center);
        }

        if (EnemyTargeting.TryPickLowestHealth(battle, false, out GridPosition target))
        {
            return EnemyAction.Attack(target);
        }

        return EnemyAction.Pass();
    }
}
