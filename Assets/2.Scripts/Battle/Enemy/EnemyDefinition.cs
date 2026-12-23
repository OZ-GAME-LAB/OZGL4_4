using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyDefinition", menuName = "Battle/Enemy Definition")]
public class EnemyDefinition : ScriptableObject
{
    [Tooltip("코어가 쓰는 직업 ID와 똑같이 적는다. (예: warrior)")]
    [SerializeField] private string unitTypeId;
    [Tooltip("화면에 보일 몬스터 이름 (예: 고블린 대장)")]
    [SerializeField] private string displayName;

    [Header("전투 수치")]
    [SerializeField] private CombatStats stats;

    [Header("행동")]
    [Tooltip("적 차례에 무엇을 할지 고르는 AI. 비어 있으면 적을 만들지 않는다")]
    [SerializeField] private EnemyBehaviour behaviour;
    [Tooltip("몬스터 고유 스킬. 비우면 직업 스킬을 쓴다")]
    [SerializeField] private BattleSkill skill;
    [Tooltip("위 스킬에 더해 쓰는 스킬. 쿨타임은 스킬마다 따로 센다")]
    [SerializeField] private BattleSkill[] extraSkills = Array.Empty<BattleSkill>();

    [Header("겉모습")]
    [Tooltip("전투 화면에 띄울 몸 프리팹 (Units/Enemies)")]
    [SerializeField] private UnitMotionAnimator body;

    public string UnitTypeId { get { return unitTypeId; } }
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
