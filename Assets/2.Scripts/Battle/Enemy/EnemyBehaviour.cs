using UnityEngine;

public abstract class EnemyBehaviour : ScriptableObject
{
    // 이동: 점수 판정 (EnemyMovement)
    // TODO: 행동 고르기도 점수 판정으로 변경 예정
    public virtual bool TryChooseMove(IBattleQuery battle, out GridPosition destination)
    {
        return EnemyMovement.TryPickBestMove(battle, 0, out destination);
    }

    public abstract EnemyAction ChooseAction(IBattleQuery battle);
}
