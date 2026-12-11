using System;

public readonly struct BattleUnitStats
{
    public Guid InstanceId { get; }
    public int Attack => RoundAttack(ExactAttack);
    public decimal ExactAttack { get; }
    public int MagicAttack { get; }
    public int MaxHealth { get; }

    internal BattleUnitStats(Guid instanceId, decimal exactAttack, int magicAttack, int maxHealth)
    {
        InstanceId = instanceId;
        ExactAttack = exactAttack;
        MagicAttack = magicAttack;
        MaxHealth = maxHealth;
    }

    internal static int RoundAttack(decimal attack) => (int)Math.Round(attack, MidpointRounding.AwayFromZero);
}
