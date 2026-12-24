using System.Collections.Generic;
using UnityEngine;

public class EnemyTurnPlayer : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private BattleFieldView fieldView;
    [Tooltip("앞 연출이 끝난 뒤 적이 움직일 때까지(초)")]
    [Min(0f)]
    [SerializeField] private float delay = 0.3f;

    private readonly List<AttackResult> results = new List<AttackResult>(BattleSkill.MaxAreaSize);
    private float secondsLeft;

    private void Awake()
    {
        if (battle == null || fieldView == null)
        {
            Debug.LogError("BattleManager나 전장 화면이 빠져 있어 적 차례를 진행할 수 없음", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (!battle.IsEnemyTurn || fieldView.IsBusy)
        {
            secondsLeft = delay;
            return;
        }

        secondsLeft -= Time.deltaTime;
        if (secondsLeft <= 0f)
        {
            secondsLeft = delay;
            battle.PlayEnemyTurn(out _, results);
        }
    }
}
