using System;

public sealed class OwnedUnit
{
    private readonly int fixedBaseAttack;
    private readonly int fixedBaseMaxHealth;
    private readonly int absorptionAttackGrant;
    private readonly int absorptionMaxHealthGrant;
    private int fixedAttackBonus;
    private int fixedMaxHealthBonus;

    public Guid InstanceId { get; } = Guid.NewGuid();
    public string UnitTypeId { get; }
    public UnitSummonCard? SummonCard { get; }
    public int Strength { get; private set; }
    public int Agility { get; private set; }
    public int Intelligence { get; private set; }
    public int Luck { get; private set; }

    // 주스탯 환산 후 한 번만 더하는 고정 보너스이며, 연쇄 흡수로 물려받은 값도 포함한다.
    public int FixedAttackBonus => fixedAttackBonus;
    public int FixedMaxHealthBonus => fixedMaxHealthBonus;

    public int BaseAttack { get; }
    public int BaseMaxHealth { get; }
    public int AttackBonus => BattleUnitStats.RoundAttack(ExactAttack) - BaseAttack;
    public int MaxHealthBonus => (int)CalculateMaxHealth(Strength, fixedMaxHealthBonus) - BaseMaxHealth;

    private decimal ExactAttack => CalculateAttack(Strength, Agility, Luck, fixedAttackBonus);

    internal OwnedUnit(UnitDefinition definition)
        : this(definition.UnitTypeId, definition.BaseAttack, definition.BaseMaxHealth, null)
    {
        absorptionAttackGrant = definition.AbsorptionAttackGrant;
        absorptionMaxHealthGrant = definition.AbsorptionMaxHealthGrant;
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
        BaseMaxHealth = (int)CalculateMaxHealth(Strength, fixedMaxHealthBonus);
    }

    internal bool TryApplyAbsorption(OwnedUnit material)
    {
        long strength = (long)Strength + material.Strength;
        long agility = (long)Agility + material.Agility;
        long intelligence = (long)Intelligence + material.Intelligence;
        long luck = (long)Luck + material.Luck;
        long attackBonus = (long)fixedAttackBonus + material.fixedAttackBonus + material.absorptionAttackGrant;
        long maxHealthBonus = (long)fixedMaxHealthBonus + material.fixedMaxHealthBonus + material.absorptionMaxHealthGrant;
        if (CalculateAttack(strength, agility, luck, attackBonus) > int.MaxValue
            || CalculateMagicAttack(intelligence) > int.MaxValue
            || CalculateMaxHealth(strength, maxHealthBonus) > int.MaxValue)
        {
            return false;
        }

        Strength = (int)strength;
        Agility = (int)agility;
        Intelligence = (int)intelligence;
        Luck = (int)luck;
        fixedAttackBonus = (int)attackBonus;
        fixedMaxHealthBonus = (int)maxHealthBonus;
        return true;
    }

    internal BattleUnitStats CreateBattleStats()
    {
        return new BattleUnitStats(InstanceId, ExactAttack, (int)CalculateMagicAttack(Intelligence),
            (int)CalculateMaxHealth(Strength, fixedMaxHealthBonus));
    }

    private decimal CalculateAttack(long strength, long agility, long luck, long fixedBonus)
        => fixedBaseAttack + fixedBonus + strength + agility * 2 + luck * 2.5m;

    private static long CalculateMagicAttack(long intelligence) => intelligence * 2;

    private long CalculateMaxHealth(long strength, long fixedBonus)
        => fixedBaseMaxHealth + fixedBonus + strength * 10;
}
