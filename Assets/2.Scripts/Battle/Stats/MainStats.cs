public readonly struct MainStats
{
    public MainStats(int strength, int agility, int intelligence, int luck)
    {
        Strength = strength;
        Agility = agility;
        Intelligence = intelligence;
        Luck = luck;
    }

    public int Strength { get; }
    public int Agility { get; }
    public int Intelligence { get; }
    public int Luck { get; }
}
