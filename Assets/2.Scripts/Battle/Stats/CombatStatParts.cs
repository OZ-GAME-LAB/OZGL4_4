// 전투 수치가 어느 주스탯에서 왔는지. 한 주스탯만 올리는 수치는 값만 적는다.
public readonly struct CombatStatParts
{
    public CombatStatParts(StatParts maxHealth, StatParts attack, StatParts defense, StatParts speed, StatParts shield,
        float critChance, float critDamageBonus, StatParts magicAttack, float skillPower)
    {
        MaxHealth = maxHealth;
        Attack = attack;
        Defense = defense;
        Speed = speed;
        Shield = shield;
        CritChance = critChance;
        CritDamageBonus = critDamageBonus;
        MagicAttack = magicAttack;
        SkillPower = skillPower;
    }

    public StatParts MaxHealth { get; }
    public StatParts Attack { get; }
    public StatParts Defense { get; }
    public StatParts Speed { get; }
    public StatParts Shield { get; }
    public float CritChance { get; } // 민첩
    public float CritDamageBonus { get; } // 행운
    public StatParts MagicAttack { get; }
    public float SkillPower { get; } // 지능
}
