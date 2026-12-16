using System;
using UnityEngine;

[Serializable]
public struct BattleUnitData
{
    [SerializeField] private string id;
    [SerializeField] private string unitTypeId;
    [Tooltip("화면에 보일 이름. 아군은 직업 이름, 적은 몬스터 이름")]
    [SerializeField] private string displayName;

    [Header("전투 수치")]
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

    [Header("스킬")]
    [Tooltip("비어 있으면 스킬 없음")]
    [SerializeField] private BattleSkill skill;

    public BattleUnitData(string id, string unitTypeId, string displayName, int maxHealth, int attack, int defense, int speed,
        float critChance, float critDamage, int magicAttack, float skillPower, int shield, BattleSkill skill)
    {
        this.id = id;
        this.unitTypeId = unitTypeId;
        this.displayName = displayName;
        this.maxHealth = maxHealth;
        this.attack = attack;
        this.defense = defense;
        this.speed = speed;
        this.critChance = critChance;
        this.critDamage = critDamage;
        this.magicAttack = magicAttack;
        this.skillPower = skillPower;
        this.shield = shield;
        this.skill = skill;
    }

    public readonly string Id { get { return id; } }
    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly string DisplayName { get { return displayName; } }
    public readonly int MaxHealth { get { return maxHealth; } }
    public readonly int Attack { get { return attack; } }
    public readonly int Defense { get { return defense; } }
    public readonly int Speed { get { return speed; } }
    public readonly float CritChance { get { return critChance; } }
    public readonly float CritDamage { get { return critDamage; } }
    public readonly int Shield { get { return shield; } }
    public readonly int MagicAttack { get { return magicAttack; } }
    public readonly float SkillPower { get { return skillPower; } }
    public readonly BattleSkill Skill { get { return skill; } }
}
