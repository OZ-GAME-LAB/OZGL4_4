using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerTurnController : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private BattleFieldView fieldView;
    [SerializeField] private BattleGridView allyGrid;
    [SerializeField] private BattleGridView enemyGrid;
    [Tooltip("전장을 비추는 카메라")]
    [SerializeField] private Camera worldCamera;

    private readonly List<AttackResult> results = new List<AttackResult>(BattleSkill.MaxAreaSize);
    private readonly GridPosition[] skillArea = new GridPosition[BattleSkill.MaxAreaSize];

    private BattleUnit actor; // 지금 조작할 수 있는 아군. 적 차례이거나 연출 중이면 null
    private PlayerAction selectedAction;
    private int selectedSkillIndex;
    private bool hasTarget; // 고를 수 있는 칸에 마우스가 올라가 있는지
    private GridPosition targetCell;

    public event Action Changed;

    public BattleUnit Actor { get { return actor; } }
    public Camera WorldCamera { get { return worldCamera; } }
    public bool IsShowingAction { get { return fieldView != null && fieldView.IsBusy; } }

    public bool CanUndoMove { get { return actor != null && battle.Flow.CanUndoMove; } }

    // 겨누고 있는 스킬 번호. 스킬을 겨누는 중이 아니면 -1
    public int SelectedSkillIndex { get { return selectedAction == PlayerAction.Skill ? selectedSkillIndex : -1; } }

    private void Awake()
    {
        bool hasGrids = allyGrid != null && enemyGrid != null;
        if (battle == null || fieldView == null || !hasGrids || worldCamera == null)
        {
            Debug.LogError("BattleManager·전장 화면·판·카메라 중에 빠진 것이 있어 전투를 조작할 수 없음", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        // 씬이 닫힐 때는 판이 먼저 사라질 수 있다.
        if (allyGrid != null && enemyGrid != null && fieldView != null)
        {
            SetActor(null);
        }
    }

    private void Update()
    {
        BattleUnit nextActor = FindActor();
        if (nextActor != actor)
        {
            SetActor(nextActor);
        }

        if (selectedAction == PlayerAction.None)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            SelectAction(PlayerAction.None, 0);
            return;
        }

        UpdateTarget(mouse.position.ReadValue());
        if (hasTarget && mouse.leftButton.wasPressedThisFrame)
        {
            Act(targetCell);
        }
    }

    public bool IsSelected(PlayerAction action, int skillIndex)
    {
        return selectedAction == action && (action != PlayerAction.Skill || selectedSkillIndex == skillIndex);
    }

    public bool CanSelect(PlayerAction action, int skillIndex)
    {
        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            if (CanAct(action, skillIndex, GetCell(i)))
            {
                return true;
            }
        }

        return false;
    }

    // 이미 고른 행동을 다시 고르면 취소한다.
    public void ToggleAction(PlayerAction action, int skillIndex)
    {
        if (IsSelected(action, skillIndex))
        {
            SelectAction(PlayerAction.None, 0);
        }
        else if (CanSelect(action, skillIndex))
        {
            SelectAction(action, skillIndex);
        }
    }

    public void CancelAction()
    {
        SelectAction(PlayerAction.None, 0);
    }

    public void UndoMove()
    {
        if (!CanUndoMove)
        {
            return;
        }

        battle.Flow.UndoMove();
        SetActor(FindActor());
    }

    public void EndTurn()
    {
        if (actor == null)
        {
            return;
        }

        battle.Flow.EndTurn();
        SetActor(FindActor());
    }

    private BattleUnit FindActor()
    {
        BattleFlow flow = battle.Flow;
        if (flow == null || flow.CurrentUnit == null || flow.CurrentUnit.Team != BattleTeam.Ally)
        {
            return null;
        }

        return fieldView.IsBusy ? null : flow.CurrentUnit;
    }

    private void SetActor(BattleUnit newActor)
    {
        actor = newActor;
        SelectAction(PlayerAction.None, 0);
    }

    private void SelectAction(PlayerAction action, int skillIndex)
    {
        selectedAction = action;
        selectedSkillIndex = skillIndex;
        hasTarget = false;
        RefreshMarks();
        Changed?.Invoke();
    }

    private void UpdateTarget(Vector2 screenPoint)
    {
        bool isTarget = TryGetTargetCell(screenPoint, out GridPosition cell);
        if (isTarget == hasTarget && cell == targetCell)
        {
            return;
        }

        hasTarget = isTarget;
        targetCell = cell;
        RefreshMarks();
    }

    private bool TryGetTargetCell(Vector2 screenPoint, out GridPosition cell)
    {
        bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (isOverUi || !GetTargetGrid().TryGetCell(worldCamera.ScreenToWorldPoint(screenPoint), out cell))
        {
            cell = default;
            return false;
        }

        return CanAct(selectedAction, selectedSkillIndex, cell);
    }

    private bool CanAct(PlayerAction action, int skillIndex, GridPosition cell)
    {
        if (actor == null)
        {
            return false;
        }

        switch (action)
        {
            case PlayerAction.Move:
                return battle.Flow.CanMoveCurrentUnit(cell);
            case PlayerAction.Attack:
                return battle.Flow.TryGetAttackTarget(cell, out _);
            case PlayerAction.Skill:
                return battle.Flow.CanUseSkillAt(skillIndex, cell);
            default:
                return false;
        }
    }

    private void Act(GridPosition cell)
    {
        switch (selectedAction)
        {
            case PlayerAction.Move:
                battle.Flow.MoveCurrentUnit(cell);
                break;
            case PlayerAction.Attack:
                battle.Flow.AttackWithCurrentUnit(cell, results);
                break;
            case PlayerAction.Skill:
                battle.Flow.UseSkillWithCurrentUnit(selectedSkillIndex, cell, results);
                break;
        }

        SetActor(FindActor());
    }

    // 이동과 우리 편 스킬은 아군 판, 나머지는 적 판에서 고른다.
    private BattleGridView GetTargetGrid()
    {
        bool isOwnSkill = selectedAction == PlayerAction.Skill
            && actor.Data.GetSkill(selectedSkillIndex).TargetSide != SkillTargetSide.Opponent;
        return selectedAction == PlayerAction.Move || isOwnSkill ? allyGrid : enemyGrid;
    }

    private void RefreshMarks()
    {
        fieldView.HideExpectedDamage();
        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            allyGrid.SetMark(GetCell(i), BattleCellMark.None);
            enemyGrid.SetMark(GetCell(i), BattleCellMark.None);
        }

        if (selectedAction == PlayerAction.None)
        {
            return;
        }

        BattleGridView grid = GetTargetGrid();
        for (int i = 0; i < BattleGrid.LineCount * BattleGrid.LaneCount; i++)
        {
            GridPosition cell = GetCell(i);
            if (CanAct(selectedAction, selectedSkillIndex, cell))
            {
                grid.SetMark(cell, BattleCellMark.Selectable);
            }
        }

        if (hasTarget)
        {
            MarkAffected(grid);
        }
    }

    private void MarkAffected(BattleGridView grid)
    {
        switch (selectedAction)
        {
            case PlayerAction.Move:
                grid.SetMark(targetCell, BattleCellMark.Affected);
                break;
            case PlayerAction.Attack:
                // 앞 유닛이 대신 맞을 수 있어서 누른 칸이 아니라 실제로 맞는 유닛의 칸을 칠한다.
                battle.Flow.TryGetAttackTarget(targetCell, out BattleUnit target);
                battle.Flow.TryGetPosition(target, out GridPosition hitCell);
                grid.SetMark(hitCell, BattleCellMark.Affected);
                ShowExpectedDamage(target, battle.Flow.GetExpectedAttackDamage(target));
                break;
            case PlayerAction.Skill:
                int count = actor.Data.GetSkill(selectedSkillIndex).GetArea(targetCell, skillArea);
                for (int i = 0; i < count; i++)
                {
                    grid.SetMark(skillArea[i], BattleCellMark.Affected);
                    ShowExpectedSkillDamage(skillArea[i]);
                }

                break;
        }
    }

    private void ShowExpectedSkillDamage(GridPosition cell)
    {
        BattleUnit target = battle.Flow.GetSkillTarget(selectedSkillIndex, cell); // 우리 편 스킬이면 null
        if (target != null)
        {
            ShowExpectedDamage(target, battle.Flow.GetExpectedSkillDamage(selectedSkillIndex, target));
        }
    }

    private void ShowExpectedDamage(BattleUnit target, int damage)
    {
        if (damage > 0 && fieldView.TryGetView(target, out BattleUnitView view))
        {
            view.ShowExpectedDamage(damage);
        }
    }

    private static GridPosition GetCell(int index)
    {
        return new GridPosition((GridLine)(index / BattleGrid.LaneCount), index % BattleGrid.LaneCount);
    }
}
