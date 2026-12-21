using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 재생하면 더미 유닛을 클릭으로 배치하고, 차례대로 움직이고 공격해 볼 수 있는 확인용 화면.
/// 진짜 배치·조작 화면을 만들면 지운다.
/// </summary>
public class BattleFieldTester : MonoBehaviour
{
    private const float RosterY = -2.85f;     // 보유 유닛을 늘어놓을 높이
    private const float RosterSpacing = 1.4f;
    private const float ClickRange = 0.6f;    // 유닛이나 칸의 중심에서 이 거리 안을 누르면 고른 것으로 본다.
    private const float EnemyTurnSeconds = 0.9f; // 앞 유닛의 동작이 끝나 보일 만큼 기다린다.
    private const float HitDelay = 0.3f;          // 때리는 동작을 시작하고 맞는 동작이 나올 때까지
    private const float BowAttackHitDelay = 0.55f; // 활 공격 클립(0.83초)에서 시위를 놓는 때
    private const float BowSkillHitDelay = 0.45f;  // 활 스킬 클립(0.67초)에서 시위를 놓는 때
    private const float CounterDelay = 0.9f;
    private const float DragThreshold = 0.15f; // 누른 곳에서 이만큼 움직이면 클릭이 아니라 드래그로 본다.

    private static readonly Color allyColor = new Color(0.4f, 0.75f, 1f);
    private static readonly Color enemyColor = new Color(1f, 0.5f, 0.45f);
    private static readonly Color highlightColor = new Color(1f, 0.9f, 0.3f); // 고른 유닛, 차례인 유닛
    private static readonly Color movableColor = new Color(0.4f, 1f, 0.5f);
    private static readonly Color attackableColor = new Color(1f, 0.15f, 0.1f);
    private static readonly Color skillCenterColor = new Color(0.75f, 0.4f, 1f); // 스킬로 겨눌 수 있는 칸
    private static readonly Color skillAreaColor = new Color(1f, 0.6f, 0.1f);    // 마우스를 올린 칸에 쓰면 맞는 칸
    private static readonly Color absorbColor = new Color(0.8f, 0.45f, 1f); // 놓으면 흡수할 유닛
    private static readonly Color menuColor = new Color(0.25f, 0.3f, 0.4f);
    private static readonly Color menuPickedColor = new Color(0.85f, 0.7f, 0.2f);
    private static readonly Color menuDisabledColor = new Color(0.25f, 0.25f, 0.25f);

    // 행동 메뉴는 두 판 사이, 턴 종료 버튼 위에 세로로 놓는다.
    private const float MenuTopY = 1.95f;
    private const float MenuSpacing = 0.55f;
    private const float MenuWidth = 1.3f;
    private const float MenuHeight = 0.45f;
    private static readonly ActionMode[] menuModes = { ActionMode.Move, ActionMode.Attack, ActionMode.Skill };

    // 동작 보기 버튼은 적 판 오른쪽 빈 곳에 세로로 놓는다. 배치 중에 누르면 모든 아군이 그 동작을 한다.
    private const float MotionButtonX = 5f;
    private const float MotionTopY = 1.75f;
    private const float MotionSpacing = 0.48f;
    private const float MotionWidth = 1.5f;
    private const float MotionHeight = 0.4f;
    private static readonly string[] motionLabels = { "대기", "이동", "자세", "승리", "공격", "스킬", "피격", "죽음" }; // UnitMotion 값 순서

    [Serializable]
    private struct UnitBody
    {
        public string unitTypeId;
        public UnitMotionAnimator prefab;
    }

    private enum ActionMode
    {
        Closed, // 메뉴 닫힘
        Menu,   // 이동·공격·스킬 버튼만 보임
        Move,
        Attack,
        Skill,
    }

    private const int StartingChips = 3;

