using System;
using UnityEngine;

// 전투 수치 묶음 (아군은 주스탯으로 계산, 몬스터는 에셋에 적음)
[Serializable]
public struct CombatStats
{
    [SerializeField] private int maxHealth;
    [SerializeField] private int attack;
    [SerializeField] private int defense;
    [SerializeField] private int speed;

    [Tooltip("단위: %")]
    [SerializeField] private float critChance;
    [Tooltip("단위: % (150이면 1.5배)")]
    [SerializeField] private float critDamage;

    [Tooltip("라운드마다 새로 받는 쉴드")]
    [SerializeField] private int shield;

    [Header("마법사만 사용")]
    [SerializeField] private int magicAttack;
    [Tooltip("단위: %")]
    [SerializeField] private float skillPower;

    public CombatStats(int maxHealth, int attack, int defense, int speed,
        float critChance, float critDamage, int shield, int magicAttack, float skillPower)
    {
        this.maxHealth = maxHealth;
        this.attack = attack;
        this.defense = defense;
        this.speed = speed;
        this.critChance = critChance;
        this.critDamage = critDamage;
        this.shield = shield;
        this.magicAttack = magicAttack;
        this.skillPower = skillPower;
    }

    public readonly int MaxHealth { get { return maxHealth; } }
    public readonly int Attack { get { return attack; } }
    public readonly int Defense { get { return defense; } }
    public readonly int Speed { get { return speed; } }
    public readonly float CritChance { get { return critChance; } }
    public readonly float CritDamage { get { return critDamage; } }
    public readonly int Shield { get { return shield; } }
    public readonly int MagicAttack { get { return magicAttack; } }
    public readonly float SkillPower { get { return skillPower; } }
}
