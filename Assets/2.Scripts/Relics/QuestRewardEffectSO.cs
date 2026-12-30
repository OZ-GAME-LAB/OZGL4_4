using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    [CreateAssetMenu(fileName = "QuestRewardEffect", menuName = "Game Data/Relics/Effects/Quest Reward")]
    public sealed class QuestRewardEffectSO : RelicEffectSO
    {
        [SerializeField, Min(0)] private int goldGainBonusPercent;
        [SerializeField, Min(0)] private int aceConversionLimit;
        [SerializeField, Min(0)] private int aceSummonBonusPercent;
        [Tooltip("파이브 카드 찰리 승리 시 이번 소환에만 카드 값을 뒤집는다. 두 종류의 에이스는 모두 11로 소환한다.")]
        [SerializeField] private bool reverseCharlieSummonValue;
        [SerializeField, Min(0)] private int roundEndGoldPercent;
        [Tooltip("아군이 입히는 피해를 1% 높이는 데 필요한 보유 골드. 0이면 효과가 없다.")]
        [SerializeField, Min(0)] private int goldPerDamageBonusPercent;

        public int GoldGainBonusPercent => goldGainBonusPercent;
        public int AceConversionLimit => aceConversionLimit;
        public int AceSummonBonusPercent => aceSummonBonusPercent;
        public bool ReverseCharlieSummonValue => reverseCharlieSummonValue;
        public int RoundEndGoldPercent => roundEndGoldPercent;
        public int GoldPerDamageBonusPercent => goldPerDamageBonusPercent;
    }
}
