using System;
using UnityEngine;

/// <summary>
/// 전투에 나오는 유닛 한 기의 ID와 전투 수치. 아군과 적이 함께 사용
/// 아군은 코어가 계산한 값이 들어온다.
/// [주의] 코어 담당자와 맞추기
/// </summary>
[Serializable]
public struct BattleUnitData
{
    [SerializeField] private int id;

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

    public readonly int Id { get { return id; } }
    public readonly int MaxHealth { get { return maxHealth; } }
    public readonly int Attack { get { return attack; } }
    public readonly int Defense { get { return defense; } }
    public readonly int Speed { get { return speed; } }
    public readonly float CritChance { get { return critChance; } }
    public readonly float CritDamage { get { return critDamage; } }
    public readonly int MagicAttack { get { return magicAttack; } }
    public readonly float SkillPower { get { return skillPower; } }
}
