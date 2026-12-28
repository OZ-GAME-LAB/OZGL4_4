public readonly struct UnitStatusEntry
{
    public UnitStatusEntry(StatusEffect effect, float power, int rounds)
    {
        Effect = effect;
        Power = power;
        Rounds = rounds;
    }

    public StatusEffect Effect { get; }
    public float Power { get; }
    public int Rounds { get; }
}
