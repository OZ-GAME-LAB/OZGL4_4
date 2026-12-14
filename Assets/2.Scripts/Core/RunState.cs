using System;
using System.Collections.Generic;

public sealed class RunState
{
    private readonly List<OwnedUnit> ownedUnits = new List<OwnedUnit>();

    public int RoundNumber { get; private set; } = 1;
    public int Chips { get; private set; }
    public int Gold { get; private set; }
    public IReadOnlyList<OwnedUnit> OwnedUnits { get; }

    internal event Action<OwnedUnit, Guid> UnitAbsorbed;

    internal RunState(int startingChips, int startingGold)
    {
        Chips = startingChips;
        Gold = startingGold;
        OwnedUnits = ownedUnits.AsReadOnly();
    }

    internal Guid AddUnit(UnitDefinition definition)
    {
        var unit = new OwnedUnit(definition);
        ownedUnits.Add(unit);
        return unit.InstanceId;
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

            if (!UnitDefinition.TryCreateSummon(card, out OwnedUnit unit))
            {
                return false;
            }

            summonedUnits.Add(unit);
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

    internal bool TryGetBattleUnitStats(Guid instanceId, out BattleUnitStats stats)
    {
        OwnedUnit unit = ownedUnits.Find(ownedUnit => ownedUnit.InstanceId == instanceId);
        stats = unit == null ? default : unit.CreateBattleStats();
        return unit != null;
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
