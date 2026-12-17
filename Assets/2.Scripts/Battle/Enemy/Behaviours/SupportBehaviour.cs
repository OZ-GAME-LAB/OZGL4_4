using UnityEngine;

// 쉴드 스킬(2단계)이 생기기 전까지 공격 대상은 무작위형과 같다.
[CreateAssetMenu(fileName = "SupportBehaviour", menuName = "Battle/Enemy AI/Support")]
public class SupportBehaviour : EnemyBehaviour
{
    private const int GuardScore = 5;

    public override bool TryChooseMove(IBattleQuery battle, out GridPosition destination)
    {
        return EnemyMovement.TryPickBestMove(battle, GuardScore, out destination);
    }

    public override EnemyAction ChooseAction(IBattleQuery battle)
    {
        if (EnemyTargeting.TryPickRandom(battle, out GridPosition target))
        {
            return EnemyAction.Attack(target);
        }

        return EnemyAction.Pass();
    }
}
