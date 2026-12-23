using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

public sealed class RunState
{
    private readonly List<OwnedUnit> ownedUnits = new List<OwnedUnit>();
    private readonly List<RelicDataSO> ownedRelics = new List<RelicDataSO>();
    private readonly List<RunCheckpoint.RelicPurchase> relicPurchases = new();
    private readonly SuitSealRelic suitSeals = new SuitSealRelic();
    private readonly CardRankRelics cardRanks = new CardRankRelics();
    private readonly List<(string UnitId, GridPosition Slot)> startingFormation = new();
    private Dictionary<(Suit Suit, Rank Rank), CardDataSO> cardDataByFace;

    public int RoundNumber { get; private set; } = 1;
    public int Chips { get; private set; }
    public int Gold { get; private set; }
    public IReadOnlyList<OwnedUnit> OwnedUnits { get; }
    public IReadOnlyList<RelicDataSO> OwnedRelics { get; }
    public IReadOnlyList<CardInstance> PlayerDeck { get; }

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
        relics = relicPurchases.ToArray(),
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
            if (restored.OwnsRelic(relic) || !restored.TryApplyRelic(relic.Effect, cards)) return false;
            restored.ownedRelics.Add(relic);
            restored.relicPurchases.Add(purchase);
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

    public Rank GetEffectiveRank(CardInstance card) => cardRanks.GetEffectiveRank(card);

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

    internal bool TryBuyRelic(RelicDataSO relic, IReadOnlyList<CardInstance> selectedCards)
    {
        if (relic == null || string.IsNullOrWhiteSpace(relic.RelicId) || OwnsRelic(relic)
            || relic.ShopPrice < 0 || relic.ShopPrice > Gold)
        {
            return false;
        }

        if (!TryApplyRelic(relic.Effect, selectedCards))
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
        ownedRelics.Add(relic);
        relicPurchases.Add(new RunCheckpoint.RelicPurchase { relicId = relic.RelicId, cardIndices = affectedCards });
        return true;
    }

    private bool TryApplyRelic(RelicEffectSO effect, IReadOnlyList<CardInstance> selectedCards) => effect switch
    {
        SummonStatEffectSO => true,
        SuitSealEffectSO seal => suitSeals.TryApply(PlayerDeck, selectedCards, seal),
        CardRankEffectSO rank => selectedCards?.Count == CardRankRelics.RequiredCardCount
            && selectedCards.All(card => TryPreviewRankChange(card, rank, out _))
            && cardRanks.TryApply(PlayerDeck, selectedCards, rank),
        _ => false
    };

    internal bool TryPreviewSummonPrimaryStat(UnitSummonCard card, out UnitStatBreakdown stat)
    {
        try
        {
            stat = OwnedUnit.PreviewPrimaryStat(card, SummonStatRelics.CalculateBonus(card, ownedRelics));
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
                SummonStatBonus bonus = SummonStatRelics.CalculateBonus(card, ownedRelics);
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

    internal bool TryGrantGold(int amount)
    {
        if (amount < 0 || amount > int.MaxValue - Gold)
        {
            return false;
        }

        Gold += amount;
        return true;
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
