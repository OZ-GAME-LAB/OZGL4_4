public readonly struct UnitStatusEntry
{
    public UnitStatusEntry(StatusEffect effect, int rounds)
    {
        Effect = effect;
        Rounds = rounds;
    }

    public StatusEffect Effect { get; }
    public int Rounds { get; }
}
