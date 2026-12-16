using System;
using BlackjackRoguelike.Relics;

public sealed class OwnedUnit
{
    public Guid InstanceId { get; } = Guid.NewGuid();
    public string UnitTypeId { get; }
    public UnitSummonCard SummonCard { get; }
    public int Strength { get; private set; }
    public int Agility { get; private set; }
    public int Intelligence { get; private set; }
    public int Luck { get; private set; }

    internal OwnedUnit(UnitSummonCard card, SummonStatBonus bonus = default)
    {
        SummonCard = card;
        Strength = bonus.Strength;
        Agility = bonus.Agility;
        Intelligence = bonus.Intelligence;
        Luck = bonus.Luck;
        int value = card.SummonValue;
        switch (card.Suit)
        {
            case UnitSummonCard.CardSuit.Hearts:
                UnitTypeId = "warrior";
                Strength = checked(Strength + value);
                break;
            case UnitSummonCard.CardSuit.Spades:
                UnitTypeId = "archer";
                Agility = checked(Agility + value);
                break;
            case UnitSummonCard.CardSuit.Diamonds:
                UnitTypeId = "mage";
                Intelligence = checked(Intelligence + value);
                break;
            case UnitSummonCard.CardSuit.Clubs:
                UnitTypeId = "rogue";
                Luck = checked(Luck + value);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(card));
        }
    }

    internal bool TryApplyAbsorption(OwnedUnit material)
    {
        long strength = (long)Strength + material.Strength;
        long agility = (long)Agility + material.Agility;
        long intelligence = (long)Intelligence + material.Intelligence;
        long luck = (long)Luck + material.Luck;
        if (strength > int.MaxValue || agility > int.MaxValue
            || intelligence > int.MaxValue || luck > int.MaxValue)
        {
            return false;
        }

        Strength = (int)strength;
        Agility = (int)agility;
        Intelligence = (int)intelligence;
        Luck = (int)luck;
        return true;
    }
}
