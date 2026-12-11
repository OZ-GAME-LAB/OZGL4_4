using System;
using UnityEngine;

/// <summary>
/// 전투에 나오는 유닛 한 기의 ID, 직업, 전투 수치. 아군과 적이 함께 사용
/// 아군은 코어 유닛의 주스탯을 CombatValueCalculator로 바꿔서 만든다.
/// </summary>
[Serializable]
public struct BattleUnitData
{
    [SerializeField] private string id;
    [SerializeField] private string unitTypeId;

    [Header("전투 수치")]
    [SerializeField] private int maxHealth;
    [SerializeField] private int attack;
    [SerializeField] private int defense;
    [SerializeField] private int speed;

    [Tooltip("단위: %")]
    [SerializeField] private float critChance;
    [Tooltip("단위: % (150이면 1.5배)")]
    [SerializeField] private float critDamage;

    [Header("마법사만 사용")]
    [SerializeField] private int magicAttack;
    [Tooltip("단위: %")]
    [SerializeField] private float skillPower;

    public BattleUnitData(string id, string unitTypeId, int maxHealth, int attack, int defense, int speed,
        float critChance, float critDamage, int magicAttack, float skillPower)
    {
        this.id = id;
        this.unitTypeId = unitTypeId;
        this.maxHealth = maxHealth;
        this.attack = attack;
        this.defense = defense;
        this.speed = speed;
        this.critChance = critChance;
        this.critDamage = critDamage;
        this.magicAttack = magicAttack;
        this.skillPower = skillPower;
    }

    public readonly string Id { get { return id; } }
    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly int MaxHealth { get { return maxHealth; } }
    public readonly int Attack { get { return attack; } }
    public readonly int Defense { get { return defense; } }
    public readonly int Speed { get { return speed; } }
    public readonly float CritChance { get { return critChance; } }
    public readonly float CritDamage { get { return critDamage; } }
    public readonly int MagicAttack { get { return magicAttack; } }
    public readonly float SkillPower { get { return skillPower; } }
}
