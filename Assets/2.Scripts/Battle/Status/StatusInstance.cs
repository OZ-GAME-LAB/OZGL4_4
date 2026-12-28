public readonly struct StatusInstance
{
    public StatusInstance(StatusEffect effect, float power, int rounds)
    {
        Effect = effect;
        Power = power;
        Rounds = rounds;
    }

    public StatusEffect Effect { get; }
    public float Power { get; }
    public int Rounds { get; }

    public StatusInstance WithPower(float power)
    {
        return new StatusInstance(Effect, power, Rounds);
    }

    public StatusInstance WithRounds(int rounds)
    {
        return new StatusInstance(Effect, Power, rounds);
    }
}
