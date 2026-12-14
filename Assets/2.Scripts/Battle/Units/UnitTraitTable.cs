using UnityEngine;

[CreateAssetMenu(fileName = "UnitTraitTable", menuName = "Battle/Unit Trait Table")]
public class UnitTraitTable : ScriptableObject
{
    [SerializeField] private UnitTraits[] unitTypes;

    public bool TryGetTraits(string unitTypeId, out UnitTraits traits)
    {
        for (int i = 0; i < unitTypes.Length; i++)
        {
            if (unitTypes[i].UnitTypeId == unitTypeId)
            {
                traits = unitTypes[i];
                return true;
            }
        }

        Debug.LogError($"특성 설정표에 없는 직업: {unitTypeId}", this);
        traits = default;
        return false;
    }
}
