using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace BlackjackRoguelike.Relics
{
    // 한 런에서 문양 인장 네 종류가 이 인스턴스를 공유한다. 스테이지에 재도전할 때도 같은 인스턴스를 쓴다.
    public sealed class SuitSealRelic
    {
        public const int RequiredCardCount = 3;

        // 여러 카드가 원본 데이터를 공유해도 문양 변경은 카드 인스턴스마다 따로 저장한다.
        private readonly ConditionalWeakTable<CardInstance, SuitChange> suitChanges = new();

        public Suit GetEffectiveSuit(CardInstance card)
        {
            if (card == null)
                throw new ArgumentNullException(nameof(card));

            return suitChanges.TryGetValue(card, out SuitChange change)
                ? change.Suit
                : card.Data.Suit;
        }

        public bool TryApply(
            IReadOnlyList<CardInstance> playerDeck,
            IReadOnlyList<CardInstance> selectedCards,
            SuitSealEffectSO effect)
        {
            if (playerDeck == null)
                throw new ArgumentNullException(nameof(playerDeck));

            if (effect == null || selectedCards == null || selectedCards.Count != RequiredCardCount)
                return false;

            Suit targetSuit = effect.TargetSuit;
            if (!Enum.IsDefined(typeof(Suit), targetSuit))
                return false;

            var confirmedCards = new List<CardInstance>(RequiredCardCount);
            foreach (CardInstance card in selectedCards)
            {
                if (card?.Data == null
                    || GetEffectiveSuit(card) == targetSuit
                    || confirmedCards.Exists(confirmed => ReferenceEquals(confirmed, card))
                    || !playerDeck.Any(deckCard => ReferenceEquals(deckCard, card)))
                {
                    return false;
                }

                confirmedCards.Add(card);
            }

            foreach (CardInstance card in confirmedCards)
            {
                suitChanges.GetValue(card, _ => new SuitChange()).Suit = targetSuit;
            }

            return true;
        }

        private sealed class SuitChange
        {
            public Suit Suit { get; set; }
        }
    }
}