    // 블랙잭에서 냈다고 치는 카드. 하트 전사, 클럽 도적, 스페이드 궁수, 다이아 마법사
    private static readonly UnitSummonCard[] testCards =
    {
        new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Five),
        new UnitSummonCard(UnitSummonCard.CardSuit.Clubs, UnitSummonCard.CardRank.Seven),
        new UnitSummonCard(UnitSummonCard.CardSuit.Spades, UnitSummonCard.CardRank.Nine),
        new UnitSummonCard(UnitSummonCard.CardSuit.Diamonds, UnitSummonCard.CardRank.Four),
        new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Ten),
        new UnitSummonCard(UnitSummonCard.CardSuit.Spades, UnitSummonCard.CardRank.Three),
    };

    private static readonly UnitSummonCard[] noCards = new UnitSummonCard[0]; // 건너뛰는 라운드에서는 유닛을 더 받지 않는다.
    private const int MaxStageKeys = 9; // 숫자키 1~9

    [SerializeField] private GameManager gameManager;
    [SerializeField] private BattleManager battle;
    [SerializeField] private BattleGridView allyView;
    [SerializeField] private BattleGridView enemyView;
    [Tooltip("유닛 대신 보여 줄 네모")]
    [SerializeField] private SpriteRenderer markerPrefab;
    [Tooltip("아군 직업별 그림. 없는 직업은 네모로 보인다")]
    [SerializeField] private UnitBody[] allyBodies;

    private readonly List<UnitMarker> allyMarkers = new List<UnitMarker>();  // deployment.Units와 같은 순서
    private readonly List<UnitMarker> enemyMarkers = new List<UnitMarker>(); // enemies와 같은 순서
    private readonly List<SpriteRenderer> cellMarkers = new List<SpriteRenderer>();  // 이동할 수 있는 칸 표시
    private readonly List<SpriteRenderer> targetMarkers = new List<SpriteRenderer>(); // 공격할 수 있는 적 테두리, enemies와 같은 순서
    private readonly List<SpriteRenderer> skillCenterMarkers = new List<SpriteRenderer>(); // 적 판 칸, GetCell 순서
    private readonly List<AttackResult> actionResults = new List<AttackResult>(BattleSkill.MaxAreaSize); // 스킬·적 행동 결과
    private readonly List<SpriteRenderer> skillAreaMarkers = new List<SpriteRenderer>();   // 적 판 칸, GetCell 순서
    private readonly List<SpriteRenderer> menuButtons = new List<SpriteRenderer>(); // menuModes 순서
    private readonly List<TextMesh> menuTexts = new List<TextMesh>();
    private readonly List<SpriteRenderer> motionButtons = new List<SpriteRenderer>(); // motionLabels 순서
    private readonly List<TextMesh> motionTexts = new List<TextMesh>();
    private readonly GridPosition[] skillArea = new GridPosition[BattleSkill.MaxAreaSize];
    private readonly StringBuilder orderBuilder = new StringBuilder();

    private BattleDeployment deployment;
    private EnemyParty enemies; // 배치를 시작할 때 BattleManager가 만든 적
    private BattleFlow flow; // 전투 시작 전에는 null
    private BattleUnit selected;
    private float enemyTurnLeft;
    private string lastAttack = "";
    private string lastAbsorb = "";
    private UnitMarker pressedMarker; // 왼쪽 버튼을 누른 순간 끌 수 있는 유닛 위였으면 그 네모
    private Vector2 pressPoint;
    private bool isDragging;
    private UnitMarker absorbTarget; // 배치 중 끌고 있는 유닛을 놓으면 흡수할 유닛, 없으면 null
    private UnitMarker hoveredMarker; // 상세 스탯을 보여 주는 유닛
    private ActionMode actionMode; // 전투 중 내 차례 유닛을 누르면 메뉴가 열린다
    private int hoveredSkillCell = -1; // 스킬 모드에서 마우스가 올라간 적 칸(GetCell 번호), 없으면 -1
    private bool hasOpenedMenuThisTurn; // 이번 차례에 메뉴를 자동으로 열었는지. 차례가 끝나면 false
    private BattleResult finishedResult = BattleResult.None; // BattleManager의 알림으로 받은 결과
    private int stage; // 지금 하고 있는 스테이지(= 코어 라운드 번호)
    private int stageCount; // 적 계획표에 있는 스테이지 수
    private UnitMotion previewedMotion = UnitMotion.Idle; // 마지막으로 누른 동작 보기 버튼

    private TextMesh guide;
    private TextMesh orderText;
    private TextMesh absorbLabel; // 흡수할 유닛 위에 띄우는 "흡수" 글자
    private TextMesh buttonText;
    private SpriteRenderer button;
    private Camera mainCamera;
    private DummyShapes shapes;
    private UnitStatPanelView statPanel;

    private void Start()
    {
        mainCamera = Camera.main;
        shapes = new DummyShapes(markerPrefab, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        statPanel = new UnitStatPanelView(shapes, transform, mainCamera);
        guide = CreateText(transform, new Vector3(0f, 2.85f, 0f), 0.06f, Color.white);
        orderText = CreateText(transform, new Vector3(0f, RosterY, 0f), 0.05f, Color.white);
        absorbLabel = CreateText(transform, Vector3.zero, 0.05f, absorbColor);
        absorbLabel.text = "흡수";
        absorbLabel.gameObject.SetActive(false);
        button = CreateBox(Vector3.zero, Color.white, 0.9f, 2);
        buttonText = CreateText(button.transform, Vector3.zero, 0.06f, Color.white);

        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            cellMarkers.Add(CreateBox(allyView.GetCellPosition(GetCell(i)), movableColor, 1f, 1));
            skillCenterMarkers.Add(CreateBox(enemyView.GetCellPosition(GetCell(i)), skillCenterColor, 1.08f, 1));
            skillAreaMarkers.Add(CreateBox(enemyView.GetCellPosition(GetCell(i)), skillAreaColor, 1.16f, 1));
        }

        for (int i = 0; i < menuModes.Length; i++)
        {
            Vector3 position = new Vector3(0f, MenuTopY - i * MenuSpacing, 0f);
            SpriteRenderer menuButton = CreateBox(position, menuColor, 1f, 4);
            menuButton.transform.localScale = new Vector3(MenuWidth, MenuHeight, 1f);
            menuButtons.Add(menuButton);

            // 글자를 버튼 자식으로 두면 버튼 비율대로 늘어나므로 따로 둔다.
            TextMesh menuText = CreateText(transform, position, 0.05f, Color.white);
            menuText.GetComponent<MeshRenderer>().sortingOrder = 5;
            menuTexts.Add(menuText);
        }

        for (int i = 0; i < motionLabels.Length; i++)
        {
            Vector3 position = new Vector3(MotionButtonX, MotionTopY - i * MotionSpacing, 0f);
            SpriteRenderer motionButton = CreateBox(position, menuColor, 1f, 4);
            motionButton.transform.localScale = new Vector3(MotionWidth, MotionHeight, 1f);
            motionButtons.Add(motionButton);

            TextMesh motionText = CreateText(transform, position, 0.05f, Color.white);
            motionText.GetComponent<MeshRenderer>().sortingOrder = 5;
            motionText.text = motionLabels[i];
            motionTexts.Add(motionText);
        }

        while (stageCount < MaxStageKeys && battle.HasStage(stageCount + 1))
        {
            stageCount++;
        }

        battle.BattleFinished += OnBattleFinished;
        if (!PlayStage(1))
        {
            enabled = false;
        }
    }

    // 런을 새로 시작해서 원하는 스테이지의 배치 단계까지 간다.
    // 스테이지 번호가 코어 라운드 번호라서, 앞 라운드들은 이긴 것으로 치고 빨리 넘긴다.
    private bool PlayStage(int targetStage)
    {
        if (!RestartCoreRun(targetStage) || battle.Deployment == null)
        {
            Debug.LogError($"{targetStage}스테이지 배치가 시작되지 않음. BattleManager에 GameManager·적 계획표가 연결됐는지 확인", this);
            return false;
        }

        stage = targetStage;
        BindDeployment();
        return true;
    }

    private bool RestartCoreRun(int targetStage)
    {
        if (gameManager == null)
        {
            Debug.LogError("GameManager가 연결되지 않음", this);
            return false;
        }

        // 하던 라운드는 진 것으로 끝내야 런을 끝낼 수 있다.
        Guid roundId = gameManager.CurrentRoundId;
        if (gameManager.CurrentPhase == RoundPhase.Deployment)
        {
            gameManager.TryStartBattle(roundId);
        }

        if (gameManager.CurrentPhase == RoundPhase.Battle)
        {
            gameManager.TryCompleteBattle(roundId, false, 0);
        }

        if (gameManager.CurrentPhase == RoundPhase.Result)
        {
            gameManager.TryEndRun();
        }

        if (!StartCoreRound())
        {
            return false;
        }

        for (int round = 2; round <= targetStage; round++)
        {
            if (!SkipCoreRound())
            {
                Debug.LogError($"{round - 1}라운드를 건너뛰지 못함", this);
                return false;
            }
        }

        return true;
    }

    // 전투 없이 이긴 것으로 치고 다음 라운드 배치 단계까지 간다. 새 유닛은 받지 않는다.
    private bool SkipCoreRound()
    {
        Guid roundId = gameManager.CurrentRoundId;
        bool finished = gameManager.TryStartBattle(roundId) && gameManager.TryCompleteBattle(roundId, true, 0);
        if (!finished || !gameManager.TryStartNextRound(1) || !gameManager.TryStartBlackjack())
        {
            return false;
        }

        return gameManager.TryCompleteBlackjack(gameManager.CurrentRoundId, GameManager.BlackjackResult.Draw, noCards);
    }

    // BattleManager가 새로 만든 배치·적으로 화면을 다시 만든다.
    private void BindDeployment()
    {
        if (deployment != null)
        {
            deployment.Changed -= OnDeploymentChanged;
        }

        ClearUnitMarkers();
        deployment = battle.Deployment;
        enemies = battle.Enemies;
        deployment.Changed += OnDeploymentChanged;
        flow = null;
        selected = null;
        lastAttack = "";
        CloseMenuForNextTurn();
        lastAbsorb = "";
        finishedResult = BattleResult.None;
        previewedMotion = UnitMotion.Idle; // 새로 만든 유닛은 대기로 시작한다.

        for (int i = 0; i < deployment.Units.Count; i++)
        {
            allyMarkers.Add(new UnitMarker(shapes, transform, allyColor));
        }

        PlaceEnemies();
        Refresh();
    }

    private void ClearUnitMarkers()
    {
        statPanel.Hide();
        hoveredMarker = null;
        CancelPress();
        DestroyUnitMarkers(allyMarkers);
        DestroyUnitMarkers(enemyMarkers);
        DestroyMarkers(targetMarkers);
    }

    private static void DestroyUnitMarkers(List<UnitMarker> markers)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            markers[i].Destroy();
        }

        markers.Clear();
    }

    private static void DestroyMarkers(List<SpriteRenderer> markers)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            markers[i].gameObject.SetActive(false); // Destroy는 프레임 끝에 지우므로 먼저 숨긴다.
            Destroy(markers[i].gameObject);
        }

        markers.Clear();
    }

    // 숫자키로 고른 스테이지. 안 눌렀거나 표에 없는 번호면 0
    private int ReadStageKey()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return 0;
        }

        for (int i = 0; i < stageCount; i++)
        {
            if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
            {
                return i + 1;
            }
        }

        return 0;
    }

    private void OnDestroy()
    {
        // 유닛 알림 구독을 푼다. 네모는 이 오브젝트와 함께 지워진다.
        for (int i = 0; i < allyMarkers.Count; i++)
        {
            allyMarkers[i].Dispose();
        }

        for (int i = 0; i < enemyMarkers.Count; i++)
        {
            enemyMarkers[i].Dispose();
        }

        if (statPanel != null)
        {
            statPanel.Hide();
        }

        if (battle != null)
        {
            battle.BattleFinished -= OnBattleFinished;
        }

        if (deployment != null)
        {
            deployment.Changed -= OnDeploymentChanged;
        }
    }

    // 런 시작 → 블랙잭 → 테스트 카드 제출까지 진행해서 배치 단계로 간다.
    private bool StartCoreRound()
    {
        if (gameManager == null)
        {
            Debug.LogError("GameManager가 연결되지 않음", this);
            return false;
        }

        if (!gameManager.TryStartRun(StartingChips, 0) || !gameManager.TryStartBlackjack())
        {
            Debug.LogError("코어 런·블랙잭을 시작하지 못함", this);
            return false;
        }

        if (!gameManager.TryCompleteBlackjack(gameManager.CurrentRoundId, GameManager.BlackjackResult.Win, testCards))
        {
            Debug.LogError("테스트 카드로 블랙잭을 끝내지 못함", this);
            return false;
        }

        return true;
    }

    // 흡수로 유닛이 줄면 네모도 줄인다. 위치와 글자는 Refresh가 목록 순서대로 다시 맞춘다.
    private void OnDeploymentChanged()
    {
        while (allyMarkers.Count > deployment.Units.Count)
        {
            int last = allyMarkers.Count - 1;
            allyMarkers[last].Destroy();
            allyMarkers.RemoveAt(last);
        }
    }

    private void OnBattleFinished(BattleResult result)
    {
        finishedResult = result;
        Debug.Log($"전투 끝: {result}");
    }

    private void Update()
    {
        TickMarkers(allyMarkers);

        int pickedStage = ReadStageKey();
        if (pickedStage > 0)
        {
            PlayStage(pickedStage);
            return;
        }

        Mouse mouse = Mouse.current;
        Vector2 point = mouse != null ? (Vector2)mainCamera.ScreenToWorldPoint(mouse.position.ReadValue()) : Vector2.zero;
        UpdateStatHover(mouse != null, point); // 적 차례·전투가 끝난 뒤에도 스탯은 볼 수 있다.

        if (IsBattleOver())
        {
            CancelPress();
            return;
        }

        // 적 차례는 잠깐 기다렸다가 BattleManager에게 맡긴다.
        if (IsEnemyTurn())
        {
            CancelPress();
            enemyTurnLeft -= Time.deltaTime;
            if (enemyTurnLeft <= 0f)
            {
                PlayEnemyTurn();
                Refresh();
            }

            return;
        }

        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            BeginPress(point);
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndPress(point); // 한 프레임 안에 눌렀다 뗀 경우
            }
        }
        else if (mouse != null && mouse.leftButton.wasReleasedThisFrame)
        {
            EndPress(point);
        }
        else if (mouse != null && mouse.leftButton.isPressed)
        {
            UpdateDrag(point);
        }
        else if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            RightClick(point);
            Refresh();
        }
        else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            PressButton();
            Refresh();
        }
        else if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelAction();
            Refresh();
        }
        else if (actionMode == ActionMode.Skill && mouse != null)
        {
            UpdateSkillHover(point);
        }
    }

    private static void TickMarkers(List<UnitMarker> markers)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            markers[i].Tick(Time.deltaTime);
        }
    }

    private bool TryFindMotionButton(Vector2 point, out UnitMotion motion)
    {
        for (int i = 0; i < motionButtons.Count; i++)
        {
            if (IsInsideBox(point, motionButtons[i].transform.position, MotionWidth, MotionHeight))
            {
                motion = (UnitMotion)i;
                return true;
            }
        }

        motion = UnitMotion.Idle;
        return false;
    }

    private void PreviewMotion(UnitMotion motion)
    {
        previewedMotion = motion;
        for (int i = 0; i < allyMarkers.Count; i++)
        {
            allyMarkers[i].Preview(motion);
        }
    }

    private UnitMotionAnimator FindBodyPrefab(BattleUnit unit)
    {
        for (int i = 0; i < allyBodies.Length; i++)
        {
            if (allyBodies[i].unitTypeId == unit.Data.UnitTypeId)
            {
                return allyBodies[i].prefab;
            }
        }

        return null;
    }

    private UnitMarker FindMarkerOf(BattleUnit unit)
    {
        List<UnitMarker> markers = unit.Team == BattleTeam.Ally ? allyMarkers : enemyMarkers;
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].Unit == unit)
            {
                return markers[i];
            }
        }

        return null;
    }

    // 행동한 유닛은 바로, 맞은 유닛은 조금 뒤에 움직인다. 반격은 그다음이다.
    private void PlayMotions(BattleUnit actor, UnitMotion motion, IReadOnlyList<AttackResult> results)
    {
        UnitMarker actorMarker = FindMarkerOf(actor);
        actorMarker.PlayLater(motion, 0f);
        float hitDelay = actorMarker.HasBody ? GetHitDelay(actor, motion) : 0f; // 네모는 때리는 동작이 없어 기다릴 것이 없다.
        for (int i = 0; i < results.Count; i++)
        {
            AttackResult result = results[i];
            bool isHurt = result.Kind == AttackResultKind.Damage || result.Kind == AttackResultKind.Counter;
            if (isHurt)
            {
                float delay = result.Kind == AttackResultKind.Counter ? CounterDelay : hitDelay;
                FindMarkerOf(result.Target).PlayLater(result.Target.IsDead ? UnitMotion.Death : UnitMotion.Hit, delay);
            }
        }
    }

    // 동작마다 맞는 순간이 다르다. 진짜 기준은 연출 단계에서 정한다(지금은 궁수만 따로).
    private static float GetHitDelay(BattleUnit actor, UnitMotion motion)
    {
        if (actor.Data.UnitTypeId != "archer")
        {
            return HitDelay;
        }

        return motion == UnitMotion.Skill ? BowSkillHitDelay : BowAttackHitDelay;
    }

    // 전투 중에만 부른다.
    private UnitMotion GetLoopMotion(BattleUnit unit)
    {
        if (finishedResult == BattleResult.Victory)
        {
            return UnitMotion.Victory;
        }

        return unit.CounterRounds > 0 ? UnitMotion.Stance : UnitMotion.Idle;
    }

    // 짧게 눌렀다 떼면 클릭, 끌 수 있는 유닛을 누른 채 움직이면 드래그
    private void BeginPress(Vector2 point)
    {
        pressPoint = point;
        pressedMarker = FindDraggableMarker(point);
        isDragging = false;
    }

    private void UpdateDrag(Vector2 point)
    {
        if (pressedMarker == null)
        {
            return;
        }

        if (!isDragging)
        {
            if ((point - pressPoint).sqrMagnitude < DragThreshold * DragThreshold)
            {
                return;
            }

            isDragging = true;
            Refresh(); // 전투 중이면 놓을 수 있는 초록 칸을 보여 준다.
        }

        Vector3 position = pressedMarker.Position;
        pressedMarker.Position = new Vector3(point.x, point.y, position.z);
        UpdateAbsorbTarget(point);
    }

    // 배치 중 다른 유닛 위로 끌고 가면, 놓았을 때 흡수할 유닛을 미리 보여 준다(Drop의 판정과 같다).
    private void UpdateAbsorbTarget(Vector2 point)
    {
        UnitMarker target = flow == null ? FindMarker(allyMarkers, point, pressedMarker) : null;
        if (target != absorbTarget)
        {
            absorbTarget = target;
            Refresh();
        }
    }

    private void EndPress(Vector2 point)
    {
        UnitMarker dragged = isDragging ? pressedMarker : null;
        CancelPress();

        if (dragged != null)
        {
            Drop(dragged, point);
        }
        else
        {
            Click(point);
        }

        Refresh(); // 끌던 네모도 제자리(또는 새 칸)로 돌아간다.
    }

    private void CancelPress()
    {
        pressedMarker = null;
        isDragging = false;
        absorbTarget = null;
    }

    // 배치 중에는 내 유닛 아무거나, 전투 중에는 아직 움직일 수 있는 차례 유닛만 끈다.
    private UnitMarker FindDraggableMarker(Vector2 point)
    {
        UnitMarker marker = FindMarker(allyMarkers, point, null);
        if (marker == null || flow == null)
        {
            return marker;
        }

        bool canMoveNow = marker.Unit == flow.CurrentUnit && CanMoveAnywhere();
        return canMoveNow ? marker : null;
    }

    private void Drop(UnitMarker dragged, Vector2 point)
    {
        if (flow != null)
        {
            if (TryFindCell(allyView, point, out GridPosition moveCell) && flow.CanMoveCurrentUnit(moveCell))
            {
                flow.MoveCurrentUnit(moveCell);
                actionMode = ActionMode.Menu; // 이동한 뒤 공격·스킬을 이어서 고를 수 있다.
            }

            return;
        }

        selected = null;

        // 다른 유닛 위에 놓으면, 놓인 쪽이 끌고 온 유닛을 흡수한다.
        UnitMarker target = FindMarker(allyMarkers, point, dragged);
        if (target != null)
        {
            Absorb(target.Unit, dragged.Unit);
            return;
        }

        if (TryFindCell(allyView, point, out GridPosition cell))
        {
            deployment.Place(dragged.Unit, cell);
            return;
        }

        // 판 밖에 놓으면 배치에서 뺀다.
        if (deployment.Grid.TryGetPosition(dragged.Unit, out _))
        {
            deployment.Remove(dragged.Unit);
        }
    }

    // 마우스를 올린 유닛이 바뀌었을 때만 상세 스탯 판을 옮긴다.
    private void UpdateStatHover(bool hasMouse, Vector2 point)
    {
        UnitMarker hovered = null;
        if (hasMouse && !isDragging)
        {
            hovered = FindMarker(allyMarkers, point, null) ?? FindMarker(enemyMarkers, point, null);
        }

        bool isSame = hovered == hoveredMarker && (hovered == null || statPanel.IsShowing(hovered.Model));
        if (isSame)
        {
            return;
        }

        hoveredMarker = hovered;
        if (hovered == null)
        {
            statPanel.Hide();
            return;
        }

        statPanel.Show(hovered.Model, hovered.Position, UnitMarker.Size * 0.5f);
    }

    // 마우스가 다른 칸으로 옮겨 갔을 때만 다시 그린다.
    private void UpdateSkillHover(Vector2 point)
    {
        int hovered = -1;
        if (TryFindCell(enemyView, point, out GridPosition cell) && flow.CanUseSkillAt(cell))
        {
            hovered = (int)cell.Line * BattleGrid.LaneCount + cell.Lane;
        }

        if (hovered != hoveredSkillCell)
        {
            hoveredSkillCell = hovered;
            Refresh();
        }
    }

    private void Click(Vector2 point)
    {
        if (IsNear(point, button.transform.position))
        {
            PressButton();
        }
        else if (flow == null && TryFindMotionButton(point, out UnitMotion motion))
        {
            PreviewMotion(motion);
        }
        else if (flow == null)
        {
            ClickDeployment(point);
        }
        else
        {
            ClickBattle(point);
        }
    }

    private void ClickBattle(Vector2 point)
    {
        if (actionMode != ActionMode.Closed && TryFindMenuButton(point, out ActionMode picked))
        {
            if (IsActionAvailable(picked))
            {
                actionMode = picked;
                hoveredSkillCell = -1;
            }

            return;
        }

        switch (actionMode)
        {
            case ActionMode.Move:
                if (TryFindCell(allyView, point, out GridPosition allyCell) && flow.CanMoveCurrentUnit(allyCell))
                {
                    flow.MoveCurrentUnit(allyCell);
                    actionMode = ActionMode.Menu; // 이동한 뒤에도 공격·스킬을 이어서 고를 수 있다.
                }

                return;

            case ActionMode.Attack:
                if (TryFindCell(enemyView, point, out GridPosition attackCell) && flow.TryGetAttackTarget(attackCell, out _))
                {
                    Attack(attackCell);
                }

                return;

            case ActionMode.Skill:
                if (TryFindCell(enemyView, point, out GridPosition skillCell) && flow.CanUseSkillAt(skillCell))
                {
                    UseSkill(skillCell);
                }

                return;
        }

        // 차례인 유닛을 누르면 메뉴를 열고 닫는다.
        if (FindUnit(point) == flow.CurrentUnit)
        {
            actionMode = actionMode == ActionMode.Closed ? ActionMode.Menu : ActionMode.Closed;
        }
    }

    private bool TryFindMenuButton(Vector2 point, out ActionMode mode)
    {
        for (int i = 0; i < menuButtons.Count; i++)
        {
            if (IsInsideBox(point, menuButtons[i].transform.position, MenuWidth, MenuHeight))
            {
                mode = menuModes[i];
                return true;
            }
        }

        mode = ActionMode.Closed;
        return false;
    }

    private bool IsActionAvailable(ActionMode mode)
    {
        switch (mode)
        {
            case ActionMode.Move:
                return CanMoveAnywhere();
            case ActionMode.Attack:
                return CanAttackAnyone();
            case ActionMode.Skill:
                return flow.CanUseSkill();
            default:
                return false;
        }
    }

    private bool CanMoveAnywhere()
    {
        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            if (flow.CanMoveCurrentUnit(GetCell(i)))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanAttackAnyone()
    {
        for (int i = 0; i < enemies.Units.Count; i++)
        {
            if (CanAttackNow(enemies.Units[i]))
            {
                return true;
            }
        }

        return false;
    }

    // 고르던 행동은 메뉴로, 메뉴는 닫기로 한 단계씩 물러난다.
    private void CancelAction()
    {
        bool isPickingTarget = actionMode == ActionMode.Move || actionMode == ActionMode.Attack || actionMode == ActionMode.Skill;
        actionMode = isPickingTarget ? ActionMode.Menu : ActionMode.Closed;
        hoveredSkillCell = -1;
    }

    private void ClickDeployment(Vector2 point)
    {
        BattleUnit clicked = FindUnit(point);

        // 고른 유닛이 있으면 칸에 놓는다.
        if (selected != null && clicked != selected && TryFindCell(allyView, point, out GridPosition position))
        {
            deployment.Place(selected, position);
            selected = null;
            return;
        }

        // 고른 유닛이나 빈 곳을 누르면 고르기를 취소한다.
        selected = clicked == selected ? null : clicked;
    }

    // 코어에 흡수를 요청하면, 코어 알림 → BattleManager.ApplyAbsorption 순서로 배치에 반영된다.
    private void Absorb(BattleUnit target, BattleUnit material)
    {
        string targetName = GetUnitName(target);
        string materialName = GetUnitName(material);
        if (gameManager.TryAbsorb(Guid.Parse(target.Id), Guid.Parse(material.Id)))
        {
            lastAbsorb = $"{targetName}이(가) {materialName}을(를) 흡수";
        }
        else
        {
            lastAbsorb = "흡수 실패";
        }
    }

    private void RightClick(Vector2 point)
    {
        if (flow != null)
        {
            CancelAction();
            return;
        }

        BattleUnit clicked = FindUnit(point);
        if (clicked != null && deployment.Grid.TryGetPosition(clicked, out _))
        {
            deployment.Remove(clicked);
        }

        selected = null;
    }

    // 배치 중에는 전투 시작, 전투 중에는 턴 종료
    private void PressButton()
    {
        if (flow != null)
        {
            EndTurn();
            return;
        }

        if (battle.CanStartBattle && battle.StartBattle())
        {
            selected = null;
            flow = battle.Flow;
            enemyTurnLeft = EnemyTurnSeconds;
        }
    }

    // 차례가 끝날 때 부른다. 다음 내 차례에 메뉴가 다시 자동으로 열린다.
    private void CloseMenuForNextTurn()
    {
        actionMode = ActionMode.Closed;
        hasOpenedMenuThisTurn = false;
    }

    private void EndTurn()
    {
        CloseMenuForNextTurn();
        flow.EndTurn();
        enemyTurnLeft = EnemyTurnSeconds;
    }

    private void Attack(GridPosition position)
    {
        BattleUnit attacker = flow.CurrentUnit; // 공격하면 차례가 넘어가므로 먼저 기억해 둔다.
        if (!flow.AttackWithCurrentUnit(position, actionResults))
        {
            return;
        }

        CloseMenuForNextTurn();
        enemyTurnLeft = EnemyTurnSeconds;
        ShowAttack(attacker, actionResults);
        PlayMotions(attacker, UnitMotion.Attack, actionResults);
    }

    private void UseSkill(GridPosition center)
    {
        BattleUnit caster = flow.CurrentUnit; // 스킬을 쓰면 차례가 넘어가므로 먼저 기억해 둔다.
        if (!flow.UseSkillWithCurrentUnit(center, actionResults))
        {
            return;
        }

        CloseMenuForNextTurn();
        enemyTurnLeft = EnemyTurnSeconds;
        ShowSkill(caster, actionResults);
        PlayMotions(caster, UnitMotion.Skill, actionResults);
    }

    private void ShowSkill(BattleUnit caster, IReadOnlyList<AttackResult> results)
    {
        string skillName = caster.Data.Skill != null ? caster.Data.Skill.name : "스킬";
        lastAttack = $"{GetUnitName(caster)} {skillName} →";
        for (int i = 0; i < results.Count; i++)
        {
            AttackResult result = results[i];
            switch (result.Kind)
            {
                case AttackResultKind.Shield:
                    lastAttack += $"  {GetUnitName(result.Target)} 쉴드 +{result.Amount}";
                    break;
                case AttackResultKind.Stance:
                    lastAttack += $"  반격 자세 {result.Target.CounterPercent:0}% ({result.Target.CounterRounds}라운드)";
                    break;
                default:
                    string dead = result.Target.IsDead ? " 쓰러짐" : "";
                    lastAttack += $"  {GetUnitName(result.Target)} {result.Damage}{dead}";
                    break;
            }
        }
    }

    // results: [0] 피해, 있으면 [1] 반격
    private void ShowAttack(BattleUnit attacker, IReadOnlyList<AttackResult> results)
    {
        AttackResult result = results[0];
        string critical = result.IsCritical ? "  치명타!" : "";
        string dead = result.Target.IsDead ? "  쓰러짐" : "";
        string counter = "";
        if (results.Count > 1 && results[1].Kind == AttackResultKind.Counter)
        {
            counter = $"  ← 반격 {results[1].Amount}{(attacker.IsDead ? " 쓰러짐" : "")}";
        }

        lastAttack = $"{GetUnitName(attacker)} → {GetUnitName(result.Target)}  피해 {result.Damage}{critical}{dead}{counter}";
    }

    private void PlayEnemyTurn()
    {
        BattleUnit enemy = flow.CurrentUnit; // 행동하면 차례가 넘어가므로 먼저 기억해 둔다.
        if (!battle.PlayEnemyTurn(out EnemyAction action, actionResults))
        {
            return;
        }

        enemyTurnLeft = EnemyTurnSeconds;
        if (action.Type == EnemyActionType.Attack)
        {
            ShowAttack(enemy, actionResults);
            PlayMotions(enemy, UnitMotion.Attack, actionResults);
        }
        else if (action.Type == EnemyActionType.Skill)
        {
            ShowSkill(enemy, actionResults);
            PlayMotions(enemy, UnitMotion.Skill, actionResults);
        }
        else
        {
            lastAttack = $"{GetUnitName(enemy)}: 칠 대상이 없어 넘김";
        }

        if (action.HasMoved)
        {
            lastAttack = $"{GetUnitName(enemy)} 이동 {action.MoveFrom}→{action.MoveTo}  /  {lastAttack}";
        }
    }

    private bool IsBattleOver()
    {
        return flow != null && flow.IsFinished;
    }

    private bool IsEnemyTurn()
    {
        return battle.IsEnemyTurn;
    }

    private void Refresh()
    {
        if (!IsAllyTurn())
        {
            CloseMenuForNextTurn(); // 적 차례·전투 끝·배치 중에는 메뉴를 쓰지 않는다.
        }
        else if (!hasOpenedMenuThisTurn)
        {
            // 내 유닛 차례가 새로 오면 메뉴를 바로 연다. 닫은 뒤에는 유닛을 눌러 다시 연다.
            hasOpenedMenuThisTurn = true;
            actionMode = ActionMode.Menu;
        }

        BattleUnit highlighted = flow == null ? selected : flow.CurrentUnit;

        for (int i = 0; i < allyMarkers.Count; i++)
        {
            BattleUnit unit = deployment.Units[i];
            UnitMarker marker = allyMarkers[i];
            bool isDeployed = deployment.Grid.TryGetPosition(unit, out GridPosition position);

            marker.SetUnit(unit, FindBodyPrefab(unit)); // 흡수로 유닛이 바뀌었으면 뷰모델을 새로 만든다.
            marker.SetVisible(flow == null || isDeployed || marker.IsShowingDeath); // 전투 중에는 출전하지 않은 유닛을 숨긴다.
            if (flow != null)
            {
                marker.SetLoop(GetLoopMotion(unit)); // 배치 중에는 동작 보기 버튼으로 고른 반복 동작을 그대로 둔다.
            }

            marker.SetColor(GetAllyColor(marker, unit == highlighted));
            bool isHeld = isDragging && marker == pressedMarker;
            if (flow == null && !isHeld)
            {
                marker.Position = isDeployed ? allyView.GetCellPosition(position) : GetRosterPosition(i);
            }
            else if (isDeployed && !isHeld)
            {
                marker.WalkTo(allyView.GetCellPosition(position)); // 쓰러진 유닛은 칸이 없어서 쓰러진 자리에 둔다.
            }
        }

        absorbLabel.gameObject.SetActive(absorbTarget != null);
        if (absorbTarget != null)
        {
            absorbLabel.transform.position = absorbTarget.Position + new Vector3(0f, UnitMarker.Size * 0.5f + 0.35f, 0f);
        }

        for (int i = 0; i < enemyMarkers.Count; i++)
        {
            BattleUnit enemy = enemies.Units[i];
            if (enemies.Grid.TryGetPosition(enemy, out GridPosition enemyCell))
            {
                enemyMarkers[i].Position = enemyView.GetCellPosition(enemyCell); // 적도 자기 차례에 칸을 옮긴다.
                targetMarkers[i].transform.position = enemyMarkers[i].Position;
            }

            enemyMarkers[i].SetVisible(!enemy.IsDead);
            enemyMarkers[i].SetColor(enemy == highlighted ? highlightColor : enemyColor);
            targetMarkers[i].gameObject.SetActive(actionMode == ActionMode.Attack && CanAttackNow(enemy));
        }

        for (int i = 0; i < cellMarkers.Count; i++)
        {
            cellMarkers[i].gameObject.SetActive(IsChoosingMoveCell() && flow.CanMoveCurrentUnit(GetCell(i)));
        }

        RefreshSkillMarkers();
        RefreshMenu();
        RefreshMotionButtons();

        if (flow == null)
        {
            RefreshDeploymentTexts();
        }
        else
        {
            RefreshBattleTexts();
        }
    }

    private void RefreshSkillMarkers()
    {
        int areaCount = 0;
        if (actionMode == ActionMode.Skill && hoveredSkillCell >= 0)
        {
            areaCount = flow.CurrentUnit.Data.Skill.GetArea(GetCell(hoveredSkillCell), skillArea);
        }

        for (int i = 0; i < skillCenterMarkers.Count; i++)
        {
            GridPosition cell = GetCell(i);
            bool isCandidate = actionMode == ActionMode.Skill && areaCount == 0 && flow.CanUseSkillAt(cell);
            skillCenterMarkers[i].gameObject.SetActive(isCandidate); // 미리 보기 중에는 겹치지 않게 숨긴다.
            skillAreaMarkers[i].gameObject.SetActive(IsInArea(cell, areaCount));
        }
    }

    private bool IsInArea(GridPosition cell, int areaCount)
    {
        for (int i = 0; i < areaCount; i++)
        {
            if (skillArea[i] == cell)
            {
                return true;
            }
        }

        return false;
    }

    private void RefreshMenu()
    {
        bool isOpen = actionMode != ActionMode.Closed;
        for (int i = 0; i < menuButtons.Count; i++)
        {
            menuButtons[i].gameObject.SetActive(isOpen);
            menuTexts[i].gameObject.SetActive(isOpen);
            if (!isOpen)
            {
                continue;
            }

            ActionMode mode = menuModes[i];
            bool isAvailable = IsActionAvailable(mode);
            menuButtons[i].color = mode == actionMode ? menuPickedColor : (isAvailable ? menuColor : menuDisabledColor);
            menuTexts[i].text = GetMenuLabel(mode);
            menuTexts[i].color = isAvailable ? Color.white : Color.gray;
        }
    }

    // 동작 보기는 배치 중에만 쓴다. 전투 중에는 전투 동작과 섞이지 않게 숨긴다.
    private void RefreshMotionButtons()
    {
        bool isShown = flow == null;
        for (int i = 0; i < motionButtons.Count; i++)
        {
            motionButtons[i].gameObject.SetActive(isShown);
            motionTexts[i].gameObject.SetActive(isShown);
            motionButtons[i].color = (UnitMotion)i == previewedMotion ? menuPickedColor : menuColor;
        }
    }

    private string GetMenuLabel(ActionMode mode)
    {
        switch (mode)
        {
            case ActionMode.Move:
                return flow.HasMoved ? "이동(함)" : "이동";
            case ActionMode.Attack:
                return "공격";
            default:
                BattleUnit unit = flow.CurrentUnit;
                if (unit.Data.Skill == null)
                {
                    return "스킬 없음";
                }

                return unit.IsSkillReady ? "스킬" : $"스킬 (쿨 {unit.SkillCooldown})";
        }
    }

    // 이동 메뉴를 골랐거나, 차례 유닛을 끌고 있을 때
    private bool IsChoosingMoveCell()
    {
        return flow != null && (actionMode == ActionMode.Move || isDragging);
    }

    private bool IsAllyTurn()
    {
        if (flow == null || IsBattleOver())
        {
            return false;
        }

        return !IsEnemyTurn();
    }

    private bool CanAttackNow(BattleUnit enemy)
    {
        if (!IsAllyTurn() || !enemies.Grid.TryGetPosition(enemy, out GridPosition position))
        {
            return false;
        }

        return flow.TryGetAttackTarget(position, out _);
    }

    private void RefreshDeploymentTexts()
    {
        // 맨 아래는 보유 유닛이 가리므로, 스테이지 고르기 안내도 위쪽 첫 줄에 둔다.
        string absorbText = absorbTarget != null
            ? $"놓으면 {GetUnitName(absorbTarget.Unit)}이(가) {GetUnitName(pressedMarker.Unit)}을(를) 흡수"
            : lastAbsorb;
        guide.text = $"{stage}스테이지    배치 {deployment.DeployedUnits.Count} / {deployment.MaxUnits}    보유 {deployment.Units.Count}    숫자키 1~{stageCount}: 스테이지 다시 시작    오른쪽 버튼: 아군 동작 보기\n" +
            "유닛을 끌어서 빈 칸에 놓기: 배치    다른 유닛 위에 놓기: 놓인 유닛이 끌고 온 유닛을 흡수(보라색 표시)\n" +
            $"판 밖에 놓기·오른쪽 클릭: 빼기    마우스 올리기: 상세 스탯    {absorbText}";
        orderText.text = "";
        button.gameObject.SetActive(battle.CanStartBattle);
        buttonText.text = "전투\n시작";
    }

    private void RefreshBattleTexts()
    {
        button.gameObject.SetActive(IsAllyTurn());
        if (IsBattleOver())
        {
            guide.text = (finishedResult == BattleResult.Victory ? "승리!" : "패배...") + $"\n{lastAttack}";
            orderText.text = $"숫자키 1~{stageCount}: 그 스테이지로 다시 시작";
            return;
        }

        BattleUnit current = flow.CurrentUnit;
        guide.text = $"{stage}스테이지 · {flow.Round} 라운드    {GetUnitName(current)}의 차례    {GetActionGuide()}\n{lastAttack}";
        buttonText.text = "턴\n종료";

        orderBuilder.Clear();
        for (int i = 0; i < flow.Order.Count; i++)
        {
            BattleUnit unit = flow.Order[i];
            orderBuilder.Append(i > 0 ? "   " : "");
            orderBuilder.Append(unit == current ? "<color=#FFE64D>▶ " : "");
            orderBuilder.Append(GetUnitName(unit));
            orderBuilder.Append(unit == current ? "</color>" : "");
        }

        orderText.text = orderBuilder.ToString();
    }

    private string GetActionGuide()
    {
        if (IsEnemyTurn())
        {
            return "적이 행동하는 중";
        }

        switch (actionMode)
        {
            case ActionMode.Menu:
                return "가운데 버튼에서 이동·공격·스킬 고르기 (오른쪽 클릭·Esc: 닫기)";
            case ActionMode.Move:
                return "초록 칸: 이동 (오른쪽 클릭·Esc: 메뉴로)";
            case ActionMode.Attack:
                return "빨간 테두리: 공격 (오른쪽 클릭·Esc: 메뉴로)";
            case ActionMode.Skill:
                return "보라 테두리: 겨눌 칸, 마우스를 올리면 주황이 맞는 칸 (오른쪽 클릭·Esc: 메뉴로)";
            default:
                return isDragging ? "초록 칸에 놓으면 이동" : "노란 유닛 클릭: 행동 메뉴    끌어서 초록 칸에 놓기: 이동";
        }
    }

    private BattleUnit FindUnit(Vector2 point)
    {
        UnitMarker marker = FindMarker(allyMarkers, point, null);
        return marker == null ? null : marker.Unit;
    }

    // 보이는 네모 중 point 근처에 있는 것. exclude는 건너뛴다(끌고 있는 네모 등).
    private static UnitMarker FindMarker(List<UnitMarker> markers, Vector2 point, UnitMarker exclude)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            UnitMarker marker = markers[i];
            if (marker != exclude && marker.IsVisible && IsNear(point, marker.Position))
            {
                return marker;
            }
        }

        return null;
    }

    private static bool TryFindCell(BattleGridView view, Vector2 point, out GridPosition position)
    {
        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            position = GetCell(i);
            if (IsNear(point, view.GetCellPosition(position)))
            {
                return true;
            }
        }

        position = default;
        return false;
    }

    private static bool IsNear(Vector2 point, Vector2 center)
    {
        return Mathf.Abs(point.x - center.x) < ClickRange && Mathf.Abs(point.y - center.y) < ClickRange;
    }

    private static bool IsInsideBox(Vector2 point, Vector2 center, float width, float height)
    {
        return Mathf.Abs(point.x - center.x) < width * 0.5f && Mathf.Abs(point.y - center.y) < height * 0.5f;
    }

    private static GridPosition GetCell(int index)
    {
        return new GridPosition((GridLine)(index / BattleGrid.LaneCount), index % BattleGrid.LaneCount);
    }

    private Vector3 GetRosterPosition(int index)
    {
        return new Vector3((index - (deployment.Units.Count - 1) * 0.5f) * RosterSpacing, RosterY, 0f);
    }

    private void PlaceEnemies()
    {
        for (int i = 0; i < enemies.Units.Count; i++)
        {
            BattleUnit unit = enemies.Units[i];
            enemies.Grid.TryGetPosition(unit, out GridPosition position);
            targetMarkers.Add(CreateBox(enemyView.GetCellPosition(position), attackableColor, 1.08f, 1));
            UnitMarker marker = new UnitMarker(shapes, transform, enemyColor);
            marker.SetUnit(unit, null); // 몬스터 그림은 아직 없다.
            marker.Position = enemyView.GetCellPosition(position);
            enemyMarkers.Add(marker);
        }
    }

    // 그리는 순서는 DummyShapes 설명 참고
    private SpriteRenderer CreateBox(Vector3 position, Color color, float size, int sortingOrder)
    {
        SpriteRenderer box = shapes.CreateBox(transform, Vector3.zero, color, Vector2.one * size, sortingOrder);
        box.transform.position = position;
        return box;
    }

    // 기록·차례 줄에서는 어느 편인지 보이게 적 앞에 "적"을 붙인다.
    private Color GetAllyColor(UnitMarker marker, bool isHighlighted)
    {
        if (marker == absorbTarget)
        {
            return absorbColor;
        }

        return isHighlighted ? highlightColor : allyColor;
    }

    private static string GetUnitName(BattleUnit unit)
    {
        string name = unit.Data.DisplayName;
        return unit.Team == BattleTeam.Ally ? name : "적 " + name;
    }

    private TextMesh CreateText(Transform parent, Vector3 localPosition, float size, Color color)
    {
        return shapes.CreateText(parent, localPosition, size, color, 3); // 유닛보다 앞에 그린다.
    }
}
