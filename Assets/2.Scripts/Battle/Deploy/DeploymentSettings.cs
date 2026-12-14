using UnityEngine;

[CreateAssetMenu(fileName = "DeploymentSettings", menuName = "Battle/Deployment Settings")]
public class DeploymentSettings : ScriptableObject
{
    [Tooltip("유물이나 업그레이드가 없을 때 놓을 수 있는 최대 유닛 수")]
    [Min(1)]
    [SerializeField] private int baseMaxUnits = 3;

    public int BaseMaxUnits { get { return baseMaxUnits; } }
}
