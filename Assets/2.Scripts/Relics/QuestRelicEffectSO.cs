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
        [SerializeField, Min(1)] private int requiredWins = 3;
        [SerializeField] private bool destroyOnLoss;
        [SerializeField] private bool blocksShop;
        [SerializeField, Min(0)] private int allyDamageTakenBonusPercent;
        [SerializeField] private RelicDataSO rewardRelic;

        public QuestRelicGoal Goal => goal;
        public int RequiredWins => requiredWins;
        public bool DestroyOnLoss => destroyOnLoss;
        public bool BlocksShop => blocksShop;
        public int AllyDamageTakenBonusPercent => allyDamageTakenBonusPercent;
        public RelicDataSO RewardRelic => rewardRelic;
    }
}
