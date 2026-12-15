using System;

public sealed class OwnedUnit
{
    private readonly int fixedBaseAttack;
    private readonly int fixedBaseMaxHealth;

    public Guid InstanceId { get; } = Guid.NewGuid();
    public string UnitTypeId { get; }
    public UnitSummonCard? SummonCard { get; }
    public int Strength { get; private set; }
    public int Agility { get; private set; }
    public int Intelligence { get; private set; }
    public int Luck { get; private set; }

    public int BaseAttack { get; }
    public int BaseMaxHealth { get; }
    public int AttackBonus => BattleUnitStats.RoundAttack(ExactAttack) - BaseAttack;
    public int MaxHealthBonus => (int)CalculateMaxHealth(Strength) - BaseMaxHealth;

    private decimal ExactAttack => CalculateAttack(Strength, Agility, Luck);

    internal OwnedUnit(UnitDefinition definition)
        : this(definition.UnitTypeId, definition.BaseAttack, definition.BaseMaxHealth, null)
    {
    }

    internal OwnedUnit(string unitTypeId, int fixedBaseAttack, int fixedBaseMaxHealth, UnitSummonCard? summonCard)
    {
        UnitTypeId = unitTypeId;
        SummonCard = summonCard;
        this.fixedBaseAttack = fixedBaseAttack;
        this.fixedBaseMaxHealth = fixedBaseMaxHealth;
        if (summonCard is UnitSummonCard card)
        {
            int value = card.SummonValue;
            switch (card.Suit)
            {
                case UnitSummonCard.CardSuit.Hearts:
                    Strength = value;
                    break;
                case UnitSummonCard.CardSuit.Spades:
                    Agility = value;
                    break;
                case UnitSummonCard.CardSuit.Diamonds:
                    Intelligence = value;
                    break;
                case UnitSummonCard.CardSuit.Clubs:
                    Luck = value;
                    break;
            }
        }

        BaseAttack = BattleUnitStats.RoundAttack(ExactAttack);
        BaseMaxHealth = (int)CalculateMaxHealth(Strength);
    }

    internal bool TryApplyAbsorption(OwnedUnit material)
    {
        long strength = (long)Strength + material.Strength;
        long agility = (long)Agility + material.Agility;
        long intelligence = (long)Intelligence + material.Intelligence;
        long luck = (long)Luck + material.Luck;
        if (CalculateAttack(strength, agility, luck) > int.MaxValue
            || CalculateMagicAttack(intelligence) > int.MaxValue
            || CalculateMaxHealth(strength) > int.MaxValue)
        {
            return false;
        }

        Strength = (int)strength;
        Agility = (int)agility;
        Intelligence = (int)intelligence;
        Luck = (int)luck;
        return true;
    }

    internal BattleUnitStats CreateBattleStats()
    {
        return new BattleUnitStats(InstanceId, ExactAttack, (int)CalculateMagicAttack(Intelligence),
            (int)CalculateMaxHealth(Strength));
    }

    private decimal CalculateAttack(long strength, long agility, long luck)
        => fixedBaseAttack + strength + agility * 2 + luck * 2.5m;

    private static long CalculateMagicAttack(long intelligence) => intelligence * 2;

    private long CalculateMaxHealth(long strength)
        => fixedBaseMaxHealth + strength * 10;
}
