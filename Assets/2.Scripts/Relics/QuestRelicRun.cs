using System;
using System.Collections.Generic;
using System.Linq;

namespace BlackjackRoguelike.Relics
{
    // 런마다 진행도와 변환한 카드 인스턴스를 따로 관리한다.
    public sealed class QuestRelicRun
    {
        private readonly Dictionary<string, int> winsByRelicId = new(StringComparer.Ordinal);
        private readonly HashSet<(Guid RoundId, QuestRelicGoal Goal)> resolvedResults = new();
        private int pendingAceLimit;

        public CardRankRelics CardRanks { get; } = new();
        public bool HasPendingAceConversion => pendingAceLimit > 0;

        public int GetProgress(RelicDataSO relic) => GetProgress(relic.RelicId);

        internal int GetProgress(string relicId) => winsByRelicId.TryGetValue(relicId, out int wins) ? wins : 0;

        public bool CanOfferQuest(RelicDataSO relic, IReadOnlyList<RelicDataSO> ownedRelics) =>
            relic != null && relic.Effect is QuestRelicEffectSO quest
            && GetProgress(relic) < quest.RequiredWins
            && !ownedRelics.Any(owned => owned != null && owned.RelicId == relic.RelicId);

        internal bool TryRestoreProgress(RelicDataSO relic, int wins, out RelicDataSO restoredRelic)
        {
            restoredRelic = relic;
            if (relic.Effect is not QuestRelicEffectSO quest || quest.RequiredWins < 1
                || wins < 0 || wins > quest.RequiredWins)
                return false;

            if (wins == quest.RequiredWins)
            {
                if (quest.RewardRelic == null || quest.RewardRelic.Effect is not QuestRewardEffectSO)
                    return false;

                // 이어하기에서는 보상 유물을 복원하고 획득 시 효과는 다시 발동하지 않는다.
                restoredRelic = quest.RewardRelic;
            }

            return winsByRelicId.TryAdd(relic.RelicId, wins);
        }

        public void RecordRoundResult(Guid roundId, bool won, IList<RelicDataSO> ownedRelics,
            Action<string> onDestroyed = null) =>
            RecordResult(roundId, QuestRelicGoal.RoundVictory, won, ownedRelics, onDestroyed);

        // 무승부는 null로 전달한다. 승리 유형을 모르는 판은 특수 승리 조건에 포함하지 않는다.
        public bool RecordBlackjackResult(Guid roundId, bool? won, IList<RelicDataSO> ownedRelics,
            Action<string> onDestroyed = null, BlackjackWinType? winType = null) =>
            RecordResult(roundId, QuestRelicGoal.BlackjackVictory, won, ownedRelics, onDestroyed, winType);

        private bool RecordResult(Guid roundId, QuestRelicGoal goal, bool? won, IList<RelicDataSO> ownedRelics,
            Action<string> onDestroyed, BlackjackWinType? winType = null)
        {
            if (ownedRelics == null)
                throw new ArgumentNullException(nameof(ownedRelics));
            if (roundId == Guid.Empty || !resolvedResults.Add((roundId, goal)) || !won.HasValue)
                return false;

            for (int index = ownedRelics.Count - 1; index >= 0; index--)
            {
                RelicDataSO relic = ownedRelics[index];
                if (relic == null || relic.Effect is not QuestRelicEffectSO quest || quest.Goal != goal
                    || quest.RequiredWins < 1)
                    continue;

                if (!won.Value)
                {
                    if (quest.DestroyOnLoss)
                    {
                        winsByRelicId.Remove(relic.RelicId);
                        ownedRelics.RemoveAt(index);
                        onDestroyed?.Invoke(relic.RelicId);
                    }
                    continue;
                }

                if (goal == QuestRelicGoal.BlackjackVictory && quest.RequiredWinType != BlackjackWinType.None
                    && quest.RequiredWinType != winType)
                    continue;

                int wins = GetProgress(relic);
                if (wins < quest.RequiredWins)
                    wins++;
                winsByRelicId[relic.RelicId] = wins;

                RelicDataSO reward = quest.RewardRelic;
                if (wins < quest.RequiredWins || reward == null || reward.Effect is not QuestRewardEffectSO rewardEffect)
                    continue;

                ownedRelics[index] = reward;
                pendingAceLimit = Math.Max(pendingAceLimit, rewardEffect.AceConversionLimit);
            }

            return true;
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
