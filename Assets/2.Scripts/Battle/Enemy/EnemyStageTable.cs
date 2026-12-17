using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyStageTable", menuName = "Battle/Enemy Stage Table")]
public class EnemyStageTable : ScriptableObject
{
    [SerializeField] private EnemyStage[] stages = new EnemyStage[0];

    public bool HasStage(int stageNumber)
    {
        return stageNumber >= 1 && stageNumber <= stages.Length;
    }

    public bool TryGetStage(int stageNumber, out EnemyStage stage)
    {
        if (!HasStage(stageNumber))
        {
            Debug.LogError($"적 계획표에 없는 스테이지: {stageNumber} (1~{stages.Length})", this);
            stage = default;
            return false;
        }

        stage = stages[stageNumber - 1];
        return true;
    }
}

[Serializable]
public struct EnemyStage
{
    [SerializeField] private EnemySlot[] slots;

    public readonly IReadOnlyList<EnemySlot> Slots { get { return slots; } }
}

[Serializable]
public struct EnemySlot
{
    [SerializeField] private EnemyDefinition enemy;
    [SerializeField] private GridLine line;
    [Tooltip("0 위, 1 중간, 2 아래")]
    [SerializeField] private int lane;

    public readonly EnemyDefinition Enemy { get { return enemy; } }
    public readonly GridPosition Position { get { return new GridPosition(line, lane); } }
}
