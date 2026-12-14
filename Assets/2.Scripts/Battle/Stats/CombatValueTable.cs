using UnityEngine;

/// <summary>
/// 주스탯을 전투 수치로 바꿀 때 쓰는 설정표.
/// </summary>
[CreateAssetMenu(fileName = "CombatValueTable", menuName = "Battle/Combat Value Table")]
public class CombatValueTable : ScriptableObject
{
    [Header("직업별 기본 수치")]
    [SerializeField] private UnitTypeBaseValues[] unitTypes;

    [Header("힘 1당")]
    [SerializeField] private float healthPerStrength;
    [SerializeField] private float attackPerStrength;
    [SerializeField] private float defensePerStrength;

    [Header("민첩 1당")]
    [SerializeField] private float attackPerAgility;
    [Tooltip("단위: %")]
    [SerializeField] private float critChancePerAgility;
    [SerializeField] private float speedPerAgility;

    [Header("지능 1당")]
    [SerializeField] private float magicAttackPerIntelligence;
    [Tooltip("단위: %")]
    [SerializeField] private float skillPowerPerIntelligence;
    [SerializeField] private float speedPerIntelligence;

    [Header("행운 1당")]
    [SerializeField] private float attackPerLuck;
    [Tooltip("단위: %")]
    [SerializeField] private float critDamagePerLuck;
    [SerializeField] private float speedPerLuck;

    [Header("치명타")]
    [Tooltip("치명타 확률의 최댓값. 넘는 부분은 버린다. 단위: %")]
    [SerializeField] private float maxCritChance;
    [Tooltip("행운이 0일 때의 치명타 피해. 150이면 1.5배. 단위: %")]
    [SerializeField] private float baseCritDamage;

    public float HealthPerStrength { get { return healthPerStrength; } }
    public float AttackPerStrength { get { return attackPerStrength; } }
    public float DefensePerStrength { get { return defensePerStrength; } }

    public float AttackPerAgility { get { return attackPerAgility; } }
    public float CritChancePerAgility { get { return critChancePerAgility; } }
    public float SpeedPerAgility { get { return speedPerAgility; } }

    public float MagicAttackPerIntelligence { get { return magicAttackPerIntelligence; } }
    public float SkillPowerPerIntelligence { get { return skillPowerPerIntelligence; } }
    public float SpeedPerIntelligence { get { return speedPerIntelligence; } }

    public float AttackPerLuck { get { return attackPerLuck; } }
    public float CritDamagePerLuck { get { return critDamagePerLuck; } }
    public float SpeedPerLuck { get { return speedPerLuck; } }

    public float MaxCritChance { get { return maxCritChance; } }
    public float BaseCritDamage { get { return baseCritDamage; } }

    public bool TryGetBaseValues(string unitTypeId, out UnitTypeBaseValues baseValues)
    {
        for (int i = 0; i < unitTypes.Length; i++)
        {
            if (unitTypes[i].UnitTypeId == unitTypeId)
            {
                baseValues = unitTypes[i];
                return true;
            }
        }

        Debug.LogError($"설정표에 기본 수치가 없는 직업: {unitTypeId}", this);
        baseValues = default;
        return false;
    }
}
