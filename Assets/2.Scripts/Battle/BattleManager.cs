using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private CombatValueTable combatValueTable;
    [SerializeField] private DamageSettings damageSettings;
    [SerializeField] private UnitTraitTable unitTraitTable;
    [SerializeField] private DeploymentSettings deploymentSettings;
    [SerializeField] private EnemyStageTable enemyStageTable;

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
    private IReadOnlyList<OwnedUnit> deployedFrom; // 배치 유닛을 만든 코어 유닛들
    private EnemyParty enemies;
    private BattleFlow flow;
    private EnemyTurnRunner enemyTurnRunner;
    private Guid roundId; // 배치를 시작한 코어 라운드. 전투 시작·결과를 알릴 때 돌려준다.

    public event Action DeploymentStarted;
    public event Action BattleStarted;
    public event Action<BattleResult> BattleFinished;
    public event Action BattleCleared;

    public BattleDeployment Deployment { get { return deployment; } }
    public EnemyParty Enemies { get { return enemies; } }
    public BattleFlow Flow { get { return flow; } }
    public int StageNumber { get; private set; }

    public bool CanStartBattle
    {
        get
        {
            if (deployment == null || enemies == null || flow != null)
            {
                return false;
            }

            return deployment.CanStartBattle;
        }
    }

    public bool IsEnemyTurn
    {
        get
        {
            if (flow == null || flow.CurrentUnit == null)
            {
                return false;
            }

            return flow.CurrentUnit.Team == BattleTeam.Enemy;
        }
    }

    public bool HasStage(int stageNumber)
    {
        return enemyStageTable != null && enemyStageTable.HasStage(stageNumber);
    }

    private void Awake()
    {
        CheckSetting(combatValueTable, nameof(combatValueTable));
        CheckSetting(damageSettings, nameof(damageSettings));
        CheckSetting(unitTraitTable, nameof(unitTraitTable));
        CheckSetting(deploymentSettings, nameof(deploymentSettings));
        CheckSetting(enemyStageTable, nameof(enemyStageTable));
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

    public bool StartDeployment(IReadOnlyList<OwnedUnit> ownedUnits, int extraMaxUnits, int stageNumber)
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

        // 에러는 표·무리가 남김
        if (!enemyStageTable.TryGetStage(stageNumber, out EnemyStage stage))
        {
            return false;
        }

        if (!EnemyParty.TryCreate(stage, unitTraitTable, out EnemyParty createdEnemies))
        {
            return false;
        }

        int maxUnits = deploymentSettings.BaseMaxUnits + extraMaxUnits;
        deployment = new BattleDeployment(ConvertOwnedUnits(ownedUnits), maxUnits);
        deployedFrom = ownedUnits;
        enemies = createdEnemies;
        StageNumber = stageNumber;
        DeploymentStarted?.Invoke();
        return true;
    }

    public bool CanAbsorb { get { return gameManager != null && gameManager.CanAbsorbUnits; } }

    // 유닛을 합치는 일은 코어가 하고, 결과는 OnUnitAbsorbed로 돌아온다.
    public bool TryAbsorb(BattleUnit target, BattleUnit material)
    {
        return CanAbsorb && gameManager.TryAbsorb(Guid.Parse(target.Id), Guid.Parse(material.Id));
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

        if (!TryCreateUnitData(updatedUnit, out BattleUnitData updatedData))
        {
            return false;
        }

        return deployment.ApplyAbsorption(updatedData, materialId.ToString());
    }

    public bool StartBattle()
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

        // 적은 EnemyParty가 만들 때 직업까지 걸러 냈으므로 아군만 본다.
        if (!HasAllTraits(deployment.DeployedUnits))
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
        ApplyRelicDamage(deployment.DeployedUnits);
        BattleAttack attack = new BattleAttack(damageSettings, unitTraitTable);
        BattleSkillCaster skillCaster = new BattleSkillCaster(damageSettings, unitTraitTable);
        BattleField field = new BattleField(deployment.Grid, deployment.DeployedUnits, enemies.Grid, enemies.Units);
        flow = new BattleFlow(field, attack, skillCaster);
        flow.Finished += OnFlowFinished;
        enemyTurnRunner = new EnemyTurnRunner(flow, enemies);
        BattleStarted?.Invoke();
        return true;
    }

    // 힘·민첩 같은 주스탯은 코어 유닛에만 있다. 적은 코어 유닛이 없어서 false
    public bool TryGetOwnedUnit(BattleUnit unit, out OwnedUnit ownedUnit)
    {
        ownedUnit = null;
        if (deployedFrom == null || unit.Team != BattleTeam.Ally || !Guid.TryParse(unit.Id, out Guid id))
        {
            return false;
        }

        for (int i = 0; i < deployedFrom.Count; i++)
        {
            if (deployedFrom[i].InstanceId == id)
            {
                ownedUnit = deployedFrom[i];
                return true;
            }
        }

        return false;
    }

    public bool TryGetStatParts(OwnedUnit unit, out CombatStatParts parts)
    {
        return CombatValueCalculator.TryCalculateParts(unit, combatValueTable, out parts);
    }

    public bool TryGetTraits(BattleUnit unit, out UnitTraits traits)
    {
        return unitTraitTable.TryGetTraits(unit.Data.UnitTypeId, out traits);
    }

    public string GetEnglishName(BattleUnit unit)
    {
        if (unit.Team == BattleTeam.Enemy)
        {
            return enemies.GetEnglishName(unit);
        }

        return TryGetTraits(unit, out UnitTraits traits) ? traits.EnglishName : "";
    }

    public bool TryGetBody(BattleUnit unit, out UnitMotionAnimator body)
    {
        body = null;
        if (unit == null || enemies == null)
        {
            Debug.LogError("유닛이 없거나 배치 전이라 몸 프리팹을 찾을 수 없음", this);
            return false;
        }

        if (unit.Team == BattleTeam.Enemy)
        {
            return enemies.TryGetBody(unit, out body);
        }

        if (!unitTraitTable.TryGetTraits(unit.Data.UnitTypeId, out UnitTraits traits))
        {
            return false;
        }

        if (traits.Body == null)
        {
            Debug.LogError($"몸 프리팹이 연결되지 않은 직업: {traits.UnitTypeId}", unitTraitTable);
            return false;
        }

        body = traits.Body;
        return true;
    }

    // 적 차례가 아니면 false. 그 밖엔 늘 차례가 넘어간다.
    // results: 비우고 채움(공격이면 피해 한 줄 + 반격이 있으면 반격 한 줄)
    public bool PlayEnemyTurn(out EnemyAction action, List<AttackResult> results)
    {
        action = EnemyAction.Pass();
        if (results == null)
        {
            Debug.LogError("적 행동 결과를 담을 목록이 없음(null)", this);
            return false;
        }

        if (enemyTurnRunner == null)
        {
            results.Clear();
            Debug.LogError("전투 중이 아닌데 적 행동을 실행하려 함", this);
            return false;
        }

        return enemyTurnRunner.PlayTurn(out action, results);
    }

    public void EndBattle()
    {
        bool hadDeployment = deployment != null; // 배치만 하다 끝난 것도 화면을 치워야 한다.
        if (flow != null)
        {
            flow.Finished -= OnFlowFinished;
        }

        deployment = null;
        deployedFrom = null;
        enemies = null;
        flow = null;
        enemyTurnRunner = null;
        if (hadDeployment)
        {
            BattleCleared?.Invoke();
        }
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
        // 코어에 스테이지 번호가 아직 없어서 라운드 번호(블랙잭을 한 횟수)를 스테이지로 임시로 쓴다.
        // 지면 같은 스테이지를 다시 하는 규칙이 정해지면 이 한 줄만 바꾼다.
        int stageNumber = gameManager.State.RoundNumber;
        StartDeployment(gameManager.State.OwnedUnits, bonusMaxUnits, stageNumber); // 에러는 StartDeployment가 남김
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
            if (TryCreateUnitData(ownedUnits[i], out BattleUnitData data))
            {
                unitDatas.Add(data);
            }
        }

        return unitDatas;
    }

    // 이름과 스킬은 직업 표에서 싣는다. 스킬을 배우는 기능이 생기면 스킬은 여기서 바꾼다.
    private bool TryCreateUnitData(OwnedUnit unit, out BattleUnitData data)
    {
        if (!unitTraitTable.TryGetTraits(unit.UnitTypeId, out UnitTraits traits))
        {
            data = default;
            return false;
        }

        if (Array.IndexOf(traits.ExtraSkills, null) >= 0)
        {
            Debug.LogError($"추가 스킬에 빈 칸이 있는 직업: {traits.UnitTypeId}", unitTraitTable);
            data = default;
            return false;
        }

        return CombatValueCalculator.TryCalculate(unit, combatValueTable, traits.DisplayName, traits.Skill, traits.ExtraSkills, out data);
    }

    // 전투 시작 때 가진 골드와 유물로 정하고, 전투가 끝날 때까지 바꾸지 않는다.
    private void ApplyRelicDamage(IReadOnlyList<BattleUnit> allies)
    {
        if (gameManager == null)
        {
            return;
        }

        RunState run = gameManager.State;
        float dealt = run.AllyDamageDealtMultiplier;
        float taken = run.AllyDamageTakenMultiplier;
        for (int i = 0; i < allies.Count; i++)
        {
            allies[i].SetDamageMultipliers(dealt, taken);
        }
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
        return hasTables && hasRuleSettings && enemyStageTable != null;
    }

    private void CheckSetting(ScriptableObject setting, string settingName)
    {
        if (setting == null)
        {
            Debug.LogError($"인스펙터에 전투 설정이 빠져 있음: {settingName}", this);
        }
    }
}
