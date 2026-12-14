using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private CombatValueTable combatValueTable;

    private BattleDeployment deployment;

    public BattleDeployment Deployment { get { return deployment; } }

    private void Awake()
    {
        CheckSetting(combatValueTable, nameof(combatValueTable));
    }

    public bool StartDeployment(IReadOnlyList<OwnedUnit> ownedUnits)
    {
        if (!HasAllSettings())
        {
            Debug.LogError("전투 설정이 빠져 있어서 배치를 시작할 수 없음", this);
            return false;
        }

        deployment = new BattleDeployment(ConvertOwnedUnits(ownedUnits));
        return true;
    }

    public void EndBattle()
    {
        deployment = null;
    }

    private List<BattleUnitData> ConvertOwnedUnits(IReadOnlyList<OwnedUnit> ownedUnits)
    {
        List<BattleUnitData> unitDatas = new List<BattleUnitData>(ownedUnits.Count);
        for (int i = 0; i < ownedUnits.Count; i++)
        {
            if (CombatValueCalculator.TryCalculate(ownedUnits[i], combatValueTable, out BattleUnitData data))
            {
                unitDatas.Add(data);
            }
        }

        return unitDatas;
    }

    private bool HasAllSettings()
    {
        return combatValueTable != null;
    }

    private void CheckSetting(ScriptableObject setting, string settingName)
    {
        if (setting == null)
        {
            Debug.LogError($"인스펙터에 전투 설정이 빠져 있음: {settingName}", this);
        }
    }
}
