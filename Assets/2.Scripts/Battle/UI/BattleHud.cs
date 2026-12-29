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

    private bool isSubscribed;
    private BattleHudButton hoveredButton;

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
        controller.Changed += Refresh;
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
        controller.Changed -= Refresh;
        for (int i = 0; i < actionButtons.Length; i++)
        {
            actionButtons[i].Clicked -= OnActionClicked;
            actionButtons[i].PointerEntered -= OnPointerEntered;
            actionButtons[i].PointerExited -= OnPointerExited;
        }

        endTurnButton.Clicked -= OnEndTurnClicked;
    }

    private void ShowPanel()
    {
        panel.SetActive(true);
        Refresh();
    }

    private void HidePanel()
    {
        hoveredButton = null; // 버튼이 꺼지면 마우스가 나갔다는 알림이 안 올 수 있다.
        panel.SetActive(false);
    }

    private void OnBattleFinished(BattleResult result)
    {
        HidePanel();
    }

    private void OnActionClicked(BattleHudButton button)
    {
        controller.ToggleAction(button.Action, button.SkillIndex);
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
            button.Show(controller.CanSelect(button.Action, button.SkillIndex), controller.IsSelected(button.Action, button.SkillIndex));
        }

        endTurnButton.Show(controller.Actor != null, false);
        if (controller.Actor != null)
        {
            RefreshIcons(controller.Actor); // 연출 중에는 깜빡이지 않게 그대로 둔다.
        }

        RefreshTooltip();
    }

    private void RefreshIcons(BattleUnit actor)
    {
        for (int i = 0; i < actionButtons.Length; i++)
        {
            BattleHudButton button = actionButtons[i];
            if (button.Action == PlayerAction.Attack && battle.TryGetTraits(actor, out UnitTraits traits))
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
        bool hasSkill = button.SkillIndex < actor.Data.SkillCount;
        button.SetIcon(hasSkill ? actor.Data.GetSkill(button.SkillIndex).Icon : null);

        int cooldown = hasSkill ? actor.GetSkillCooldown(button.SkillIndex) : 0;
        if (cooldown > 0)
        {
            button.SetLabel("{0}", cooldown);
        }
        else
        {
            button.SetLabel("");
        }
    }

    private void RefreshTooltip()
    {
        BattleUnit actor = controller.Actor;
        if (hoveredButton == null || actor == null)
        {
            tooltip.Hide();
            return;
        }

        switch (hoveredButton.Action)
        {
            case PlayerAction.Move:
                tooltip.Show("MOVE", ActionDescription.Move);
                break;
            case PlayerAction.Attack:
                battle.TryGetTraits(actor, out UnitTraits traits);
                tooltip.Show("ATTACK", ActionDescription.GetAttack(actor, traits));
                break;
            case PlayerAction.Skill:
                ShowSkillTooltip(actor, hoveredButton.SkillIndex);
                break;
        }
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
