using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

public sealed class RunState
{
    internal const int DeckEditLimit = 3;
    internal const int MinimumDeckSize = 4;
    private const int CardRemovalBasePrice = 30;
    private const int CardChangeBasePrice = 50;
    private const int DeckEditPriceStep = 10;
    private const int RelicRerollBasePrice = 20;
    internal const int RelicRerollPriceStep = 10;

    private readonly List<OwnedUnit> ownedUnits = new List<OwnedUnit>();
    private readonly List<RelicDataSO> ownedRelics = new List<RelicDataSO>();
    private readonly List<CardInstance> playerDeck = new();
    // Keep stable checkpoint indices for cards previously targeted by a relic.
    private readonly List<CardInstance> savedCards = new();
    private readonly List<RunCheckpoint.RelicAcquisition> acquiredRelics = new();
    private readonly HashSet<string> soldRepeatableRelicIds = new(StringComparer.Ordinal);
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
    // The result is available when GameManager enters BlackjackResolved and lasts until the next round.
    public BlackjackResolution? LastBlackjackResolution { get; private set; }
    public bool LastBlackjackWasCharlieWin => LastBlackjackResolution is
        { Outcome: GameManager.BlackjackResult.Win, WinType: BlackjackWinType.FiveCardCharlie };
    private int BlackjackWins { get; set; }
    private int CharlieWins { get; set; }

    // 현재 보유 유물과 골드를 기준으로 전투에 전달할 배율을 계산한다.
    public float AllyDamageTakenMultiplier => (float)QuestRelicBonuses.AllyDamageTakenMultiplier(OwnedRelics);
    public float AllyDamageDealtMultiplier => (float)QuestRelicBonuses.AllyDamageDealtMultiplier(Gold, OwnedRelics);

