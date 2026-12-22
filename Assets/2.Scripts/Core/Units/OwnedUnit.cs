using System;
using BlackjackRoguelike.Relics;

public sealed class OwnedUnit
{
    public Guid InstanceId { get; } = Guid.NewGuid();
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
        SummonCard = card;
        var suit = card.Suit;
        UnitTypeId = GetUnitTypeId(suit);
        StrengthBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Hearts, bonus.Strength);
        AgilityBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Spades, bonus.Agility);
        IntelligenceBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Diamonds, bonus.Intelligence);
        LuckBreakdown = BuildSummonStat(card, UnitSummonCard.CardSuit.Clubs, bonus.Luck);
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
