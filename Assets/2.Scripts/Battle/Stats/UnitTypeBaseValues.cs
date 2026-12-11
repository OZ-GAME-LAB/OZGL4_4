using System;
using UnityEngine;

/// <summary>
/// 직업 하나의 기본 수치. 주스탯이 0이어도 갖는 값
/// </summary>
[Serializable]
public struct UnitTypeBaseValues
{
    [Tooltip("코어가 쓰는 직업 ID와 똑같이 적는다. (예: warrior)")]
    [SerializeField] private string unitTypeId;
    [SerializeField] private float health;
    [SerializeField] private float attack;
    [SerializeField] private float speed;

    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly float Health { get { return health; } }
    public readonly float Attack { get { return attack; } }
    public readonly float Speed { get { return speed; } }
}
