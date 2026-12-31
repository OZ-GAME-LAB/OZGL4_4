using System;
using UnityEngine;

[Serializable]
public struct MainStatScaling
{
    [Tooltip("힘 1당 더하는 피해")]
    [Min(0)]
    [SerializeField] private float strength;
    [Tooltip("민첩 1당 더하는 피해")]
    [Min(0)]
    [SerializeField] private float agility;
    [Tooltip("지능 1당 더하는 피해")]
    [Min(0)]
    [SerializeField] private float intelligence;
    [Tooltip("행운 1당 더하는 피해")]
    [Min(0)]
    [SerializeField] private float luck;

    public readonly float GetDamage(MainStats stats)
    {
        return stats.Strength * strength + stats.Agility * agility
            + stats.Intelligence * intelligence + stats.Luck * luck;
    }
}
