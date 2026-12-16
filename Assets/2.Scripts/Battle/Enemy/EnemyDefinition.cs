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

    [Header("행동")]
    [Tooltip("적 차례에 무엇을 할지 고르는 AI. 비어 있으면 적을 만들지 않는다")]
    [SerializeField] private EnemyBehaviour behaviour;
    [Tooltip("쓸 수 있는 스킬. 비우면 스킬 없음")]
    [SerializeField] private BattleSkill skill;
    [Tooltip("고유 능력. 능력 시스템이 생기기 전까지는 쓰지 않는다")]
    [SerializeField] private EnemyAbility[] abilities = new EnemyAbility[0];

    public string UnitTypeId { get { return unitTypeId; } }
    public int MaxHealth { get { return maxHealth; } }
    public EnemyBehaviour Behaviour { get { return behaviour; } }
    public IReadOnlyList<EnemyAbility> Abilities { get { return abilities; } }

    public BattleUnitData CreateUnitData(string id)
    {
        return new BattleUnitData(
            id: id,
            unitTypeId: unitTypeId,
            displayName: displayName,
            maxHealth: maxHealth,
            attack: attack,
            defense: defense,
            speed: speed,
            critChance: critChance,
            critDamage: critDamage,
            magicAttack: magicAttack,
            skillPower: skillPower,
            shield: shield,
            skill: skill);
    }
}
