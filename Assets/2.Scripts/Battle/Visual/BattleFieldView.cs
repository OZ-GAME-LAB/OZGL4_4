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
    [Tooltip("발밑·머리 위 표시")]
    [SerializeField] private UnitStatusView statusPrefab;
    [Tooltip("칸 가운데에서 발까지")]
    [SerializeField] private Vector2 footOffset = new Vector2(0f, -0.38f);
    [Min(0.1f)]
    [SerializeField] private float unitScale = 0.9f;

    private readonly List<BattleUnitView> views = new List<BattleUnitView>();
    private BattleFlow flow;
    private BattleUnit markedUnit; // 발밑에 차례 표시를 켠 유닛
    private int shownRound;
    private BattleResult celebratingResult = BattleResult.None;

    public event Action TurnShown;

    public bool IsBusy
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
            Debug.LogError("BattleManager·판·연출 지휘 중에 빠진 것이 있어 전투 화면을 띄우지 않음", this);
            return;
        }

        battle.BattleStarted += ShowBattle;
        battle.BattleFinished += OnBattleFinished;
        battle.BattleCleared += ClearBattle;
        SetGridsVisible(false);
        if (battle.Flow != null)
        {
            ShowBattle();
        }
    }

    private void OnDisable()
    {
        if (battle != null)
        {
            battle.BattleStarted -= ShowBattle;
            battle.BattleFinished -= OnBattleFinished;
            battle.BattleCleared -= ClearBattle;
        }

        ClearBattle();
    }

    private void Update()
    {
        if (flow == null || IsBusy)
        {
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

    private void ShowBattle()
    {
        ClearBattle();
        flow = battle.Flow;
        SetGridsVisible(true);
        flow.Moved += WalkToCells;
        flow.Attacked += director.PlayAttack;
        flow.SkillUsed += director.PlaySkill;
        AddUnits(battle.Deployment.DeployedUnits);
        AddUnits(battle.Enemies.Units);
    }

    private void ClearBattle()
    {
        if (flow != null)
        {
            flow.Moved -= WalkToCells;
            flow.Attacked -= director.PlayAttack;
            flow.SkillUsed -= director.PlaySkill;
            director.Clear();
            flow = null;
            SetGridsVisible(false);
        }

        celebratingResult = BattleResult.None;
        markedUnit = null;
        shownRound = 0;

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
            BattleUnit unit = units[i];
            if (!flow.TryGetPosition(unit, out GridPosition cell))
            {
                continue;
            }

            battle.TryGetBody(unit, out UnitMotionAnimator body);
            BattleUnitView view = BattleUnitView.Create(transform, Vector3.zero, statusPrefab);
            view.transform.position = GetFootPosition(unit.Team, cell);
            view.transform.localScale = Vector3.one * unitScale;
            view.Bind(unit, body);
            director.Register(view);
            views.Add(view);
        }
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
    }

    // 행동하면 차례가 바로 넘어가므로 연출이 끝난 뒤에 옮긴다.
    private void MarkCurrentUnit()
    {
        if (markedUnit != null && TryGetView(markedUnit, out BattleUnitView previousView))
        {
            previousView.SetSelection(UnitSelectionMark.None);
        }

        markedUnit = flow.CurrentUnit;
        if (markedUnit != null && TryGetView(markedUnit, out BattleUnitView view))
        {
            view.SetSelection(markedUnit.Team == BattleTeam.Ally ? UnitSelectionMark.Ally : UnitSelectionMark.Enemy);
        }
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

    private void SetGridsVisible(bool isVisible)
    {
        allyGrid.gameObject.SetActive(isVisible);
        enemyGrid.gameObject.SetActive(isVisible);
    }

    private Vector3 GetFootPosition(BattleTeam team, GridPosition cell)
    {
        BattleGridView grid = team == BattleTeam.Ally ? allyGrid : enemyGrid;
        return grid.GetCellPosition(cell) + (Vector3)footOffset;
    }

    private bool HasAllReferences()
    {
        bool hasGrids = allyGrid != null && enemyGrid != null;
        return battle != null && hasGrids && director != null;
    }
}
