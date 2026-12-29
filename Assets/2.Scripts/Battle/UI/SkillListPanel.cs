using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class SkillListPanel : MonoBehaviour
{
    [Tooltip("스킬 버튼에 가까운 칸부터. 단축키는 칸마다 정한다")]
    [SerializeField] private BattleHudButton[] slots;

    private int openedFrame;

    public event Action<int> Picked;
    public event Action<int> PointerEntered;
    public event Action<int> PointerExited;
    public event Action Closed;

    public bool IsOpen { get { return gameObject.activeSelf; } }

    private void OnEnable()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Clicked += Pick;
            slots[i].PointerEntered += OnSlotEntered;
            slots[i].PointerExited += OnSlotExited;
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Clicked -= Pick;
            slots[i].PointerEntered -= OnSlotEntered;
            slots[i].PointerExited -= OnSlotExited;
        }
    }

    private void Update()
    {
        // 목록을 연 바로 그 입력에 이어서 닫히지 않게 한다.
        if (Time.frameCount != openedFrame && IsCloseRequested())
        {
            Close();
        }
    }

    public void Open(BattleUnit unit, PlayerTurnController controller)
    {
        int skillCount = unit.Data.SkillCount;
        if (skillCount > slots.Length)
        {
            Debug.LogError($"{unit.Data.UnitTypeId}의 스킬이 {skillCount}개인데 목록은 {slots.Length}칸이라 다 보이지 않음", this);
        }

        for (int i = 0; i < slots.Length; i++)
        {
            bool hasSkill = i < skillCount;
            slots[i].gameObject.SetActive(hasSkill);
            if (hasSkill)
            {
                ShowSlot(slots[i], unit.Data.GetSkill(i), unit.GetSkillCooldown(i), controller.CanSelect(PlayerAction.Skill, i));
            }
        }

        openedFrame = Time.frameCount;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        if (IsOpen)
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }

    private static void ShowSlot(BattleHudButton slot, BattleSkill skill, int cooldown, bool isUsable)
    {
        slot.SetIcon(skill.Icon);
        slot.Show(isUsable, false);
        if (cooldown > 0)
        {
            slot.SetLabel("{0}", cooldown);
        }
        else
        {
            slot.SetLabel("");
        }
    }

    // Esc, 오른쪽 클릭, 화면 버튼이 아닌 곳을 왼쪽 클릭
    private static bool IsCloseRequested()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[Key.Escape].wasPressedThisFrame)
        {
            return true;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return false;
        }

        bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        return mouse.rightButton.wasPressedThisFrame || (mouse.leftButton.wasPressedThisFrame && !isOverUi);
    }

    private void Pick(BattleHudButton slot)
    {
        Close();
        Picked?.Invoke(Array.IndexOf(slots, slot));
    }

    private void OnSlotEntered(BattleHudButton slot)
    {
        PointerEntered?.Invoke(Array.IndexOf(slots, slot));
    }

    private void OnSlotExited(BattleHudButton slot)
    {
        PointerExited?.Invoke(Array.IndexOf(slots, slot));
    }
}
