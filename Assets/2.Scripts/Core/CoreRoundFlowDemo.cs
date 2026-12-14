using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CoreRoundFlowDemo : MonoBehaviour
{
    [Serializable]
    private struct DemoUnit
    {
        public UnitSummonCard.CardSuit suit;
        public UnitSummonCard.CardRank rank;
        public PreparationUnitView view;
    }

    private const int StartingChips = 2;
    private const int VictoryGold = 5;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private DemoUnit[] firstRoundUnits = Array.Empty<DemoUnit>();
    [SerializeField] private DemoUnit[] secondRoundUnits = Array.Empty<DemoUnit>();
    [SerializeField] private TextMesh instructionLabel;

    private void Start()
    {
        if (gameManager == null || !gameManager.TryStartRun(StartingChips, 0))
        {
            return;
        }

        HideUnits(firstRoundUnits);
        HideUnits(secondRoundUnits);
        RefreshInstructions();
    }

    private void Update()
    {
        if (gameManager != null && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
        {
            Advance();
        }
    }

    private void Advance()
    {
        Guid roundId = gameManager.CurrentRoundId;
        switch (gameManager.CurrentPhase)
        {
            case RoundPhase.Preparation:
                gameManager.TryStartBlackjack();
                break;
            case RoundPhase.Blackjack:
                SubmitTestCards(roundId);
                break;
            case RoundPhase.Deployment:
                gameManager.TryStartBattle(roundId);
                break;
            case RoundPhase.Battle:
                bool won = gameManager.State.RoundNumber == 1;
                gameManager.TryCompleteBattle(roundId, won, won ? VictoryGold : 0);
                break;
            case RoundPhase.Result:
                if (gameManager.State.Chips > 0)
                {
                    gameManager.TryStartNextRound(0);
                }
                else
                {
                    gameManager.TryEndRun();
                }
                break;
        }

        RefreshInstructions();
    }

    private void SubmitTestCards(Guid roundId)
    {
        RunState state = gameManager.State;
        bool firstRound = state.RoundNumber == 1;
        DemoUnit[] units = firstRound ? firstRoundUnits : secondRoundUnits;
        int firstSummonIndex = state.OwnedUnits.Count;
        var cards = new UnitSummonCard[units.Length];
        for (int i = 0; i < units.Length; i++)
        {
            cards[i] = new UnitSummonCard(units[i].suit, units[i].rank);
        }

        GameManager.BlackjackResult result = firstRound ? GameManager.BlackjackResult.Win : GameManager.BlackjackResult.Draw;
        if (!gameManager.TryCompleteBlackjack(roundId, result, cards))
        {
            return;
        }

        for (int i = 0; i < units.Length; i++)
        {
            PreparationUnitView view = units[i].view;
            if (view != null && view.TryBind(state, state.OwnedUnits[firstSummonIndex + i].InstanceId))
            {
                view.gameObject.SetActive(true);
            }
        }
    }

    private static void HideUnits(DemoUnit[] units)
    {
        foreach (DemoUnit unit in units)
        {
            if (unit.view != null)
            {
                unit.view.gameObject.SetActive(false);
            }
        }
    }

    private void RefreshInstructions()
    {
        RunState state = gameManager.State;
        if (instructionLabel == null || state == null)
        {
            return;
        }

        RoundPhase phase = gameManager.CurrentPhase;
        string title = phase == RoundPhase.Inactive ? "Run ended" : $"Round {state.RoundNumber} / {phase}";
        string battleResult = gameManager.LastBattleWon == true ? "Victory" : "Defeat";
        string action = phase switch
        {
            RoundPhase.Preparation => "Space - Start blackjack",
            RoundPhase.Blackjack => "Space - Submit test cards",
            RoundPhase.Deployment => $"Blackjack {gameManager.LastBlackjackResult}   |   Drag to absorb   |   Space - Start battle",
            RoundPhase.Battle => "Space - Submit test battle result",
            RoundPhase.Result when state.Chips > 0 => $"{battleResult}   |   Space - Next round",
            RoundPhase.Result => $"{battleResult}   |   Space - End run",
            _ => $"Rounds played {state.RoundNumber}   |   Last battle {battleResult}"
        };

        instructionLabel.text = $"{title}   |   Chips {state.Chips}   |   Gold {state.Gold}\n{action}";
    }
}
