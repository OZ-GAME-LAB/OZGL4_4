using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BlackjackRoguelike.Relics
{
    // Keep one instance for the whole run, including stage retries.
    public sealed class SuitSealRelic<TCard, TSuit>
        where TCard : class
        where TSuit : struct, Enum
    {
        private readonly Func<TCard, TSuit> getBaseSuit;
        // Cards can share their base data, but each deck entry has its own identity.
        private readonly ConditionalWeakTable<TCard, SuitChange> suitChanges = new();

        public SuitSealRelic(Func<TCard, TSuit> getBaseSuit)
        {
            this.getBaseSuit = getBaseSuit ?? throw new ArgumentNullException(nameof(getBaseSuit));
        }

        public TSuit GetEffectiveSuit(TCard card)
        {
            if (card == null)
                throw new ArgumentNullException(nameof(card));

            return suitChanges.TryGetValue(card, out SuitChange change)
                ? change.Suit
                : getBaseSuit(card);
        }

        public bool TryApply(IEnumerable<TCard> playerDeck, TCard selectedCard, TSuit newSuit)
        {
            if (playerDeck == null)
                throw new ArgumentNullException(nameof(playerDeck));

            if (selectedCard == null || !Enum.IsDefined(typeof(TSuit), newSuit))
                return false;

            foreach (TCard card in playerDeck)
            {
                if (!ReferenceEquals(card, selectedCard))
                    continue;

                if (EqualityComparer<TSuit>.Default.Equals(GetEffectiveSuit(card), newSuit))
                    return false;

                suitChanges.GetValue(card, _ => new SuitChange()).Suit = newSuit;
                return true;
            }

            return false;
        }

        private sealed class SuitChange
        {
            public TSuit Suit { get; set; }
        }
    }
}
