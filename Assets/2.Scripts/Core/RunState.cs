using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

public sealed class RunState
{
    private readonly List<OwnedUnit> ownedUnits = new List<OwnedUnit>();
    private readonly List<RelicDataSO> ownedRelics = new List<RelicDataSO>();
    private readonly Dictionary<string, int> relicStacks = new(StringComparer.Ordinal);
    private readonly List<RunCheckpoint.RelicPurchase> relicPurchases = new();
    private readonly SuitSealRelic suitSeals = new SuitSealRelic();
    private readonly QuestRelicRun questRelics = new QuestRelicRun();
    private int[] aceCardIndices = Array.Empty<int>();
    private readonly List<(string UnitId, GridPosition Slot)> startingFormation = new();
    private Dictionary<(Suit Suit, Rank Rank), CardDataSO> cardDataByFace;

    public int RoundNumber { get; private set; } = 1;
    public int Chips { get; private set; }
    public int Gold { get; private set; }
    public IReadOnlyList<OwnedUnit> OwnedUnits { get; }
    public IReadOnlyList<RelicDataSO> OwnedRelics { get; }
    public IReadOnlyList<CardInstance> PlayerDeck { get; }

    // 현재 보유 유물과 골드를 기준으로 전투에 전달할 배율을 계산한다.
    public float AllyDamageTakenMultiplier => (float)QuestRelicBonuses.AllyDamageTakenMultiplier(OwnedRelics);
    public float AllyDamageDealtMultiplier => (float)QuestRelicBonuses.AllyDamageDealtMultiplier(Gold, OwnedRelics);

    internal bool IsRelicShopBlocked => QuestRelicBonuses.BlocksShop(OwnedRelics);
    internal bool HasPendingAceConversion => questRelics.HasPendingAceConversion;
    internal bool HasBlackjackQuest => ownedRelics.Any(relic =>
        relic.Effect is QuestRelicEffectSO { Goal: QuestRelicGoal.BlackjackVictory });

    internal event Action<OwnedUnit, Guid> UnitAbsorbed;

    internal RunState(int startingChips, int startingGold, IReadOnlyList<CardDataSO> deckCards)
    {
        Chips = startingChips;
        Gold = startingGold;
        OwnedUnits = ownedUnits.AsReadOnly();
        OwnedRelics = ownedRelics.AsReadOnly();
        var playerDeck = new List<CardInstance>();
        if (deckCards != null)
        {
            foreach (CardDataSO card in deckCards)
            {
                if (card != null)
                {
                    playerDeck.Add(new CardInstance(card));
                }
            }
        }
        PlayerDeck = playerDeck.AsReadOnly();
    }

    internal RunCheckpoint CaptureCheckpoint(bool stageWon) => new RunCheckpoint
    {
        roundNumber = RoundNumber,
        chips = Chips,
        gold = Gold,
        stageWon = stageWon,
        cardIds = PlayerDeck.Select(card => card.Data.CardID).ToArray(),
        relics = relicPurchases.Select(purchase => new RunCheckpoint.RelicPurchase
        {
            relicId = purchase.relicId,
            cardIndices = purchase.cardIndices,
            questWins = questRelics.GetProgress(purchase.relicId)
        }).ToArray(),
        aceCardIndices = aceCardIndices,
        units = ownedUnits.Select(unit => unit.CaptureCheckpoint()).ToArray(),
        formation = startingFormation.Select(entry => new RunCheckpoint.FormationEntry
        {
            unitId = entry.UnitId,
            line = entry.Slot.Line,
            lane = entry.Slot.Lane
        }).ToArray()
    };