    internal bool IsRelicShopBlocked => QuestRelicBonuses.BlocksShop(OwnedRelics);
    internal int RelicStockCycle { get; private set; } = -1;
    internal IReadOnlyList<string> RelicStockIds { get; private set; } = Array.Empty<string>();
    internal int RelicRerolls { get; private set; }
    internal long RelicRerollPrice => RelicRerollBasePrice + (long)RelicRerolls * RelicRerollPriceStep;
    internal int CardRemovals { get; private set; }
    internal int CardChanges { get; private set; }
    internal int CardRemovalPrice => CardRemovalBasePrice + CardRemovals * DeckEditPriceStep;
    internal int CardChangePrice => CardChangeBasePrice + CardChanges * DeckEditPriceStep;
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
        savedCards.AddRange(playerDeck);
        PlayerDeck = playerDeck.AsReadOnly();
    }

    internal RunSummary CaptureSummary(bool cleared) => new RunSummary
    {
        stage = RoundNumber,
        cleared = cleared,
        blackjackWins = BlackjackWins,
        charlieWins = CharlieWins,
        finalGold = Gold,
        relicNames = ownedRelics.GroupBy(relic => relic.RelicId, StringComparer.Ordinal).Select(group =>
        {
            string name = group.First().DisplayName;
            int count = group.Count();
            return count > 1 ? $"{name} ×{count}" : name;
        }).ToArray()
    };

    internal RunCheckpoint CaptureCheckpoint(bool stageWon) => new RunCheckpoint
    {
        roundNumber = RoundNumber,
        chips = Chips,
        gold = Gold,
        stageWon = stageWon,
        blackjackWins = BlackjackWins,
        charlieWins = CharlieWins,
        cardIds = savedCards.Select(card => card.Data.CardID).ToArray(),
        activeCardIndices = playerDeck.Select(card => savedCards.IndexOf(card)).ToArray(),
        relicStockCycle = RelicStockCycle,
        relicStockIds = RelicStockIds.ToArray(),
        soldRepeatableRelicIds = soldRepeatableRelicIds.ToArray(),
        relicRerolls = RelicRerolls,
        cardRemovals = CardRemovals,
        cardChanges = CardChanges,
        relics = acquiredRelics.Select(entry => new RunCheckpoint.RelicAcquisition
        {
            relicId = entry.relicId,
            cardIndices = entry.cardIndices,
            questWins = questRelics.GetProgress(entry.relicId)
        }).ToArray(),
        aceCardIndices = aceCardIndices.Select(index => savedCards.IndexOf(playerDeck[index])).ToArray(),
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
            || (!checkpoint.stageWon && checkpoint.chips == 0) || checkpoint.cardIds is not { Length: >= MinimumDeckSize }
            || checkpoint.cardRemovals is < 0 or > DeckEditLimit || checkpoint.cardChanges is < 0 or > DeckEditLimit
            || checkpoint.relicRerolls < 0
            || checkpoint.blackjackWins < 0 || checkpoint.blackjackWins > checkpoint.roundNumber
            || checkpoint.charlieWins < 0 || checkpoint.charlieWins > checkpoint.blackjackWins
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
        var restored = new RunState(checkpoint.chips, checkpoint.gold, deck)
        {
            RoundNumber = checkpoint.roundNumber,
            CardRemovals = checkpoint.cardRemovals,
            CardChanges = checkpoint.cardChanges,
            BlackjackWins = checkpoint.blackjackWins,
            CharlieWins = checkpoint.charlieWins
        };

        var relicsById = Resources.LoadAll<RelicDataSO>("Relics").ToLookup(relic => relic.RelicId, StringComparer.Ordinal);
        foreach (RunCheckpoint.RelicAcquisition entry in checkpoint.relics)
        {
            if (entry?.cardIndices == null || string.IsNullOrEmpty(entry.relicId)
                || entry.cardIndices.Any(index => index < 0 || index >= deck.Length))
            {
                return false;
            }

            var matches = relicsById[entry.relicId];
            if (matches.Count() != 1) return false;
            RelicDataSO relic = matches.First();
            var cards = entry.cardIndices.Select(index => restored.PlayerDeck[index]).ToArray();
            if (relic.OwnershipType != RelicOwnershipType.PermanentUnique)
            {
                if (entry.questWins != 0 || !restored.TryApplyRelic(relic, cards)) return false;
                if (relic.OwnershipType == RelicOwnershipType.PermanentStackable) restored.ownedRelics.Add(relic);
                restored.acquiredRelics.Add(entry);
                continue;
            }
            if (restored.OwnsRelic(relic) || !restored.TryApplyRelic(relic, cards)) return false;

            RelicDataSO activeRelic = relic;
            if (relic.Effect is QuestRelicEffectSO)
            {
                if (!restored.questRelics.TryRestoreProgress(relic, entry.questWins, out activeRelic)
                    || restored.OwnsRelic(activeRelic)) return false;
            }
            else if (entry.questWins != 0)
            {
                return false;
            }

            restored.ownedRelics.Add(activeRelic);
            restored.acquiredRelics.Add(entry);
        }

        if (!restored.TryRestoreAceConversions(checkpoint.aceCardIndices ?? Array.Empty<int>())) return false;
        if (checkpoint.activeCardIndices != null)
        {
            int[] active = checkpoint.activeCardIndices;
            if (active.Length < MinimumDeckSize || active.Distinct().Count() != active.Length
                || active.Any(index => index < 0 || index >= deck.Length)) return false;
            restored.playerDeck.Clear();
            restored.playerDeck.AddRange(active.Select(index => restored.savedCards[index]));
            restored.aceCardIndices = restored.aceCardIndices
                .Select(index => restored.playerDeck.IndexOf(restored.savedCards[index]))
                .Where(index => index >= 0).ToArray();
        }
        if (checkpoint.relicStockIds is { Length: > 0 })
        {
            restored.SetRelicShopStock(checkpoint.relicStockCycle, checkpoint.relicStockIds);
            restored.RelicRerolls = checkpoint.relicRerolls;
        }
        if (checkpoint.soldRepeatableRelicIds != null)
        {
            restored.soldRepeatableRelicIds.UnionWith(checkpoint.soldRepeatableRelicIds);
        }
        else
        {
            // Before repeatable offers, a purchased relic could only be in stock if its offer was sold.
            foreach (RunCheckpoint.RelicAcquisition entry in checkpoint.relics)
            {
                if (restored.RelicStockIds.Contains(entry.relicId)
                    && relicsById[entry.relicId].First().OwnershipType != RelicOwnershipType.PermanentUnique)
                {
                    restored.soldRepeatableRelicIds.Add(entry.relicId);
                }
            }
        }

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

    internal void SetRelicShopStock(int cycle, IEnumerable<string> relicIds)
    {
        if (RelicStockCycle != cycle) RelicRerolls = 0;
        RelicStockCycle = cycle;
        RelicStockIds = relicIds.ToArray();
        soldRepeatableRelicIds.Clear();
    }

    internal bool TryRerollRelicShop(IEnumerable<string> relicIds)
    {
        long price = RelicRerollPrice;
        if (RelicStockCycle < 0 || price > Gold) return false;

        string[] stock = relicIds.ToArray();
        if (!stock.Any(id => !RelicStockIds.Contains(id)) || !TrySpendGold((int)price)) return false;

        RelicStockIds = stock;
        soldRepeatableRelicIds.Clear();
        RelicRerolls++;
        return true;
    }

    internal bool CanChangeCard(CardInstance card, Suit suit, Rank rank)
    {
        if (card == null || !playerDeck.Contains(card) || !CardDataByFace.ContainsKey((suit, rank))) return false;

        bool changesSuit = suit != GetEffectiveSuit(card);
        bool changesRank = rank != GetEffectiveRank(card);
        return changesSuit != changesRank;
    }

    internal bool TryRemoveShopCard(CardInstance card)
    {
        int index = playerDeck.IndexOf(card);
        if (index < 0 || playerDeck.Count <= MinimumDeckSize || CardRemovals >= DeckEditLimit
            || !TrySpendGold(CardRemovalPrice)) return false;

        playerDeck.RemoveAt(index);
        aceCardIndices = aceCardIndices.Where(slot => slot != index).Select(slot => slot > index ? slot - 1 : slot).ToArray();
        CardRemovals++;
        return true;
    }

    internal bool TryChangeShopCard(CardInstance card, Suit suit, Rank rank)
    {
        if (CardChanges >= DeckEditLimit || !CanChangeCard(card, suit, rank)
            || !TrySpendGold(CardChangePrice)) return false;

        int index = playerDeck.IndexOf(card);
        var replacement = new CardInstance(CardDataByFace[(suit, rank)]);
        playerDeck[index] = replacement;
        aceCardIndices = aceCardIndices.Where(slot => slot != index).ToArray();
        savedCards.Add(replacement);
        CardChanges++;
        return true;
    }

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

    internal bool CanOfferRelic(RelicDataSO relic) => relic != null && !IsQuestCompleted(relic)
        && (relic.OwnershipType != RelicOwnershipType.PermanentUnique || !OwnsRelic(relic));

    internal bool IsRelicOfferSold(RelicDataSO relic) => soldRepeatableRelicIds.Contains(relic.RelicId);

    internal int GetQuestProgress(RelicDataSO relic) => questRelics.GetProgress(relic);

    internal bool IsQuestCompleted(RelicDataSO relic) =>
        relic.Effect is QuestRelicEffectSO quest && GetQuestProgress(relic) >= quest.RequiredWins;

    internal void RecordRoundResult(Guid roundId, bool won) =>
        questRelics.RecordRoundResult(roundId, won, ownedRelics, RemoveDestroyedQuest);

    internal void RecordBlackjackResult(Guid roundId, BlackjackResolution resolution)
    {
        bool? won = resolution.Outcome == GameManager.BlackjackResult.Draw
            ? null : resolution.Outcome == GameManager.BlackjackResult.Win;
        bool recorded = BlackjackRelicEffects.RecordResult(questRelics, roundId, won, ownedRelics,
            RemoveDestroyedQuest, resolution.WinType);
        LastBlackjackResolution = resolution;
        if (recorded && won == true) GrantBlackjackWinRewards();
    }

    private void GrantBlackjackWinRewards()
    {
        int relicCount = ownedRelics.Count;
        for (int i = 0; i < relicCount; i++)
        {
            RelicDataSO reward = BlackjackRelicEffects.RollWinReward(ownedRelics[i].Effect);
            if (reward != null) RecordRelicAcquisition(reward, Array.Empty<int>());
        }
    }

    internal void CountBlackjackWin()
    {
        BlackjackWins++;
        if (LastBlackjackWasCharlieWin) CharlieWins++;
    }

    private void RemoveDestroyedQuest(string relicId) =>
        acquiredRelics.RemoveAll(entry => entry.relicId == relicId);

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
        if (!CanOfferRelic(relic) || string.IsNullOrWhiteSpace(relic.RelicId) || IsRelicOfferSold(relic)
            || relic.ShopPrice < 0 || relic.ShopPrice > Gold)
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
            affectedCards = selectedCards.Select(card => savedCards.IndexOf(card)).ToArray();
        }

        Gold -= relic.ShopPrice;
        RecordRelicAcquisition(relic, affectedCards);
        if (relic.OwnershipType != RelicOwnershipType.PermanentUnique) soldRepeatableRelicIds.Add(relic.RelicId);
        return true;
    }

    private void RecordRelicAcquisition(RelicDataSO relic, int[] affectedCards)
    {
        if (relic.OwnershipType != RelicOwnershipType.OneTime) ownedRelics.Add(relic);
        acquiredRelics.Add(new RunCheckpoint.RelicAcquisition { relicId = relic.RelicId, cardIndices = affectedCards });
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
        _ => (selectedCards == null || selectedCards.Count == 0) && BlackjackRelicEffects.HasWinReward(relic.Effect)
    };

    internal bool TryPreviewSummonPrimaryStat(UnitSummonCard card, out UnitStatBreakdown stat)
    {
        try
        {
            UnitSummonCard effectiveCard = EffectiveSummonCard(card);
            stat = OwnedUnit.PreviewPrimaryStat(effectiveCard, SummonStatRelics.CalculateBonus(effectiveCard, ownedRelics));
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
                UnitSummonCard effectiveCard = EffectiveSummonCard(card);
                SummonStatBonus bonus = SummonStatRelics.CalculateBonus(effectiveCard, ownedRelics);
                summonedUnits.Add(new OwnedUnit(effectiveCard, bonus));
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        ownedUnits.AddRange(summonedUnits);
        return true;
    }

    private UnitSummonCard EffectiveSummonCard(UnitSummonCard card) =>
        BlackjackRelicEffects.GetEffectiveSummonCard(card, ownedRelics, LastBlackjackWasCharlieWin);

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
        CardRemovals = 0;
        CardChanges = 0;
        LastBlackjackResolution = null;
        return true;
    }
}
