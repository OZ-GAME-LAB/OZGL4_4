public readonly struct UnitStatBreakdown
{
    private readonly int baseValue;

    public int Total { get; }
    public int AbsorptionBonus { get; }
    public int RelicBonus { get; }
    public int BlackjackAdjustment { get; }

    internal UnitStatBreakdown(int baseValue, int absorptionBonus, int relicBonus, int blackjackAdjustment = 0)
    {
        this.baseValue = baseValue;
        Total = checked((int)((long)baseValue + absorptionBonus + relicBonus + blackjackAdjustment));
        AbsorptionBonus = absorptionBonus;
        RelicBonus = relicBonus;
        BlackjackAdjustment = blackjackAdjustment;
    }

    internal UnitStatBreakdown Absorb(UnitStatBreakdown material)
    {
        // 재료의 기본 스탯과 누적 흡수분은 흡수로, 유물로 얻었던 스탯은 유물로 유지한다.
        int absorption = checked((int)((long)AbsorptionBonus + material.baseValue + material.AbsorptionBonus));
        int relics = checked(RelicBonus + material.RelicBonus);
        int blackjack = checked(BlackjackAdjustment + material.BlackjackAdjustment);
        return new UnitStatBreakdown(baseValue, absorption, relics, blackjack);
    }
}
