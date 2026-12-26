using System;
using UnityEngine;

[Serializable]
public struct BattleUnitData
{
    [SerializeField] private string id;
    [SerializeField] private string unitTypeId;
    [Tooltip("화면에 보일 이름. 아군은 직업 이름, 적은 몬스터 이름")]
    [SerializeField] private string displayName;
    [SerializeField] private CombatStats stats;

    [Tooltip("비어 있으면 스킬 없음")]
    [SerializeField] private BattleSkill[] skills;

    public BattleUnitData(string id, string unitTypeId, string displayName, CombatStats stats, BattleSkill skill)
        : this(id, unitTypeId, displayName, stats, skill == null ? Array.Empty<BattleSkill>() : new[] { skill })
    {
    }

    public BattleUnitData(string id, string unitTypeId, string displayName, CombatStats stats, BattleSkill[] skills)
    {
        this.id = id;
        this.unitTypeId = unitTypeId;
        this.displayName = displayName;
        this.stats = stats;
        this.skills = skills;
    }

    public readonly string Id { get { return id; } }
    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly string DisplayName { get { return displayName; } }
    public readonly CombatStats Stats { get { return stats; } }
    public readonly int MaxHealth { get { return stats.MaxHealth; } }
    public readonly int Attack { get { return stats.Attack; } }
    public readonly int Defense { get { return stats.Defense; } }
    public readonly int Speed { get { return stats.Speed; } }
    public readonly float CritChance { get { return stats.CritChance; } }
    public readonly float CritDamage { get { return stats.CritDamage; } }
    public readonly int Shield { get { return stats.Shield; } }
    public readonly int MagicAttack { get { return stats.MagicAttack; } }
    public readonly float SkillPower { get { return stats.SkillPower; } }
    public readonly BattleSkill Skill { get { return SkillCount > 0 ? skills[0] : null; } }
    public readonly int SkillCount { get { return skills != null ? skills.Length : 0; } }

    public readonly BattleSkill GetSkill(int index)
    {
        return skills[index];
    }
}
