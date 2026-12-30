using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    public enum QuestRelicGoal
    {
        RoundVictory = 0,
        BlackjackVictory = 1
    }

    [CreateAssetMenu(fileName = "QuestRelicEffect", menuName = "Game Data/Relics/Effects/Quest")]
    public sealed class QuestRelicEffectSO : RelicEffectSO
    {
        [SerializeField] private QuestRelicGoal goal;
        [Tooltip("블랙잭 승리 퀘스트에서 집계할 승리 유형. None이면 모든 승리를 집계한다.")]
        [SerializeField] private BlackjackWinType requiredWinType;
        [SerializeField, Min(1)] private int requiredWins = 3;
        [SerializeField] private bool destroyOnLoss;
        [SerializeField] private bool blocksShop;
        [SerializeField, Min(0)] private int allyDamageTakenBonusPercent;
        [SerializeField] private RelicDataSO rewardRelic;

        public QuestRelicGoal Goal => goal;
        public BlackjackWinType RequiredWinType => requiredWinType;
        public int RequiredWins => requiredWins;
        public bool DestroyOnLoss => destroyOnLoss;
        public bool BlocksShop => blocksShop;
        public int AllyDamageTakenBonusPercent => allyDamageTakenBonusPercent;
        public RelicDataSO RewardRelic => rewardRelic;
    }
}
