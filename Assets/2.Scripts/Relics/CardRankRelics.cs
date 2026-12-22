using System;
using System.Collections.Generic;
using System.Linq;

namespace BlackjackRoguelike.Relics
{
    // 숫자 변경은 런 동안 선택된 카드 인스턴스에만 적용한다.
    public sealed class CardRankRelics
    {
        public const int RequiredCardCount = 3;

        private readonly Dictionary<CardInstance, Rank> rankChanges = new();

        public Rank GetEffectiveRank(CardInstance card) =>
            rankChanges.TryGetValue(card, out Rank rank) ? rank : card.Data.Rank;

        public bool TryApply(
            IReadOnlyList<CardInstance> playerDeck,
            IReadOnlyList<CardInstance> selectedCards,
            CardRankEffectSO effect)
        {
            if (playerDeck == null)
                throw new ArgumentNullException(nameof(playerDeck));
            if (effect == null || selectedCards == null || selectedCards.Count != RequiredCardCount)
                return false;

            var changes = new Dictionary<CardInstance, Rank>(RequiredCardCount);
            foreach (CardInstance card in selectedCards)
            {
                if (card?.Data == null
                    || !playerDeck.Any(deckCard => ReferenceEquals(deckCard, card))
                    || !effect.TryGetChangedRank(GetEffectiveRank(card), out Rank newRank)
                    || !changes.TryAdd(card, newRank))
                {
                    return false;
                }
            }

            foreach (var change in changes)
                SetRank(change.Key, change.Value);

            return true;
        }

        internal void SetRank(CardInstance card, Rank rank) => rankChanges[card] = rank;
    }
}
