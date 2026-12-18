using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    [CreateAssetMenu(fileName = "QuestRewardEffect", menuName = "Game Data/Relics/Effects/Quest Reward")]
    public sealed class QuestRewardEffectSO : RelicEffectSO
    {
        [SerializeField, Min(0)] private int goldGainBonusPercent;
        [SerializeField, Min(0)] private int aceConversionLimit;
        [SerializeField, Min(0)] private int aceSummonBonusPercent;
        [SerializeField, Min(0)] private int roundEndGoldPercent;
        [Tooltip("아군이 입히는 피해를 1% 높이는 데 필요한 보유 골드. 0이면 효과가 없다.")]
        [SerializeField, Min(0)] private int goldPerDamageBonusPercent;

        public int GoldGainBonusPercent => goldGainBonusPercent;
        public int AceConversionLimit => aceConversionLimit;
        public int AceSummonBonusPercent => aceSummonBonusPercent;
        public int RoundEndGoldPercent => roundEndGoldPercent;
        public int GoldPerDamageBonusPercent => goldPerDamageBonusPercent;
    }
}
