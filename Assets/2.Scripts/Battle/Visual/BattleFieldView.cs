using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleFieldView : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private BattleGridView allyGrid;
    [SerializeField] private BattleGridView enemyGrid;
    [SerializeField] private BattleActionDirector director;
    [SerializeField] private UnitPointer pointer;
    [Tooltip("발밑·머리 위 표시")]
    [SerializeField] private UnitStatusView statusPrefab;
    [Tooltip("칸 가운데에서 발까지")]
    [SerializeField] private Vector2 footOffset = new Vector2(0f, -0.27f);
    [Min(0.1f)]
    [SerializeField] private float unitScale = 0.9f;
    [SerializeField] private RoundIntro roundIntro = new RoundIntro();

    private readonly List<BattleUnitView> views = new List<BattleUnitView>();
    private BattleFlow flow;
    private BattleUnit markedUnit; // 발밑에 차례 표시를 켠 유닛
    private int shownRound;
    private int introducedRound; // ROUND 글자를 띄운 마지막 라운드
    private BattleResult celebratingResult = BattleResult.None;

    public event Action TurnShown;
    public event Action RoundIntroStarted;
    public event Action RoundIntroEnded;

    // 라운드가 바뀐 순간부터 true라서 조작과 적 차례가 새 라운드를 보여 줄 때까지 기다린다.
    public bool IsBusy { get { return IsPlayingAction || NeedsRoundIntro || roundIntro.IsPlaying; } }

    // 화면에 차례로 표시된 유닛. 연출이 끝난 뒤에 바뀌므로 규칙의 차례보다 늦다. 라운드 시작 연출 중에는 null
    public BattleUnit ShownTurnUnit { get { return markedUnit; } }

    public UnitPointer Pointer { get { return pointer; } }

    private bool NeedsRoundIntro { get { return flow != null && !flow.IsFinished && flow.Round != introducedRound; } }

    private bool IsPlayingAction
    {
        get
        {
            if (director != null && director.HasPendingFx)
            {
                return true;
            }

            for (int i = 0; i < views.Count; i++)
            {
                if (views[i].Character.IsBusy)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void OnEnable()
    {
        if (!HasAllReferences())
        {
            Debug.LogError("BattleManager·판·연출 지휘·유닛 가리키기 중에 빠진 것이 있어 전투 화면을 띄우지 않음", this);
            return;
        }

        battle.DeploymentStarted += ShowGrids;
        battle.BattleStarted += OnBattleStarted;
        battle.BattleFinished += OnBattleFinished;
        battle.BattleCleared += OnBattleCleared;
        SetGridsVisible(battle.Deployment != null);
        if (battle.Flow != null)
        {
            ShowBattle();
            introducedRound = flow.Round; // 전투 중에 다시 켜진 화면은 라운드 시작을 되풀이하지 않는다.
        }
    }

    private void OnDisable()
    {
        if (battle != null)
        {
            battle.DeploymentStarted -= ShowGrids;
            battle.BattleStarted -= OnBattleStarted;
            battle.BattleFinished -= OnBattleFinished;
            battle.BattleCleared -= OnBattleCleared;
        }

        OnBattleCleared();
    }

    private void Update()
    {
        if (flow == null || IsPlayingAction)
        {
            return;
        }

        if (NeedsRoundIntro)
        {
            BeginRoundIntro();
            return;
        }

        if (roundIntro.IsPlaying)
        {
            if (roundIntro.Tick(Time.deltaTime))
            {
                ShowRoundStart();
            }

            return;
        }

        // 한 유닛이 라운드 끝과 다음 라운드 처음에 이어서 움직일 수 있어 라운드도 본다.
        if (flow.CurrentUnit != markedUnit || flow.Round != shownRound)
        {
            MarkCurrentUnit();
            shownRound = flow.Round;
            TurnShown?.Invoke();
        }

        if (celebratingResult != BattleResult.None)
        {
            Celebrate();
        }
    }

    public bool TryGetView(BattleUnit unit, out BattleUnitView view)
    {
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i].Unit == unit)
            {
                view = views[i];
                return true;
            }
        }

        view = null;
        return false;
    }

    public bool TryGetCell(BattleUnit unit, out GridPosition cell)
    {
        cell = default;
        return flow != null && flow.TryGetPosition(unit, out cell);
    }

    public void HideExpectedDamage()
    {
        for (int i = 0; i < views.Count; i++)
        {
            views[i].HideExpectedDamage();
        }
    }

    // 그 자리의 칸에 서 있는 유닛
    public bool TryGetViewAt(Vector2 worldPoint, out BattleUnitView view)
    {
        view = null;
        if (flow == null)
        {
            return false;
        }

        BattleTeam team = BattleTeam.Ally;
        if (!allyGrid.TryGetCell(worldPoint, out GridPosition cell))
        {
            team = BattleTeam.Enemy;
            if (!enemyGrid.TryGetCell(worldPoint, out cell))
            {
                return false;
            }
        }

        for (int i = 0; i < views.Count; i++)
        {
            BattleUnit unit = views[i].Unit;
            if (unit.Team == team && flow.TryGetPosition(unit, out GridPosition position) && position == cell)
            {
                view = views[i];
                return true;
            }
        }

        return false;
    }

    private void ShowBattle()
    {
        ClearBattle();
        flow = battle.Flow;
        flow.RoundStarting += KeepRoundEnd;
        flow.Moved += WalkToCells;
        flow.Attacked += director.PlayAttack;
        flow.Summoned += AddHiddenUnit;
        flow.SkillUsed += director.PlaySkill;
        AddUnits(flow.Allies);
        AddUnits(flow.Enemies);
    }

    private void OnBattleStarted()
    {
        ShowBattle();
        for (int i = 0; i < views.Count; i++)
        {
            views[i].Model.KeepBattleStart();
        }
    }

    private void ClearBattle()
    {
        if (flow != null)
        {
            flow.RoundStarting -= KeepRoundEnd;
            flow.Moved -= WalkToCells;
            flow.Attacked -= director.PlayAttack;
            flow.Summoned -= AddHiddenUnit;
            flow.SkillUsed -= director.PlaySkill;
            director.Clear();
            flow = null;
        }

        celebratingResult = BattleResult.None;
        HideTurnCells();
        markedUnit = null;
        shownRound = 0;
        introducedRound = 0;
        roundIntro.Stop();

        for (int i = 0; i < views.Count; i++)
        {
            director.Unregister(views[i]);
            views[i].gameObject.SetActive(false);
            Destroy(views[i].gameObject);
        }

        views.Clear();
    }

    private void AddUnits(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (flow.TryGetPosition(units[i], out GridPosition cell))
            {
                AddUnit(units[i], cell);
            }
        }
    }

    private BattleUnitView AddUnit(BattleUnit unit, GridPosition cell)
    {
        battle.TryGetBody(unit, out UnitMotionAnimator body);
        BattleUnitView view = BattleUnitView.Create(transform, Vector3.zero, statusPrefab);
        view.transform.position = GetFootPosition(unit.Team, cell);
        view.transform.localScale = Vector3.one * unitScale;
        view.Bind(unit, body);
        director.Register(view);
        views.Add(view);
        return view;
    }

    // 시전 동작 중에는 숨겨 두고, 연출 지휘가 때맞춰 보여 준다.
    private void AddHiddenUnit(BattleUnit unit)
    {
        if (!flow.TryGetPosition(unit, out GridPosition cell))
        {
            Debug.LogError($"판에 없는 유닛이라 화면에 못 세움: {unit.Team} ID {unit.Id}", this);
            return;
        }

        AddUnit(unit, cell).gameObject.SetActive(false);
    }

    private void WalkToCells()
    {
        for (int i = 0; i < views.Count; i++)
        {
            BattleUnit unit = views[i].Unit;
            if (flow.TryGetPosition(unit, out GridPosition cell))
            {
                views[i].WalkTo(GetFootPosition(unit.Team, cell));
            }
        }

        ShowTurnCell();
    }

    private void KeepRoundEnd()
    {
        for (int i = 0; i < views.Count; i++)
        {
            views[i].Model.KeepRoundEnd();
        }
    }

    private void BeginRoundIntro()
    {
        introducedRound = flow.Round;
        ClearMark();
        roundIntro.Begin();
        RoundIntroStarted?.Invoke();
    }

    private void ShowRoundStart()
    {
        for (int i = 0; i < views.Count; i++)
        {
            views[i].Model.ShowRoundStart();
        }

        RoundIntroEnded?.Invoke();
    }

    // 행동하면 차례가 바로 넘어가므로 연출이 끝난 뒤에 옮긴다.
    private void MarkCurrentUnit()
    {
        ClearMark();
        markedUnit = flow.CurrentUnit;
        if (markedUnit != null && TryGetView(markedUnit, out BattleUnitView view))
        {
            view.SetSelection(markedUnit.Team == BattleTeam.Ally ? UnitSelectionMark.Ally : UnitSelectionMark.Enemy);
        }

        ShowTurnCell();
    }

    private void ShowTurnCell()
    {
        if (markedUnit != null && flow.TryGetPosition(markedUnit, out GridPosition cell))
        {
            GetGrid(markedUnit.Team).ShowTurn(cell);
        }
    }

    // 씬이 닫힐 때는 판이 먼저 사라질 수 있다.
    private void HideTurnCells()
    {
        if (allyGrid != null && enemyGrid != null)
        {
            allyGrid.HideTurn();
            enemyGrid.HideTurn();
        }
    }

    private void ClearMark()
    {
        HideTurnCells();
        if (markedUnit != null && TryGetView(markedUnit, out BattleUnitView view))
        {
            view.SetSelection(UnitSelectionMark.None);
        }

        markedUnit = null;
    }

    private void OnBattleFinished(BattleResult result)
    {
        celebratingResult = result;
    }

    private void Celebrate()
    {
        BattleTeam winner = celebratingResult == BattleResult.Victory ? BattleTeam.Ally : BattleTeam.Enemy;
        celebratingResult = BattleResult.None;
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i].Unit.Team == winner)
            {
                views[i].Character.SetLoop(UnitMotion.Victory);
            }
        }
    }

    private void OnBattleCleared()
    {
        ClearBattle();
        SetGridsVisible(false);
    }

    private void ShowGrids()
    {
        SetGridsVisible(true);
    }

    // 블랙잭 화면에 칸이 겹쳐 보이지 않게 배치·전투 중에만 켠다. 씬이 닫힐 때는 판이 먼저 사라질 수 있다.
    private void SetGridsVisible(bool isVisible)
    {
        if (allyGrid != null && enemyGrid != null)
        {
            allyGrid.gameObject.SetActive(isVisible);
            enemyGrid.gameObject.SetActive(isVisible);
        }
    }

    private Vector3 GetFootPosition(BattleTeam team, GridPosition cell)
    {
        return GetGrid(team).GetCellPosition(cell) + (Vector3)footOffset;
    }

    private BattleGridView GetGrid(BattleTeam team)
    {
        return team == BattleTeam.Ally ? allyGrid : enemyGrid;
    }

    private bool HasAllReferences()
    {
        bool hasGrids = allyGrid != null && enemyGrid != null;
        return battle != null && hasGrids && director != null && pointer != null;
    }
}
