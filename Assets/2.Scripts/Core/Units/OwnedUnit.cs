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
        int value = card.SummonValue;
        UnitTypeId = suit switch
        {
            UnitSummonCard.CardSuit.Hearts => "warrior",
            UnitSummonCard.CardSuit.Spades => "archer",
            UnitSummonCard.CardSuit.Diamonds => "mage",
            UnitSummonCard.CardSuit.Clubs => "rogue",
            _ => throw new ArgumentOutOfRangeException(nameof(card))
        };
        StrengthBreakdown = new UnitStatBreakdown(suit == UnitSummonCard.CardSuit.Hearts ? value : 0, 0, bonus.Strength);
        AgilityBreakdown = new UnitStatBreakdown(suit == UnitSummonCard.CardSuit.Spades ? value : 0, 0, bonus.Agility);
        IntelligenceBreakdown = new UnitStatBreakdown(suit == UnitSummonCard.CardSuit.Diamonds ? value : 0, 0, bonus.Intelligence);
        LuckBreakdown = new UnitStatBreakdown(suit == UnitSummonCard.CardSuit.Clubs ? value : 0, 0, bonus.Luck);
    }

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
