using UnityEngine;

[CreateAssetMenu(fileName = "DamageSettings", menuName = "Battle/Damage Settings")]
public class DamageSettings : ScriptableObject
{
    [Tooltip("방어력이 이 값과 같으면 피해가 절반이 된다.")]
    [Min(1)]
    [SerializeField] private int defenseConstant;
    [SerializeField] private int minDamage;

    public int DefenseConstant { get { return defenseConstant; } }
    public int MinDamage { get { return minDamage; } }
}
