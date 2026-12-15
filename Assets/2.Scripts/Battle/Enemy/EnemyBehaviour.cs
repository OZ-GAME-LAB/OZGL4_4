using UnityEngine;

public abstract class EnemyBehaviour : ScriptableObject
{
    public abstract EnemyAction ChooseAction(IBattleQuery battle);
}
