using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;

public sealed class RunState
{
    private readonly List<OwnedUnit> ownedUnits = new List<OwnedUnit>();
    private readonly List<RelicDataSO> ownedRelics = new List<RelicDataSO>();
    private readonly SuitSealRelic suitSeals = new SuitSealRelic();
    private readonly List<(string UnitId, GridPosition Slot)> startingFormation = new();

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

    public Suit GetEffectiveSuit(CardInstance card) => suitSeals.GetEffectiveSuit(card);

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

        bool applied = relic.Effect switch
        {
            SummonStatEffectSO => true,
            SuitSealEffectSO seal => suitSeals.TryApply(PlayerDeck, selectedCards, seal),
            _ => false
        };
        if (!applied)
        {
            return false;
        }

        Gold -= relic.ShopPrice;
        ownedRelics.Add(relic);
        return true;
    }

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