    internal static bool TryRestoreCheckpoint(RunCheckpoint checkpoint, IReadOnlyList<CardDataSO> cardCatalog,
        out RunState state)
    {
        state = null;
        if (checkpoint == null || checkpoint.roundNumber < 1 || checkpoint.gold < 0 || checkpoint.chips < 0
            || (!checkpoint.stageWon && checkpoint.chips == 0) || checkpoint.cardIds is not { Length: >= 4 }
            || checkpoint.relics == null || checkpoint.units == null || checkpoint.formation == null)
        {
            return false;
        }

        var cardsById = cardCatalog.ToLookup(card => card.CardID, StringComparer.Ordinal);
        var deck = new CardDataSO[checkpoint.cardIds.Length];
        for (int i = 0; i < deck.Length; i++)
        {
            var matches = cardsById[checkpoint.cardIds[i]];
            if (matches.Count() != 1) return false;
            deck[i] = matches.First();
        }
        var restored = new RunState(checkpoint.chips, checkpoint.gold, deck) { RoundNumber = checkpoint.roundNumber };

        var relicsById = Resources.LoadAll<RelicDataSO>("Relics").ToLookup(relic => relic.RelicId, StringComparer.Ordinal);
        foreach (RunCheckpoint.RelicPurchase purchase in checkpoint.relics)
        {
            if (purchase?.cardIndices == null || string.IsNullOrEmpty(purchase.relicId)
                || purchase.cardIndices.Any(index => index < 0 || index >= deck.Length))
            {
                return false;
            }

            var matches = relicsById[purchase.relicId];
            if (matches.Count() != 1) return false;
            RelicDataSO relic = matches.First();
            var cards = purchase.cardIndices.Select(index => restored.PlayerDeck[index]).ToArray();
            if (!restored.CanAcquireRelic(relic) || !restored.TryApplyRelic(relic, cards)) return false;

            RelicDataSO activeRelic = relic;
            if (relic.Effect is QuestRelicEffectSO)
            {
                if (!restored.questRelics.TryRestoreProgress(relic, purchase.questWins, out activeRelic)
                    || restored.OwnsRelic(activeRelic)) return false;
            }
            else if (purchase.questWins != 0)
            {
                return false;
            }

            restored.RecordRelicPurchase(activeRelic, purchase);
        }

        if (!restored.TryRestoreAceConversions(checkpoint.aceCardIndices ?? Array.Empty<int>())) return false;

        var unitIds = new HashSet<string>();
        try
        {
            foreach (RunCheckpoint.UnitEntry entry in checkpoint.units)
            {
                OwnedUnit unit = OwnedUnit.RestoreCheckpoint(entry);
                if (unit == null || !unitIds.Add(unit.InstanceId.ToString())) return false;
                restored.ownedUnits.Add(unit);
            }
        }
        catch (OverflowException)
        {
            return false;
        }

        var slots = new HashSet<GridPosition>();
        foreach (RunCheckpoint.FormationEntry entry in checkpoint.formation)
        {
            var slot = new GridPosition(entry.line, entry.lane);
            if (!unitIds.Remove(entry.unitId) || entry.line is not (GridLine.Front or GridLine.Back)
                || entry.lane < 0 || entry.lane >= BattleGrid.LaneCount || !slots.Add(slot))
            {
                return false;
            }
            restored.startingFormation.Add((entry.unitId, slot));
        }

        state = restored;
        return true;
    }

    public Suit GetEffectiveSuit(CardInstance card) => suitSeals.GetEffectiveSuit(card);

    public Rank GetEffectiveRank(CardInstance card) => questRelics.GetEffectiveRank(card);

    internal bool TryPreviewRankChange(CardInstance card, CardRankEffectSO effect, out Rank changedRank)
    {
        changedRank = default;
        return card?.Data != null && effect.TryGetChangedRank(GetEffectiveRank(card), out changedRank)
            && (changedRank == card.Data.Rank || CardDataByFace.ContainsKey((card.Data.Suit, changedRank)));
    }

    internal CardDataSO GetDealingCardData(CardInstance card)
    {
        Rank rank = GetEffectiveRank(card);
        return rank == card.Data.Rank ? card.Data : CardDataByFace[(card.Data.Suit, rank)];
    }

    private Dictionary<(Suit Suit, Rank Rank), CardDataSO> CardDataByFace
    {
        get
        {
            if (cardDataByFace == null)
            {
                cardDataByFace = new();
                foreach (CardDataSO data in Resources.LoadAll<CardDataSO>("SOs/Cards"))
                {
                    cardDataByFace.TryAdd((data.Suit, data.Rank), data);
                }
            }
            return cardDataByFace;
        }
    }

    internal void RememberStartingFormation(BattleDeployment deployment)
    {
        startingFormation.Clear();
        foreach (BattleUnit unit in deployment.DeployedUnits)
        {
            if (deployment.Grid.TryGetPosition(unit, out GridPosition slot))
            {
                startingFormation.Add((unit.Id, slot));
            }
        }
    }

    internal void RestoreStartingFormation(BattleDeployment deployment)
    {
        foreach (var (unitId, slot) in startingFormation)
        {
            BattleUnit unit = deployment.Units.FirstOrDefault(candidate => candidate.Id == unitId);
            if (unit != null)
            {
                deployment.Place(unit, slot);
            }
        }
    }

    public bool OwnsRelic(RelicDataSO relic) =>
        relic != null && ownedRelics.Exists(owned => owned.RelicId == relic.RelicId);

