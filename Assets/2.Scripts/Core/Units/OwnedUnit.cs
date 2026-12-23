using System;
using BlackjackRoguelike.Relics;

public sealed class OwnedUnit
{
    public Guid InstanceId { get; }
    public string UnitTypeId { get; }
    public UnitSummonCard SummonCard { get; }
    public int Strength => StrengthBreakdown.Total;
    public int Agility => AgilityBreakdown.Total;
    public int Intelligence => IntelligenceBreakdown.Total;
    public int Luck => LuckBreakdown.Total;
    public UnitStatBreakdown StrengthBreakdown { get; private set; }
    public UnitStatBreakdown AgilityBreakdown { get; private set; }
    public UnitStatBreakdown IntelligenceBreakdown { get; private set; }
    public UnitStatBreakdown LuckBreakdown { get; private set; }

    internal OwnedUnit(UnitSummonCard card, SummonStatBonus bonus = default)
    {
        InstanceId = Guid.NewGuid();
        SummonCard = card;
        var suit = card.Suit;
        UnitTypeId = GetUnitTypeId(suit);
        StrengthBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Hearts, bonus.Strength);
        AgilityBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Spades, bonus.Agility);
        IntelligenceBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Diamonds, bonus.Intelligence);
        LuckBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Clubs, bonus.Luck);
    }

    private OwnedUnit(Guid id, UnitSummonCard card, RunCheckpoint.UnitEntry entry)
    {
        InstanceId = id;
        SummonCard = card;
        UnitTypeId = GetUnitTypeId(card.Suit);
        StrengthBreakdown = entry.strength.Restore(card.Suit == UnitSummonCard.CardSuit.Hearts ? card.SummonValue : 0);
        AgilityBreakdown = entry.agility.Restore(card.Suit == UnitSummonCard.CardSuit.Spades ? card.SummonValue : 0);
        IntelligenceBreakdown = entry.intelligence.Restore(card.Suit == UnitSummonCard.CardSuit.Diamonds ? card.SummonValue : 0);
        LuckBreakdown = entry.luck.Restore(card.Suit == UnitSummonCard.CardSuit.Clubs ? card.SummonValue : 0);
    }

    internal RunCheckpoint.UnitEntry CaptureCheckpoint() => new RunCheckpoint.UnitEntry
    {
        id = InstanceId.ToString(),
        suit = SummonCard.Suit,
        rank = SummonCard.Rank,
        lowAce = SummonCard.Rank == UnitSummonCard.CardRank.Ace && SummonCard.SummonValue == 1,
        blackjackPercent = SummonCard.BlackjackStatPercent,
        strength = new RunCheckpoint.StatEntry(StrengthBreakdown),
        agility = new RunCheckpoint.StatEntry(AgilityBreakdown),
        intelligence = new RunCheckpoint.StatEntry(IntelligenceBreakdown),
        luck = new RunCheckpoint.StatEntry(LuckBreakdown)
    };

    internal static OwnedUnit RestoreCheckpoint(RunCheckpoint.UnitEntry entry)
    {
        if (entry == null || !Guid.TryParse(entry.id, out Guid id) || id == Guid.Empty)
        {
            return null;
        }
        var card = new UnitSummonCard(entry.suit, entry.rank, entry.lowAce, entry.blackjackPercent);
        return card.IsValid ? new OwnedUnit(id, card, entry) : null;
    }

    internal static UnitStatBreakdown PreviewPrimaryStat(UnitSummonCard card, SummonStatBonus bonus)
    {
        int relicBonus = card.Suit switch
        {
            UnitSummonCard.CardSuit.Hearts => bonus.Strength,
            UnitSummonCard.CardSuit.Spades => bonus.Agility,
            UnitSummonCard.CardSuit.Diamonds => bonus.Intelligence,
            UnitSummonCard.CardSuit.Clubs => bonus.Luck,
            _ => throw new ArgumentOutOfRangeException(nameof(card))
        };
        return BuildSummonStat(card, card.Suit, relicBonus);
    }

    private static UnitStatBreakdown BuildSummonStat(UnitSummonCard card, UnitSummonCard.CardSuit statSuit, int relicBonus)
    {
        if (card.Suit != statSuit)
        {
            return new UnitStatBreakdown(0, 0, relicBonus);
        }

        int baseValue = card.SummonValue;
        int afterRelics = checked(baseValue + relicBonus);
        int percent = card.BlackjackStatPercent;
        // Round the magnitude up so a nonzero result is visible on low-value cards.
        int adjustment = checked((int)(Math.Sign(percent) * Math.Ceiling(afterRelics * Math.Abs((decimal)percent) / 100m)));
        return new UnitStatBreakdown(baseValue, 0, relicBonus, adjustment);
    }

    internal static string GetUnitTypeId(UnitSummonCard.CardSuit suit) => suit switch
    {
        UnitSummonCard.CardSuit.Hearts => "warrior",
        UnitSummonCard.CardSuit.Spades => "archer",
        UnitSummonCard.CardSuit.Diamonds => "mage",
        UnitSummonCard.CardSuit.Clubs => "rogue",
        _ => throw new ArgumentOutOfRangeException(nameof(suit))
    };

    internal bool TryApplyAbsorption(OwnedUnit material)
    {
        try
        {
            var strength = StrengthBreakdown.Absorb(material.StrengthBreakdown);
            var agility = AgilityBreakdown.Absorb(material.AgilityBreakdown);
            var intelligence = IntelligenceBreakdown.Absorb(material.IntelligenceBreakdown);
            var luck = LuckBreakdown.Absorb(material.LuckBreakdown);
            StrengthBreakdown = strength;
            AgilityBreakdown = agility;
            IntelligenceBreakdown = intelligence;
            LuckBreakdown = luck;
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }
}
