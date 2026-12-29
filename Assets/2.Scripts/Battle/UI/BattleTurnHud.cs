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

    private bool isSubscribed;
    private bool isResultWaiting;
    private float resultLeft;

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
        orderPanel.SetActive(false);
        resultPanel.SetActive(false);
    }

    private void Refresh()
    {
        BattleFlow flow = battle.Flow;
        orderPanel.SetActive(!flow.IsFinished);
        resultPanel.SetActive(flow.IsFinished);
        if (flow.IsFinished)
        {
            ShowResult(flow.Result);
            return;
        }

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
                slots[i].Hide();
                continue;
            }

            BattleUnit unit = order[i];
            bool isCurrent = unit == currentUnit;
            if (isCurrent)
            {
                isDone = false;
            }

            slots[i].Show(GetPortrait(unit), unit.Team, isCurrent, isDone);
        }
    }

    private Texture GetPortrait(BattleUnit unit)
    {
        return battle.TryGetBody(unit, out UnitMotionAnimator body) ? portraits.GetPortrait(body) : null;
    }
}
