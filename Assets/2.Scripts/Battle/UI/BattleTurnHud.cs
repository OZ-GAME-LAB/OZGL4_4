using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BattleTurnHud : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [Tooltip("씬에 있는 전장 화면")]
    [SerializeField] private BattleFieldView fieldView;
    [SerializeField] private UnitPortraitCamera portraits;

    [Header("행동 순서")]
    [SerializeField] private GameObject orderPanel;
    [SerializeField] private TMP_Text roundLabel;
    [Tooltip("앞에서부터 채운다. 두 판의 칸 수만큼 둔다")]
    [SerializeField] private TurnOrderSlot[] slots;

    [Header("라운드 시작")]
    [SerializeField] private GameObject roundIntroPanel;
    [SerializeField] private TMP_Text roundIntroLabel;

    [Header("승패")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private Color victoryColor = Color.yellow;
    [SerializeField] private Color defeatColor = Color.red;
    [Tooltip("쓰러지는 연출이 끝나고 승패가 뜰 때까지(초)")]
    [Min(0f)]
    [SerializeField] private float resultDelay = 0.8f;

    private BattleUnit[] shownUnits; // 칸마다 띄운 유닛. 빈 칸은 null
    private TurnOrderSlot hoveredSlot;
    private bool isSubscribed;
    private bool isResultWaiting;
    private float resultLeft;

    private void Awake()
    {
        shownUnits = new BattleUnit[slots.Length];
    }

    private void OnEnable()
    {
        HideAll();
        if (battle == null || fieldView == null)
        {
            Debug.LogError("BattleManager나 전장 화면이 빠져 있어 행동 순서를 띄우지 않음", this);
            return;
        }

        isSubscribed = true;
        fieldView.TurnShown += OnTurnShown;
        fieldView.RoundIntroStarted += ShowRoundIntro;
        fieldView.RoundIntroEnded += HideRoundIntro;
        battle.BattleStarted += HideAll;
        battle.BattleCleared += HideAll;
        fieldView.Pointer.Changed += RefreshPointed;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].PointerEntered += OnSlotEntered;
            slots[i].PointerExited += OnSlotExited;
        }

        if (battle.Flow != null && !fieldView.IsBusy)
        {
            Refresh();
        }
    }

    private void OnDisable()
    {
        if (!isSubscribed)
        {
            return;
        }

        isSubscribed = false;
        fieldView.TurnShown -= OnTurnShown;
        fieldView.RoundIntroStarted -= ShowRoundIntro;
        fieldView.RoundIntroEnded -= HideRoundIntro;
        battle.BattleStarted -= HideAll;
        battle.BattleCleared -= HideAll;
        fieldView.Pointer.Changed -= RefreshPointed;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].PointerEntered -= OnSlotEntered;
            slots[i].PointerExited -= OnSlotExited;
        }

        HoverSlot(null);
    }

    private void Update()
    {
        if (!isResultWaiting)
        {
            return;
        }

        resultLeft -= Time.deltaTime;
        if (resultLeft <= 0f)
        {
            isResultWaiting = false;
            Refresh();
        }
    }

    private void OnTurnShown()
    {
        if (battle.Flow.IsFinished)
        {
            isResultWaiting = true;
            resultLeft = resultDelay;
            return;
        }

        Refresh();
    }

    private void ShowRoundIntro()
    {
        int round = battle.Flow.Round;
        roundLabel.SetText("ROUND {0}", round);
        roundIntroLabel.SetText("ROUND {0}", round);
        roundIntroPanel.SetActive(true);
    }

    private void HideRoundIntro()
    {
        roundIntroPanel.SetActive(false);
    }

    private void HideAll()
    {
        HideRoundIntro();
        isResultWaiting = false;
        HideOrder();
        resultPanel.SetActive(false);
    }

    private void Refresh()
    {
        BattleFlow flow = battle.Flow;
        resultPanel.SetActive(flow.IsFinished);
        if (flow.IsFinished)
        {
            HideOrder();
            ShowResult(flow.Result);
            return;
        }

        orderPanel.SetActive(true);
        roundLabel.SetText("ROUND {0}", flow.Round);
        ShowOrder(flow.Order, flow.CurrentUnit);
    }

    private void ShowResult(BattleResult result)
    {
        bool isVictory = result == BattleResult.Victory;
        resultLabel.SetText(isVictory ? "VICTORY" : "DEFEAT");
        resultLabel.color = isVictory ? victoryColor : defeatColor;
    }

    private void ShowOrder(IReadOnlyList<BattleUnit> order, BattleUnit currentUnit)
    {
        if (order.Count > slots.Length)
        {
            Debug.LogError($"행동 순서 칸이 모자람: 유닛 {order.Count}, 칸 {slots.Length}", this);
        }

        bool isDone = true;
        for (int i = 0; i < slots.Length; i++)
        {
            if (i >= order.Count)
            {
                shownUnits[i] = null;
                slots[i].Hide();
                if (slots[i] == hoveredSlot)
                {
                    hoveredSlot = null; // 꺼진 칸에는 마우스가 나갔다는 알림이 오지 않는다.
                }

                continue;
            }

            BattleUnit unit = order[i];
            bool isCurrent = unit == currentUnit;
            if (isCurrent)
            {
                isDone = false;
            }

            shownUnits[i] = unit;
            slots[i].Show(GetPortrait(unit), unit.Team, isCurrent, isDone);
        }

        HoverSlot(hoveredSlot); // 마우스가 그대로여도 그 칸의 유닛이 바뀌었을 수 있다.
        RefreshPointed();
    }

    private void HideOrder()
    {
        orderPanel.SetActive(false);
        HoverSlot(null); // 꺼진 칸에는 마우스가 나갔다는 알림이 오지 않는다.
    }

    private void OnSlotEntered(TurnOrderSlot slot)
    {
        HoverSlot(slot);
    }

    private void OnSlotExited(TurnOrderSlot slot)
    {
        // 옆 칸에 들어간 알림이 먼저 왔으면 그 칸을 그대로 둔다.
        if (slot == hoveredSlot)
        {
            HoverSlot(null);
        }
    }

    private void HoverSlot(TurnOrderSlot slot)
    {
        hoveredSlot = slot;
        if (fieldView == null || fieldView.Pointer == null)
        {
            return; // 씬이 닫힐 때는 전장 화면이 먼저 사라질 수 있다.
        }

        int index = slot == null ? -1 : Array.IndexOf(slots, slot);
        fieldView.Pointer.PointFromOrder(index < 0 ? null : shownUnits[index]);
    }

    private void RefreshPointed()
    {
        BattleUnit pointed = fieldView.Pointer.Unit;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].SetPointed(pointed != null && shownUnits[i] == pointed);
        }
    }

    private Texture GetPortrait(BattleUnit unit)
    {
        return battle.TryGetBody(unit, out UnitMotionAnimator body) ? portraits.GetPortrait(body) : null;
    }
}