    public int GetRelicCount(RelicDataSO relic)
    {
        if (relic == null || string.IsNullOrWhiteSpace(relic.RelicId)) return 0;
        if (relicStacks.TryGetValue(relic.RelicId, out int count)) return count;
        return OwnsRelic(relic) ? 1 : 0;
    }

    internal bool CanAcquireRelic(RelicDataSO relic) =>
        relic != null && !string.IsNullOrWhiteSpace(relic.RelicId) && !IsQuestCompleted(relic)
        && (relic.OwnershipType != RelicOwnershipType.PermanentUnique || !OwnsRelic(relic));

    internal int GetQuestProgress(RelicDataSO relic) => questRelics.GetProgress(relic);

    internal bool IsQuestCompleted(RelicDataSO relic) =>
        relic.Effect is QuestRelicEffectSO quest && GetQuestProgress(relic) >= quest.RequiredWins;

    internal void RecordRoundResult(Guid roundId, bool won) =>
        questRelics.RecordRoundResult(roundId, won, ownedRelics, RemoveDestroyedQuest);

    internal void RecordBlackjackResult(Guid roundId, bool? won) =>
        questRelics.RecordBlackjackResult(roundId, won, ownedRelics, RemoveDestroyedQuest);

    private void RemoveDestroyedQuest(string relicId) =>
        relicPurchases.RemoveAll(purchase => purchase.relicId == relicId);

    internal int GetAceSelectionCount(IReadOnlyList<CardInstance> hand) => questRelics.GetAceSelectionCount(hand);

    internal bool TryConvertAces(IReadOnlyList<CardInstance> hand, IReadOnlyList<CardInstance> selectedCards)
    {
        if (selectedCards == null) return false;

        var deck = PlayerDeck.ToArray();
        int[] indices = selectedCards.Select(card => Array.IndexOf(deck, card)).ToArray();
        if (indices.Any(index => index < 0)
            || selectedCards.Any(card => !CardDataByFace.ContainsKey((card.Data.Suit, Rank.Ace)))
            || !questRelics.TryConvertAces(hand, selectedCards)) return false;

        aceCardIndices = indices;
        return true;
    }

    private bool TryRestoreAceConversions(int[] indices)
    {
        int limit = OwnedRelics.Select(relic => (relic.Effect as QuestRewardEffectSO)?.AceConversionLimit ?? 0)
            .DefaultIfEmpty().Max();
        if (indices.Length > limit || indices.Distinct().Count() != indices.Length
            || indices.Any(index => index < 0 || index >= PlayerDeck.Count
                || GetEffectiveRank(PlayerDeck[index]) == Rank.Ace
                || !CardDataByFace.ContainsKey((PlayerDeck[index].Data.Suit, Rank.Ace)))) return false;

        // 숫자 조절 유물은 에이스를 선택할 수 없으므로 기존 변경을 먼저 복원한다.
        foreach (int index in indices)
            questRelics.CardRanks.SetRank(PlayerDeck[index], Rank.Ace);

        aceCardIndices = indices;
        return true;
    }

    internal bool TryBuyRelic(RelicDataSO relic, IReadOnlyList<CardInstance> selectedCards)
    {
        if (!CanAcquireRelic(relic) || relic.ShopPrice < 0 || relic.ShopPrice > Gold)
        {
            return false;
        }

        if (!TryApplyRelic(relic, selectedCards))
        {
            return false;
        }

        int[] affectedCards = Array.Empty<int>();
        if (relic.Effect is SuitSealEffectSO or CardRankEffectSO)
        {
            var deck = PlayerDeck.ToArray();
            affectedCards = selectedCards.Select(card => Array.IndexOf(deck, card)).ToArray();
        }

        Gold -= relic.ShopPrice;
        RecordRelicPurchase(relic, new RunCheckpoint.RelicPurchase { relicId = relic.RelicId, cardIndices = affectedCards });
        return true;
    }

    private void RecordRelicPurchase(RelicDataSO relic, RunCheckpoint.RelicPurchase purchase)
    {
        // 일회성 유물도 카드 변경을 구매 순서대로 복원할 수 있도록 기록한다.
        relicPurchases.Add(purchase);
        if (relic.OwnershipType == RelicOwnershipType.OneTime) return;

        if (relic.OwnershipType == RelicOwnershipType.PermanentStackable)
        {
            relicStacks.TryGetValue(relic.RelicId, out int count);
            relicStacks[relic.RelicId] = count + 1;
            if (count > 0) return;
        }

        ownedRelics.Add(relic);
    }

