using System;
using System.Collections.Generic;
using System.Linq;

namespace BlackjackRoguelike.Relics
{
    // 런마다 진행도와 변환한 카드 인스턴스를 따로 관리한다.
    public sealed class QuestRelicRun
    {
        private readonly Dictionary<RelicDataSO, int> winsByRelic = new();
        private readonly HashSet<(Guid RoundId, QuestRelicGoal Goal)> resolvedResults = new();
        private readonly HashSet<string> completedQuestIds = new();
        private int pendingAceLimit;

        public CardRankRelics CardRanks { get; } = new();
        public bool HasPendingAceConversion => pendingAceLimit > 0;

        public int GetProgress(RelicDataSO relic) => winsByRelic.TryGetValue(relic, out int wins) ? wins : 0;

        public bool CanOfferQuest(RelicDataSO relic, IReadOnlyList<RelicDataSO> ownedRelics) =>
            relic != null && relic.Effect is QuestRelicEffectSO
            && !completedQuestIds.Contains(relic.RelicId)
            && !ownedRelics.Any(owned => owned != null && owned.RelicId == relic.RelicId);

        public void RecordRoundResult(Guid roundId, bool won, IList<RelicDataSO> ownedRelics) =>
            RecordResult(roundId, QuestRelicGoal.RoundVictory, won, ownedRelics);

        // 무승부는 null로 전달한다.
        public void RecordBlackjackResult(Guid roundId, bool? won, IList<RelicDataSO> ownedRelics) =>
            RecordResult(roundId, QuestRelicGoal.BlackjackVictory, won, ownedRelics);

        private void RecordResult(Guid roundId, QuestRelicGoal goal, bool? won, IList<RelicDataSO> ownedRelics)
        {
            if (ownedRelics == null)
                throw new ArgumentNullException(nameof(ownedRelics));
            if (roundId == Guid.Empty || !resolvedResults.Add((roundId, goal)) || !won.HasValue)
                return;

            for (int index = ownedRelics.Count - 1; index >= 0; index--)
            {
                RelicDataSO relic = ownedRelics[index];
                if (relic == null || relic.Effect is not QuestRelicEffectSO quest || quest.Goal != goal)
                    continue;

                if (!won.Value)
                {
                    if (quest.DestroyOnLoss)
                    {
                        winsByRelic.Remove(relic);
                        ownedRelics.RemoveAt(index);
                    }
                    continue;
                }

                int wins = GetProgress(relic) + 1;
                RelicDataSO reward = quest.RewardRelic;
                if (wins < quest.RequiredWins || reward == null || reward.Effect is not QuestRewardEffectSO rewardEffect)
                {
                    winsByRelic[relic] = wins;
                    continue;
                }

                winsByRelic.Remove(relic);
                completedQuestIds.Add(relic.RelicId);
                ownedRelics[index] = reward;
                pendingAceLimit = Math.Max(pendingAceLimit, rewardEffect.AceConversionLimit);
            }
        }

        public Rank GetEffectiveRank(CardInstance card) => CardRanks.GetEffectiveRank(card);

        public int GetAceSelectionCount(IReadOnlyList<CardInstance> hand) =>
            Math.Min(pendingAceLimit, EligibleCards(hand).Count);

        public bool TryConvertAces(IReadOnlyList<CardInstance> hand, IReadOnlyList<CardInstance> selectedCards)
        {
            if (!HasPendingAceConversion || selectedCards == null)
                return false;

            HashSet<CardInstance> eligible = EligibleCards(hand);
            var selected = new HashSet<CardInstance>(selectedCards);
            int required = Math.Min(pendingAceLimit, eligible.Count);
            if (selectedCards.Count != required || selected.Count != required || !selected.IsSubsetOf(eligible))
                return false;

            // 카드 데이터와 문양을 유지하고 이 런에서 숫자만 에이스로 읽는다.
            foreach (CardInstance card in selected)
                CardRanks.SetRank(card, Rank.Ace);

            pendingAceLimit = 0;
            return true;
        }

        private HashSet<CardInstance> EligibleCards(IReadOnlyList<CardInstance> hand) =>
            new(hand.Where(card => card?.Data != null && GetEffectiveRank(card) != Rank.Ace));
    }
}
