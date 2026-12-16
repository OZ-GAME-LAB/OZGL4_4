using System;

public sealed class OwnedUnit
{
    public Guid InstanceId { get; } = Guid.NewGuid();
    public string UnitTypeId { get; }
    public UnitSummonCard SummonCard { get; }
    public int Strength { get; private set; }
    public int Agility { get; private set; }
    public int Intelligence { get; private set; }
    public int Luck { get; private set; }

    internal OwnedUnit(UnitSummonCard card)
    {
        SummonCard = card;
        int value = card.SummonValue;
        switch (card.Suit)
        {
            case UnitSummonCard.CardSuit.Hearts:
                UnitTypeId = "warrior";
                Strength = value;
                break;
            case UnitSummonCard.CardSuit.Spades:
                UnitTypeId = "archer";
                Agility = value;
                break;
            case UnitSummonCard.CardSuit.Diamonds:
                UnitTypeId = "mage";
                Intelligence = value;
                break;
            case UnitSummonCard.CardSuit.Clubs:
                UnitTypeId = "rogue";
                Luck = value;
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
