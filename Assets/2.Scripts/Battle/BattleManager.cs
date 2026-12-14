using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private CombatValueTable combatValueTable;
    [SerializeField] private DamageSettings damageSettings;
    [SerializeField] private UnitTraitTable unitTraitTable;
    [SerializeField] private DeploymentSettings deploymentSettings;

    [Header("코어 연결")]
    [Tooltip("배치 단계가 되면 배치를 시작하고, 흡수·전투 시작·결과를 주고받는다. 비우면 코어 없이 전투만 돈다")]
    [SerializeField] private GameManager gameManager;
    [Tooltip("유물·업그레이드로 늘어난 배치 수. 상점·유물과 연결하기 전까지 쓰는 임시 값")]
    [Min(0)]
    [SerializeField] private int bonusMaxUnits;
    [Tooltip("이겼을 때 받는 골드. 보상 규칙이 정해지기 전까지 쓰는 임시 값")]
    [Min(0)]
    [SerializeField] private int victoryGold;

    private BattleDeployment deployment;
    private BattleFlow flow;
    private Guid roundId; // 배치를 시작한 코어 라운드. 전투 시작·결과를 알릴 때 돌려준다.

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
        if (gameManager == null)
        {
            Debug.LogWarning("GameManager가 연결되지 않아 코어 없이 전투만 돈다", this);
        }
    }

    private void OnEnable()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.PhaseChanged += OnPhaseChanged;
        gameManager.UnitAbsorbed += OnUnitAbsorbed;

        // 꺼져 있는 동안 이번 라운드의 배치 단계 알림을 놓쳤으면 바로 시작한다.
        bool missedDeployment = gameManager.CurrentPhase == RoundPhase.Deployment && roundId != gameManager.CurrentRoundId;
        if (missedDeployment)
        {
            StartCoreDeployment();
        }
    }

    private void OnDisable()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.PhaseChanged -= OnPhaseChanged;
        gameManager.UnitAbsorbed -= OnUnitAbsorbed;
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

        // 코어가 거절하면 전투와 코어 단계가 어긋나므로 시작하지 않는다.
        if (gameManager != null && !gameManager.TryStartBattle(roundId))
        {
            Debug.LogError("코어를 전투 단계로 넘기지 못해 전투를 시작하지 않음. 배치 단계의 이번 라운드인지 확인", this);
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
        if (gameManager != null)
        {
            bool won = result == BattleResult.Victory;
            if (!gameManager.TryCompleteBattle(roundId, won, won ? victoryGold : 0))
            {
                Debug.LogError($"전투 결과({result})를 코어에 알리지 못함", this);
            }
        }

        BattleFinished?.Invoke(result);
    }

    private void OnPhaseChanged(RoundPhase phase)
    {
        if (phase == RoundPhase.Deployment)
        {
            StartCoreDeployment();
        }
    }

    private void StartCoreDeployment()
    {
        EndBattle(); // 지난 라운드의 배치·전투를 비운다.
        roundId = gameManager.CurrentRoundId;
        if (!StartDeployment(gameManager.State.OwnedUnits, bonusMaxUnits))
        {
            Debug.LogError("배치 단계가 됐지만 전투 배치를 시작하지 못함", this);
        }
    }

    private void OnUnitAbsorbed(OwnedUnit updatedUnit, Guid materialId)
    {
        ApplyAbsorption(updatedUnit, materialId);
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
