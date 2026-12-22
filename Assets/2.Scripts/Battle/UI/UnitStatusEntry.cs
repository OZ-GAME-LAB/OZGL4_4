public enum UnitStatusKind
{
    CounterStance = 0,
    BonusShield = 1,
}

public readonly struct UnitStatusEntry
{
    public UnitStatusEntry(UnitStatusKind kind, int rounds)
    {
        Kind = kind;
        Rounds = rounds;
    }

    public UnitStatusKind Kind { get; }
    public int Rounds { get; }
}
