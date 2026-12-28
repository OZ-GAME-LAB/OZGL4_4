using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyDefinition", menuName = "Battle/Enemy/Definition")]
public class EnemyDefinition : ScriptableObject
{
    [Tooltip("코어 직업 ID (예: warrior)")]
    [SerializeField] private string unitTypeId;
    [Tooltip("화면에 보일 이름")]
    [SerializeField] private string displayName;
    [Tooltip("한글 글꼴을 넣기 전까지 전투 화면에 보일 영어 이름")]
    [SerializeField] private string englishName;

    [Header("전투 수치")]
    [SerializeField] private CombatStats stats;

    [Header("행동")]
    [Tooltip("행동을 고르는 AI (필수)")]
    [SerializeField] private EnemyBehaviour behaviour;
    [Tooltip("비우면 직업 스킬")]
    [SerializeField] private BattleSkill skill;
    [Tooltip("추가 스킬")]
    [SerializeField] private BattleSkill[] extraSkills = Array.Empty<BattleSkill>();

    [Header("겉모습")]
    [Tooltip("몸 프리팹 (Units/Enemies)")]
    [SerializeField] private UnitMotionAnimator body;

    public string UnitTypeId { get { return unitTypeId; } }
    public string EnglishName { get { return englishName; } }
    public int MaxHealth { get { return stats.MaxHealth; } }
    public EnemyBehaviour Behaviour { get { return behaviour; } }
    public IReadOnlyList<BattleSkill> ExtraSkills { get { return extraSkills; } }
    public UnitMotionAnimator Body { get { return body; } }

    public BattleUnitData CreateUnitData(string id, BattleSkill jobSkill)
    {
        return new BattleUnitData(id, unitTypeId, displayName, stats, CreateSkillList(jobSkill));
    }

    private BattleSkill[] CreateSkillList(BattleSkill jobSkill)
    {
        BattleSkill mainSkill = skill != null ? skill : jobSkill;
        if (mainSkill == null)
        {
            return extraSkills;
        }

        BattleSkill[] skills = new BattleSkill[extraSkills.Length + 1];
        skills[0] = mainSkill;
        extraSkills.CopyTo(skills, 1);
        return skills;
    }
}
