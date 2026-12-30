using UnityEngine;

public class BattleHud : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private PlayerTurnController controller;
    [Tooltip("전투 중에만 켜는 묶음")]
    [SerializeField] private GameObject panel;
    [SerializeField] private BattleHudButton[] actionButtons;
    [SerializeField] private BattleHudButton endTurnButton;
    [SerializeField] private ActionTooltip tooltip;
    [SerializeField] private SkillListPanel skillList;
    [Tooltip("켜면 스킬이 하나인 유닛도 목록을 연다. 끄면 바로 겨눈다")]
    [SerializeField] private bool listsSingleSkill;

    [Header("이동 버튼 그림")]
    [SerializeField] private Sprite moveIcon;
    [Tooltip("옮긴 뒤 되돌리기로 바뀌었을 때")]
    [SerializeField] private Sprite undoMoveIcon;

    private bool isSubscribed;
    private bool isHidingPanel; // 승패가 정해져서 마지막 연출이 끝나기를 기다리는 중
    private BattleHudButton hoveredButton;
    private int hoveredSkillIndex = -1; // 목록에서 마우스가 올라간 줄. 없으면 -1

    private void OnEnable()
    {
        if (battle == null || controller == null)
        {
            Debug.LogError("BattleManager나 조작 컴포넌트가 빠져 있어 전투 버튼을 띄우지 않음", this);
            panel.SetActive(false);
            return;
        }

        isSubscribed = true;
        battle.BattleStarted += ShowPanel;
        battle.BattleFinished += OnBattleFinished;
        battle.BattleCleared += HidePanel;
        controller.Changed += OnControllerChanged;
        skillList.Picked += OnSkillPicked;
        skillList.PointerEntered += OnSkillEntered;
        skillList.PointerExited += OnSkillExited;
        skillList.Closed += OnSkillListClosed;
        for (int i = 0; i < actionButtons.Length; i++)
        {
            actionButtons[i].Clicked += OnActionClicked;
            actionButtons[i].PointerEntered += OnPointerEntered;
            actionButtons[i].PointerExited += OnPointerExited;
        }

        endTurnButton.Clicked += OnEndTurnClicked;
        bool isInBattle = battle.Flow != null && !battle.Flow.IsFinished;
        panel.SetActive(isInBattle);
        Refresh();
    }

    private void OnDisable()
    {
        // 씬이 닫힐 때 battle이 먼저 사라져도 구독은 풀어야 하므로 null 검사로 건너뛰지 않는다.
        if (!isSubscribed)
        {
            return;
        }

        isSubscribed = false;
        battle.BattleStarted -= ShowPanel;
        battle.BattleFinished -= OnBattleFinished;
        battle.BattleCleared -= HidePanel;
        controller.Changed -= OnControllerChanged;
        skillList.Picked -= OnSkillPicked;
        skillList.PointerEntered -= OnSkillEntered;
        skillList.PointerExited -= OnSkillExited;
        skillList.Closed -= OnSkillListClosed;
        for (int i = 0; i < actionButtons.Length; i++)
        {
            actionButtons[i].Clicked -= OnActionClicked;
            actionButtons[i].PointerEntered -= OnPointerEntered;
            actionButtons[i].PointerExited -= OnPointerExited;
        }

        endTurnButton.Clicked -= OnEndTurnClicked;
    }

    private void Update()
    {
        if (isHidingPanel && !controller.IsShowingAction)
        {
            HidePanel();
        }
    }

    private void ShowPanel()
    {
        isHidingPanel = false;
        panel.SetActive(true);
        Refresh();
    }

    private void HidePanel()
    {
        isHidingPanel = false;
        skillList.Close();
        hoveredButton = null; // 버튼이 꺼지면 마우스가 나갔다는 알림이 안 올 수 있다.
        panel.SetActive(false);
    }

    // 버튼 묶음이 꺼지면 배속도 풀리므로, 마지막 공격까지 같은 빠르기로 보이게 연출이 끝난 뒤에 끈다.
    private void OnBattleFinished(BattleResult result)
    {
        isHidingPanel = true;
    }

    private void OnActionClicked(BattleHudButton button)
    {
        if (button.Action == PlayerAction.Skill && UsesSkillList(controller.Actor))
        {
            ToggleSkillList();
            return;
        }

        if (button.Action == PlayerAction.Move && controller.CanUndoMove)
        {
            controller.UndoMove();
            return;
        }

        controller.ToggleAction(button.Action, 0);
    }

    private bool UsesSkillList(BattleUnit actor)
    {
        return actor != null && (actor.Data.SkillCount > 1 || listsSingleSkill);
    }

    private void ToggleSkillList()
    {
        if (skillList.IsOpen)
        {
            skillList.Close();
            return;
        }

        controller.CancelAction(); // 겨누던 중이면 다시 고른다.
        skillList.Open(controller.Actor, controller);
        SetHotkeysPaused(true);
        Refresh();
    }

    private void OnSkillPicked(int skillIndex)
    {
        controller.ToggleAction(PlayerAction.Skill, skillIndex);
    }

    private void OnSkillListClosed()
    {
        hoveredSkillIndex = -1;
        SetHotkeysPaused(false);
        Refresh();
    }

    // 다른 행동을 고르거나 차례가 바뀌면 목록을 닫는다.
    private void OnControllerChanged()
    {
        skillList.Close();
        Refresh();
    }

    private void OnSkillEntered(int skillIndex)
    {
        hoveredSkillIndex = skillIndex;
        RefreshTooltip();
    }

    private void OnSkillExited(int skillIndex)
    {
        if (hoveredSkillIndex == skillIndex)
        {
            hoveredSkillIndex = -1;
            RefreshTooltip();
        }
    }

    // 스킬 버튼의 단축키는 목록을 접는 데 쓰므로 멈추지 않는다.
    private void SetHotkeysPaused(bool isPaused)
    {
        for (int i = 0; i < actionButtons.Length; i++)
        {
            if (actionButtons[i].Action != PlayerAction.Skill)
            {
                actionButtons[i].SetHotkeyPaused(isPaused);
            }
        }
    }

    private void OnEndTurnClicked(BattleHudButton button)
    {
        controller.EndTurn();
    }

    private void OnPointerEntered(BattleHudButton button)
    {
        hoveredButton = button;
        RefreshTooltip();
    }

    private void OnPointerExited(BattleHudButton button)
    {
        if (hoveredButton == button)
        {
            hoveredButton = null;
            RefreshTooltip();
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < actionButtons.Length; i++)
        {
            BattleHudButton button = actionButtons[i];
            if (button.Action == PlayerAction.Skill)
            {
                // 모두 쿨타임이어도 목록은 열어 볼 수 있다.
                bool isUsable = CanSelectAnySkill();
                bool isSelected = skillList.IsOpen || controller.SelectedSkillIndex >= 0;
                button.Show(isUsable || UsesSkillList(controller.Actor), isSelected, !isUsable);
            }
            else
            {
                bool canUndo = button.Action == PlayerAction.Move && controller.CanUndoMove;
                button.Show(canUndo || controller.CanSelect(button.Action, 0), controller.IsSelected(button.Action, 0));
            }
        }

        endTurnButton.Show(controller.Actor != null, false);
        if (controller.Actor != null)
        {
            RefreshIcons(controller.Actor); // 연출 중에는 깜빡이지 않게 그대로 둔다.
        }

        RefreshTooltip();
    }

    private bool CanSelectAnySkill()
    {
        int count = controller.Actor != null ? controller.Actor.Data.SkillCount : 0;
        for (int i = 0; i < count; i++)
        {
            if (controller.CanSelect(PlayerAction.Skill, i))
            {
                return true;
            }
        }

        return false;
    }

    private void RefreshIcons(BattleUnit actor)
    {
        for (int i = 0; i < actionButtons.Length; i++)
        {
            BattleHudButton button = actionButtons[i];
            if (button.Action == PlayerAction.Move)
            {
                button.SetIcon(controller.CanUndoMove ? undoMoveIcon : moveIcon);
            }
            else if (button.Action == PlayerAction.Attack && battle.TryGetTraits(actor, out UnitTraits traits))
            {
                button.SetIcon(traits.AttackIcon);
            }
            else if (button.Action == PlayerAction.Skill)
            {
                RefreshSkill(button, actor);
            }
        }
    }

    private void RefreshSkill(BattleHudButton button, BattleUnit actor)
    {
        int shownIndex = Mathf.Max(controller.SelectedSkillIndex, 0);
        button.SetIcon(shownIndex < actor.Data.SkillCount ? actor.Data.GetSkill(shownIndex).Icon : null);

        int cooldown = GetShortestCooldown(actor);
        if (cooldown > 0)
        {
            button.SetLabel("{0}", cooldown);
        }
        else
        {
            button.SetLabel("");
        }
    }

    // 하나라도 쓸 수 있으면 0
    private static int GetShortestCooldown(BattleUnit actor)
    {
        int shortest = 0;
        for (int i = 0; i < actor.Data.SkillCount; i++)
        {
            int cooldown = actor.GetSkillCooldown(i);
            shortest = i == 0 ? cooldown : Mathf.Min(shortest, cooldown);
        }

        return shortest;
    }

    private void RefreshTooltip()
    {
        BattleUnit actor = controller.Actor;
        if (actor != null && hoveredSkillIndex >= 0)
        {
            ShowSkillTooltip(actor, hoveredSkillIndex);
            return;
        }

        if (hoveredButton == null || actor == null)
        {
            tooltip.Hide();
            return;
        }

        switch (hoveredButton.Action)
        {
            case PlayerAction.Move:
                ShowMoveTooltip();
                break;
            case PlayerAction.Attack:
                battle.TryGetTraits(actor, out UnitTraits traits);
                tooltip.Show("ATTACK", ActionDescription.GetAttack(actor, traits));
                break;
            case PlayerAction.Skill:
                ShowSkillButtonTooltip(actor);
                break;
        }
    }

    private void ShowMoveTooltip()
    {
        if (controller.CanUndoMove)
        {
            tooltip.Show("UNDO MOVE", ActionDescription.UndoMove);
        }
        else
        {
            tooltip.Show("MOVE", ActionDescription.Move);
        }
    }

    private void ShowSkillButtonTooltip(BattleUnit actor)
    {
        int selected = controller.SelectedSkillIndex;
        if (selected < 0 && UsesSkillList(actor))
        {
            tooltip.Show("SKILL", ActionDescription.SkillList);
            return;
        }

        ShowSkillTooltip(actor, Mathf.Max(selected, 0));
    }

    private void ShowSkillTooltip(BattleUnit actor, int skillIndex)
    {
        if (skillIndex >= actor.Data.SkillCount)
        {
            tooltip.Show("SKILL", ActionDescription.NoSkill);
            return;
        }

        BattleSkill skill = actor.Data.GetSkill(skillIndex);
        tooltip.Show(skill.DisplayName, ActionDescription.GetSkill(actor, skillIndex, actor.GetSkillCooldown(skillIndex)));
    }
}
