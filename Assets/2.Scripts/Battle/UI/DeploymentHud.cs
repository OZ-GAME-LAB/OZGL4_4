using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DeploymentHud : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private DeploymentController controller;
    [SerializeField] private UnitPortraitCamera portraits;
    [Tooltip("배치부터 전투가 치워질 때까지 화면 아래에 까는 띠")]
    [SerializeField] private HudBackdrop backdrop;

    [Header("스테이지")]
    [SerializeField] private GameObject stageBanner;
    [Tooltip("배치 중 배너의 큰 숫자. DeploymentPanel 안에 두어 배치가 끝나면 같이 꺼진다")]
    [SerializeField] private TMP_Text stageLabel;
    [Tooltip("전투 중 배너의 윗줄. 아랫줄은 라운드")]
    [SerializeField] private TMP_Text battleStageLabel;

    [Header("배치 중에만")]
    [SerializeField] private GameObject deploymentPanel;
    [Tooltip("놓은 수 / 놓을 수 있는 수")]
    [SerializeField] private TMP_Text unitCountLabel;
    [SerializeField] private BattleHudButton startButton;
    [Tooltip("아군에 마우스를 올리면 뜨는 창")]
    [SerializeField] private MainStatPanel mainStatPanel;
    [Tooltip("적이거나 Shift를 누르고 있을 때 뜨는 창")]
    [SerializeField] private UnitStatPanel statPanel;

    private BattleDeployment deployment; // 배치 중이 아니면 null
    private bool isSubscribed;
    private bool isDetailOpen;

    private void Start()
    {
        // 띠가 HUD에서 떨어진 뒤(Awake)에 넣어야 카메라가 지워지지 않는다.
        if (controller != null)
        {
            backdrop.SetCamera(controller.WorldCamera);
        }
    }

    private void OnEnable()
    {
        HideAll();
        if (battle == null || controller == null)
        {
            Debug.LogError("BattleManager나 배치 조작이 빠져 있어 배치 화면을 띄우지 않음", this);
            return;
        }

        isSubscribed = true;
        battle.DeploymentStarted += ShowDeployment;
        battle.BattleStarted += OnBattleStarted;
        battle.BattleCleared += HideAll;
        controller.HoverChanged += RefreshStats;
        startButton.Clicked += OnStartClicked;
        if (battle.Deployment != null)
        {
            ShowDeployment(); // 꺼져 있는 동안 시작한 배치
        }
    }

    private void OnDisable()
    {
        // 씬이 닫힐 때 battle이 먼저 사라져도 구독은 풀어야 하므로 null 검사로 건너뛰지 않는다.
        if (!isSubscribed)
        {
            return;
        }

        isSubscribed = false;
        battle.DeploymentStarted -= ShowDeployment;
        battle.BattleStarted -= OnBattleStarted;
        battle.BattleCleared -= HideAll;
        controller.HoverChanged -= RefreshStats;
        startButton.Clicked -= OnStartClicked;
        Unbind();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool isShiftHeld = keyboard != null && keyboard.shiftKey.isPressed;
        if (isShiftHeld != isDetailOpen)
        {
            isDetailOpen = isShiftHeld;
            RefreshStats();
        }
    }

    private void RefreshStats()
    {
        BattleUnitView view = controller.HoveredView;
        if (deployment == null || view == null)
        {
            HideStats();
            return;
        }

        BattleUnit unit = view.Unit;
        if (!isDetailOpen && battle.TryGetOwnedUnit(unit, out OwnedUnit ownedUnit)
            && battle.TryGetStatParts(ownedUnit, out CombatStatParts parts))
        {
            statPanel.Hide();
            Texture face = battle.TryGetBody(unit, out UnitMotionAnimator body) ? portraits.GetPortrait(body) : null;
            mainStatPanel.Show(battle.GetEnglishName(unit), ownedUnit, parts, view.Model.UsesMagicAttack, face);
            return;
        }

        mainStatPanel.Hide();
        statPanel.Show(view, battle.GetEnglishName(unit));
    }

    private void HideStats()
    {
        mainStatPanel.Hide();
        statPanel.Hide();
    }

    private void ShowDeployment()
    {
        Unbind();
        stageLabel.SetText("{0}", battle.StageNumber);
        battleStageLabel.SetText("STAGE {0}", battle.StageNumber);
        stageBanner.SetActive(true);
        if (battle.Flow != null)
        {
            backdrop.RiseForBattle();
            return;
        }

        deployment = battle.Deployment;
        deployment.Changed += Refresh;
        deploymentPanel.SetActive(true);
        battleStageLabel.gameObject.SetActive(false);
        backdrop.RiseForDeployment(controller.RosterTop);
        Refresh();
    }

    private void OnBattleStarted()
    {
        EndDeployment();
        backdrop.RiseForBattle();
    }

    private void EndDeployment()
    {
        Unbind();
        deploymentPanel.SetActive(false);
        battleStageLabel.gameObject.SetActive(true);
        HideStats();
    }

    private void HideAll()
    {
        EndDeployment();
        stageBanner.SetActive(false);
        backdrop.Hide();
    }

    private void Unbind()
    {
        if (deployment != null)
        {
            deployment.Changed -= Refresh;
            deployment = null;
        }
    }

    private void Refresh()
    {
        unitCountLabel.SetText("UNITS {0}/{1}", deployment.DeployedUnits.Count, deployment.MaxUnits);
        startButton.Show(battle.CanStartBattle, false);
    }

    private void OnStartClicked(BattleHudButton button)
    {
        if (battle.CanStartBattle)
        {
            battle.StartBattle();
        }
    }
}
