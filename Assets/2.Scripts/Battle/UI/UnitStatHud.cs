using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UnitStatHud : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [Tooltip("씬에 있는 전장 화면")]
    [SerializeField] private BattleFieldView fieldView;
    [Tooltip("전장을 비추는 카메라")]
    [SerializeField] private Camera worldCamera;
    [SerializeField] private UnitStatPanel panel;
    [SerializeField] private MainStatLine mainStats;
    [SerializeField] private UnitStatusDetails details;
    [SerializeField] private RawImage portrait;
    [SerializeField] private UnitPortraitCamera portraits;
    [Tooltip("같은 자리에 떠서, 떠 있는 동안 창을 숨긴다")]
    [SerializeField] private ActionTooltip tooltip;

    private void OnEnable()
    {
        panel.Hide();
        if (battle == null || fieldView == null || worldCamera == null)
        {
            Debug.LogError("BattleManager·전장 화면·카메라 중에 빠진 것이 있어 스탯 창을 띄우지 않음", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        if (panel != null)
        {
            panel.Hide();
        }

        if (fieldView != null && fieldView.Pointer != null)
        {
            fieldView.Pointer.PointFromField(null);
        }
    }

    private void Update()
    {
        UpdateDetails();
        fieldView.Pointer.PointFromField(FindHoveredUnit());
        BattleUnitView target = FindTarget();
        if (target == null)
        {
            if (panel.gameObject.activeSelf && !IsWaitingForLastHit())
            {
                panel.Hide();
            }
        }
        else if (target != panel.View && !target.IsStatusHeld && !IsWaitingForLastHit())
        {
            Show(target); // 맞기를 기다리는 유닛으로 바꾸면 줄어든 체력이 먼저 보인다.
        }
    }

    // 마우스로 가리킨 유닛이 먼저고, 없으면 차례인 아군
    private BattleUnitView FindTarget()
    {
        if (tooltip.IsShown)
        {
            return null;
        }

        BattleUnit pointed = fieldView.Pointer.Unit;
        if (pointed != null && fieldView.TryGetView(pointed, out BattleUnitView pointedView))
        {
            return pointedView;
        }

        BattleUnit turnUnit = fieldView.ShownTurnUnit;
        bool isAllyTurn = turnUnit != null && turnUnit.Team == BattleTeam.Ally;
        return isAllyTurn && fieldView.TryGetView(turnUnit, out BattleUnitView view) ? view : null;
    }

    // 쓰러진 유닛은 칸에서 바로 빠지므로, 체력이 0이 되는 순간까지 창을 붙잡아 둔다.
    private bool IsWaitingForLastHit()
    {
        BattleUnitView view = panel.View;
        return view != null && view.IsStatusHeld && view.Unit.IsDead;
    }

    // 마우스는 유닛 위에 있으므로 휠을 직접 읽어 넘긴다.
    private void UpdateDetails()
    {
        Keyboard keyboard = Keyboard.current;
        details.SetOpen(keyboard != null && keyboard.shiftKey.isPressed);

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            details.Scroll(mouse.scroll.ReadValue().y);
        }
    }

    private void Show(BattleUnitView view)
    {
        BattleUnit unit = view.Unit;
        if (battle.TryGetOwnedUnit(unit, out OwnedUnit ownedUnit))
        {
            mainStats.Show(ownedUnit);
        }
        else
        {
            mainStats.Hide(); // 적은 주스탯이 없다.
        }

        portrait.texture = battle.TryGetBody(unit, out UnitMotionAnimator body) ? portraits.GetPortrait(body) : null;
        panel.Show(view, battle.GetEnglishName(unit));
    }

    private BattleUnit FindHoveredUnit()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return null;
        }

        Vector2 worldPoint = worldCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        return fieldView.TryGetViewAt(worldPoint, out BattleUnitView view) ? view.Unit : null;
    }
}
