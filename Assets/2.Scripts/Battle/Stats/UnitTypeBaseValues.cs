using System;
using UnityEngine;

[Serializable]
public struct UnitTypeBaseValues
{
    [Tooltip("코어가 쓰는 직업 ID와 똑같이 적는다. (예: warrior)")]
    [SerializeField] private string unitTypeId;
    [SerializeField] private float health;
    [SerializeField] private float attack;
    [SerializeField] private float speed;

    [Header("쉴드 = 기본 + 힘 × 계수 + 민첩 × 계수")]
    [SerializeField] private float shield;
    [SerializeField] private float shieldPerStrength;
    [SerializeField] private float shieldPerAgility;

    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly float Health { get { return health; } }
    public readonly float Attack { get { return attack; } }
    public readonly float Speed { get { return speed; } }
    public readonly float Shield { get { return shield; } }
    public readonly float ShieldPerStrength { get { return shieldPerStrength; } }
    public readonly float ShieldPerAgility { get { return shieldPerAgility; } }
}
