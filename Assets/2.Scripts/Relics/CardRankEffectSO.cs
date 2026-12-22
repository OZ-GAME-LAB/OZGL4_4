using System;
using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    public enum CardRankChangeDirection
    {
        Decrease = 0,
        Increase = 1
    }

    [CreateAssetMenu(fileName = "CardRankEffect", menuName = "Game Data/Relics/Effects/Card Rank")]
    public sealed class CardRankEffectSO : RelicEffectSO
    {
        private const int RankChange = 2;

        [SerializeField] private CardRankChangeDirection direction;

        public bool TryGetChangedRank(Rank currentRank, out Rank changedRank)
        {
            changedRank = currentRank;
            if (direction == CardRankChangeDirection.Decrease && currentRank >= Rank.Three && currentRank <= Rank.King)
            {
                // J·Q·K는 블랙잭에서 모두 10으로 계산한다.
                int cardValue = Math.Min((int)currentRank, (int)Rank.Ten);
                changedRank = (Rank)Math.Max((int)Rank.Two, cardValue - RankChange);
                return true;
            }

            if (direction == CardRankChangeDirection.Increase && currentRank >= Rank.Two && currentRank <= Rank.Nine)
            {
                changedRank = (Rank)Math.Min((int)Rank.Ten, (int)currentRank + RankChange);
                return true;
            }

            return false;
        }
    }
}