    // 보유 목록에는 종류별로 한 번만 표시하고 소환 효과는 보유 개수만큼 적용한다.
    private IEnumerable<RelicDataSO> GetSummonRelics()
    {
        foreach (RelicDataSO relic in ownedRelics)
        {
            int count = relicStacks.TryGetValue(relic.RelicId, out int stacks) ? stacks : 1;
            for (int i = 0; i < count; i++) yield return relic;
        }
    }

    private bool TryApplyRelic(RelicDataSO relic, IReadOnlyList<CardInstance> selectedCards) => relic.Effect switch
    {
        SummonStatEffectSO => true,
        SuitSealEffectSO seal => suitSeals.TryApply(PlayerDeck, selectedCards, seal),
        CardRankEffectSO rank => selectedCards?.Count == CardRankRelics.RequiredCardCount
            && selectedCards.All(card => TryPreviewRankChange(card, rank, out _))
            && questRelics.CardRanks.TryApply(PlayerDeck, selectedCards, rank),
        QuestRelicEffectSO => (selectedCards == null || selectedCards.Count == 0)
            && questRelics.CanOfferQuest(relic, OwnedRelics),
        _ => false
    };

    internal bool TryPreviewSummonPrimaryStat(UnitSummonCard card, out UnitStatBreakdown stat)
    {
        try
        {
            stat = OwnedUnit.PreviewPrimaryStat(card, SummonStatRelics.CalculateBonus(card, GetSummonRelics()));
            return true;
        }
        catch (OverflowException)
        {
            stat = default;
            return false;
        }
    }

    internal bool TryAddSummonedUnits(IReadOnlyList<UnitSummonCard> cards)
    {
        if (cards == null)
        {
            return false;
        }

        var summonedUnits = new List<OwnedUnit>();
        foreach (UnitSummonCard card in cards)
        {
            if (!card.IsValid)
            {
                return false;
            }

            try
            {
                SummonStatBonus bonus = SummonStatRelics.CalculateBonus(card, GetSummonRelics());
                summonedUnits.Add(new OwnedUnit(card, bonus));
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        ownedUnits.AddRange(summonedUnits);
        return true;
    }

    internal bool TryAbsorb(Guid targetId, Guid materialId, out OwnedUnit updatedUnit)
    {
        updatedUnit = null;
        if (targetId == materialId)
        {
            return false;
        }

        OwnedUnit target = ownedUnits.Find(unit => unit.InstanceId == targetId);
        int materialIndex = ownedUnits.FindIndex(unit => unit.InstanceId == materialId);
        if (target == null || materialIndex < 0 || !target.TryApplyAbsorption(ownedUnits[materialIndex]))
        {
            return false;
        }

        ownedUnits.RemoveAt(materialIndex);
        updatedUnit = target;
        UnitAbsorbed?.Invoke(target, materialId);
        return true;
    }

    internal bool TrySpendChip()
    {
        if (Chips == 0)
        {
            return false;
        }

        Chips--;
        return true;
    }

    internal bool TrySpendGold(int cost)
    {
        if (cost < 0 || cost > Gold)
        {
            return false;
        }

        Gold -= cost;
        return true;
    }

    // DecreaseBetting returns the stake without a relic bonus.
    internal bool TryGrantGold(int returnedGold) => TryGrantGold(returnedGold, returnedGold);

    internal bool TryGrantGold(int amount, int returnedGold)
    {
        if (returnedGold < 0 || amount < returnedGold || amount > int.MaxValue - Gold)
        {
            return false;
        }

        int gain;
        try
        {
            gain = QuestRelicBonuses.ApplyGoldGainBonus(amount - returnedGold, OwnedRelics);
        }
        catch (OverflowException)
        {
            return false;
        }

        if (gain > int.MaxValue - Gold - returnedGold)
        {
            return false;
        }

        Gold += gain + returnedGold;
        return true;
    }

    internal bool TryGrantRoundGold(int battleReward)
    {
        if (battleReward < 0) return false;

        try
        {
            Gold = checked(Gold + QuestRelicBonuses.CalculateRoundGoldGain(Gold, battleReward, OwnedRelics));
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    internal bool TryAdvanceRound(int chipsToGrant)
    {
        if (chipsToGrant < 0 || chipsToGrant > int.MaxValue - Chips || RoundNumber == int.MaxValue)
        {
            return false;
        }

        int nextChipCount = Chips + chipsToGrant;
        if (nextChipCount == 0)
        {
            return false;
        }

        RoundNumber++;
        Chips = nextChipCount;
        return true;
    }
}
