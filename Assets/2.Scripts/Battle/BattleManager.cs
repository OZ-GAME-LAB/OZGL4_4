using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private CombatValueTable combatValueTable;
    [SerializeField] private DamageSettings damageSettings;
    [SerializeField] private UnitTraitTable unitTraitTable;
    [SerializeField] private DeploymentSettings deploymentSettings;

    private BattleDeployment deployment;
    private BattleFlow flow;

    public event Action<BattleResult> BattleFinished;

    public BattleDeployment Deployment { get { return deployment; } }
    public BattleFlow Flow { get { return flow; } }

    public bool CanStartBattle
    {
        get
        {
            if (deployment == null || flow != null)
            {
                return false;
            }

            return deployment.CanStartBattle;
        }
    }

    private void Awake()
    {
        CheckSetting(combatValueTable, nameof(combatValueTable));
        CheckSetting(damageSettings, nameof(damageSettings));
        CheckSetting(unitTraitTable, nameof(unitTraitTable));
        CheckSetting(deploymentSettings, nameof(deploymentSettings));
    }

    public bool StartDeployment(IReadOnlyList<OwnedUnit> ownedUnits, int extraMaxUnits)
    {
        if (!HasAllSettings())
        {
            Debug.LogError("전투 설정이 빠져 있어서 배치를 시작할 수 없음", this);
            return false;
        }

        if (flow != null)
        {
            Debug.LogError("전투 중에는 배치를 시작할 수 없음", this);
            return false;
        }

        if (extraMaxUnits < 0)
        {
            Debug.LogError($"추가 배치 수가 음수라 배치를 시작할 수 없음: {extraMaxUnits}", this);
            return false;
        }

        int maxUnits = deploymentSettings.BaseMaxUnits + extraMaxUnits;
        deployment = new BattleDeployment(ConvertOwnedUnits(ownedUnits), maxUnits);
        return true;
    }

    public bool ApplyAbsorption(OwnedUnit updatedUnit, Guid materialId)
    {
        if (updatedUnit == null)
        {
            Debug.LogError("강화된 유닛이 없어서 흡수를 반영할 수 없음", this);
            return false;
        }

        if (deployment == null || flow != null)
        {
            Debug.LogError("배치 중이 아니라 흡수를 반영할 수 없음", this);
            return false;
        }

        if (!CombatValueCalculator.TryCalculate(updatedUnit, combatValueTable, out BattleUnitData updatedData))
        {
            return false;
        }

        return deployment.ApplyAbsorption(updatedData, materialId.ToString());
    }

    public bool StartBattle(BattleGrid enemyGrid, IReadOnlyList<BattleUnit> enemies)
    {
        if (!HasAllSettings())
        {
            Debug.LogError("전투 설정이 빠져 있어서 전투를 시작할 수 없음", this);
            return false;
        }

        if (!CanStartBattle)
        {
            Debug.LogError("전투를 시작할 수 없음. 배치 전이거나, 놓은 유닛이 없거나, 이미 전투 중", this);
            return false;
        }

        if (!AreEnemiesReady(enemyGrid, enemies))
        {
            return false;
        }

        bool hasAllyTraits = HasAllTraits(deployment.DeployedUnits);
        bool hasEnemyTraits = HasAllTraits(enemies);
        if (!hasAllyTraits || !hasEnemyTraits)
        {
            return false;
        }

        deployment.Lock();
        BattleAttack attack = new BattleAttack(damageSettings, unitTraitTable);
        flow = new BattleFlow(deployment.Grid, deployment.DeployedUnits, enemyGrid, enemies, attack);
        flow.Finished += OnFlowFinished;
        return true;
    }

    public void EndBattle()
    {
        if (flow != null)
        {
            flow.Finished -= OnFlowFinished;
        }

        deployment = null;
        flow = null;
    }

    private void OnFlowFinished(BattleResult result)
    {
        BattleFinished?.Invoke(result);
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

    private bool AreEnemiesReady(BattleGrid enemyGrid, IReadOnlyList<BattleUnit> enemies)
    {
        if (enemyGrid == null)
        {
            Debug.LogError("적 판이 없어서 전투를 시작할 수 없음", this);
            return false;
        }

        if (enemies == null || enemies.Count == 0)
        {
            Debug.LogError("적이 없어서 전투를 시작할 수 없음", this);
            return false;
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            BattleUnit enemy = enemies[i];
            if (enemy == null)
            {
                Debug.LogError($"적 목록에 빈 칸(null)이 있음: {i}번째", this);
                return false;
            }

            if (enemy.Team != BattleTeam.Enemy)
            {
                Debug.LogError($"적 목록에 {enemy.Team} 유닛이 있음: ID {enemy.Id}", this);
                return false;
            }

            if (!enemyGrid.TryGetPosition(enemy, out _))
            {
                Debug.LogError($"적 판에 없는 적: ID {enemy.Id}", this);
                return false;
            }
        }

        return true;
    }

    private bool HasAllTraits(IReadOnlyList<BattleUnit> units)
    {
        bool hasAll = true;
        for (int i = 0; i < units.Count; i++)
        {
            if (!unitTraitTable.TryGetTraits(units[i].Data.UnitTypeId, out _))
            {
                hasAll = false;
            }
        }

        return hasAll;
    }

    private bool HasAllSettings()
    {
        bool hasTables = combatValueTable != null && unitTraitTable != null;
        bool hasRuleSettings = damageSettings != null && deploymentSettings != null;
        return hasTables && hasRuleSettings;
    }

    private void CheckSetting(ScriptableObject setting, string settingName)
    {
        if (setting == null)
        {
            Debug.LogError($"인스펙터에 전투 설정이 빠져 있음: {settingName}", this);
        }
    }
}
