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

    private bool isSubscribed;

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

    private void Refresh()
    {
        for (int i = 0; i < actionButtons.Length; i++)
        {
            BattleHudButton button = actionButtons[i];
            button.Show(controller.CanSelect(button.Action, button.SkillIndex), controller.IsSelected(button.Action, button.SkillIndex));
            if (button.Action == PlayerAction.Skill)
            {
                RefreshSkillLabel(button);
            }
        }

        endTurnButton.Show(controller.Actor != null, false);
    }

    private void RefreshSkillLabel(BattleHudButton button)
    {
        BattleUnit actor = controller.Actor;
        if (actor == null)
        {
            return; // 연출 중에 글자가 깜빡이지 않게 그대로 둔다.
        }

        if (button.SkillIndex >= actor.Data.SkillCount)
        {
            button.SetLabel("NO SKILL");
            return;
        }

        int cooldown = actor.GetSkillCooldown(button.SkillIndex);
        if (cooldown > 0)
        {
            button.SetLabel("SKILL ({0})", cooldown);
        }
        else
        {
            button.SetLabel("SKILL");
        }
    }
}
