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
    private EnemyParty enemies;
    private BattleFlow flow;
    private Guid roundId; // 배치를 시작한 코어 라운드. 전투 시작·결과를 알릴 때 돌려준다.
    private readonly List<AttackResult> legacyResults = new List<AttackResult>(BattleSkill.MaxAreaSize); // 옛 PlayEnemyTurn 전용

    public event Action<BattleResult> BattleFinished;

    public BattleDeployment Deployment { get { return deployment; } }
    public EnemyParty Enemies { get { return enemies; } }
    public BattleFlow Flow { get { return flow; } }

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
        enemies = createdEnemies;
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
        BattleAttack attack = new BattleAttack(damageSettings, unitTraitTable);
        BattleSkillCaster skillCaster = new BattleSkillCaster(damageSettings, unitTraitTable);
        BattleField field = new BattleField(deployment.Grid, deployment.DeployedUnits, enemies.Grid, enemies.Units);
        flow = new BattleFlow(field, attack, skillCaster);
        flow.Finished += OnFlowFinished;
        return true;
    }

    // 적 차례가 아니면 false. 그 밖엔 늘 차례가 넘어감
    // results: 비우고 맞은 유닛을 채움
    public bool PlayEnemyTurn(out EnemyAction action, List<AttackResult> results)
    {
        action = EnemyAction.Pass();
        if (results == null)
        {
            Debug.LogError("적 행동 결과를 담을 목록이 없음(null)", this);
            return false;
        }

        results.Clear();
        if (!IsEnemyTurn)
        {
            Debug.LogError("적 차례가 아닌데 적 행동을 실행하려 함", this);
            return false;
        }

        if (!enemies.TryGetBehaviour(flow.CurrentUnit, out EnemyBehaviour behaviour))
        {
            flow.EndTurn();
            return true;
        }

        EnemyAction chosen = behaviour.ChooseAction(flow);
        if (chosen.HasMoved)
        {
            if (TryMoveEnemy(behaviour, chosen.MoveTo, out GridPosition moveFrom))
            {
                action = action.WithMove(moveFrom, chosen.MoveTo);
                chosen = chosen.WithMove(moveFrom, chosen.MoveTo);
            }
            else
            {
                chosen = chosen.WithoutMove();
            }
        }

        // 못 하는 행동이면 에러 남기고 넘김 (차례 멈춤 방지)
        switch (chosen.Type)
        {
            case EnemyActionType.Attack:
                if (!flow.TryGetAttackTarget(chosen.TargetPosition, out _))
                {
                    Debug.LogError($"{behaviour.name}이(가) 칠 수 없는 칸을 골라 차례를 넘김: {chosen}", behaviour);
                    flow.EndTurn();
                    return true;
                }

                flow.AttackWithCurrentUnit(chosen.TargetPosition, out AttackResult attackResult);
                results.Add(attackResult);
                action = chosen;
                return true;

            case EnemyActionType.Skill:
                if (!flow.CanUseSkillAt(chosen.TargetPosition))
                {
                    Debug.LogError($"{behaviour.name}이(가) 쓸 수 없는 스킬 칸을 골라 차례를 넘김: {chosen}", behaviour);
                    flow.EndTurn();
                    return true;
                }

                flow.UseSkillWithCurrentUnit(chosen.TargetPosition, results);
                action = chosen;
                return true;

            default:
                action = chosen;
                flow.EndTurn();
                return true;
        }
    }

    // 옛 모양 (코어 데모용). results는 다음 차례에 덮어씀
    [Obsolete("PlayEnemyTurn(out action, List<AttackResult> results)를 쓸 것")]
    public bool PlayEnemyTurn(out EnemyAction action, out IReadOnlyList<AttackResult> results)
    {
        results = legacyResults;
        return PlayEnemyTurn(out action, legacyResults);
    }

    private bool TryMoveEnemy(EnemyBehaviour behaviour, GridPosition to, out GridPosition from)
    {
        from = default;
        if (!flow.CanMoveCurrentUnit(to))
        {
            Debug.LogError($"{behaviour.name}이(가) 갈 수 없는 칸을 골라 이동을 건너뜀: {to}", behaviour);
            return false;
        }

        flow.TryGetPosition(flow.CurrentUnit, out from);
        flow.MoveCurrentUnit(to);
        return true;
    }

    public void EndBattle()
    {
        if (flow != null)
        {
            flow.Finished -= OnFlowFinished;
        }

        deployment = null;
        enemies = null;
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

        return CombatValueCalculator.TryCalculate(unit, combatValueTable, traits.DisplayName, traits.Skill, out data);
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
