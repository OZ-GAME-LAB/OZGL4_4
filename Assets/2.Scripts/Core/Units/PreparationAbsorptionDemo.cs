using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PreparationAbsorptionDemo : MonoBehaviour
{
    [Serializable]
    private struct StartingUnit
    {
        public UnitSummonCard.CardSuit suit;
        public PreparationUnitView view;
    }

    [SerializeField] private GameManager gameManager;
    [SerializeField] private StartingUnit[] startingUnits = Array.Empty<StartingUnit>();
    [SerializeField] private TextMesh instructionLabel;

    private void Start()
    {
        if (gameManager == null || !gameManager.TryStartRun(2, 0) || !gameManager.TryStartBlackjack())
        {
            return;
        }

        var cards = new UnitSummonCard[startingUnits.Length];
        for (int i = 0; i < startingUnits.Length; i++)
        {
            var rank = (UnitSummonCard.CardRank)UnityEngine.Random.Range(
                (int)UnitSummonCard.CardRank.Ace, (int)UnitSummonCard.CardRank.King + 1);
            cards[i] = new UnitSummonCard(startingUnits[i].suit, rank);
        }

        if (!gameManager.TryCompleteBlackjack(GameManager.BlackjackResult.Win, cards))
        {
            return;
        }

        for (int i = 0; i < startingUnits.Length; i++)
        {
            PreparationUnitView view = startingUnits[i].view;
            if (view != null)
            {
                view.TryBind(gameManager.State, gameManager.State.OwnedUnits[i].InstanceId);
            }
        }

        if (instructionLabel != null)
        {
            instructionLabel.text = "Deployment\nSpace: test absorption";
        }
    }

    private void Update()
    {
        if (gameManager != null && gameManager.CurrentPhase == RoundPhase.Deployment
            && Keyboard.current?.spaceKey.isPressed == true
            && gameManager.TryStartBattle() && gameManager.TryCompleteBattle(true, 0) && gameManager.TryStartNextRound(0)
            && instructionLabel != null)
        {
            instructionLabel.text = "Preparation\nDrag one unit onto another";
        }
    }
}
