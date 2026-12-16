using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    public enum BlackjackResult
    {
        Win = 1,
        Loss,
        Draw
    }

    public RoundPhase CurrentPhase { get; private set; } = RoundPhase.Inactive;
    public RunState State { get; private set; }
    public Guid CurrentRoundId { get; private set; }
    public BlackjackResult? LastBlackjackResult { get; private set; }
    public bool? LastBattleWon { get; private set; }

    public bool CanAbsorbUnits => CurrentPhase == RoundPhase.Deployment;

    public event Action<RoundPhase> PhaseChanged;
    public event Action<OwnedUnit, Guid> UnitAbsorbed;

    public bool TryStartRun(int startingChips, int startingGold)
    {
        if (CurrentPhase != RoundPhase.Inactive || startingChips <= 0 || startingGold < 0)
        {
            return false;
        }

        State = new RunState(startingChips, startingGold);
        EnterPreparation();
        return true;
    }

    public bool TrySpendGold(int cost)
    {
        return CurrentPhase == RoundPhase.Preparation && State.TrySpendGold(cost);
    }

    public bool TryAbsorb(Guid targetId, Guid materialId)
    {
        if (!CanAbsorbUnits || !State.TryAbsorb(targetId, materialId, out OwnedUnit target))
        {
            return false;
        }

        UnitAbsorbed?.Invoke(target, materialId);
        return true;
    }

    public bool TryStartBlackjack()
    {
        if (CurrentPhase != RoundPhase.Preparation || !State.TrySpendChip())
        {
            return false;
        }

        SetPhase(RoundPhase.Blackjack);
        return true;
    }

    public bool TryCompleteBlackjack(BlackjackResult result)
    {
        return TryCompleteBlackjack(result, Array.Empty<UnitSummonCard>());
    }

    public bool TryCompleteBlackjack(BlackjackResult result, IReadOnlyList<UnitSummonCard> playerCards)
    {
        if (CurrentPhase != RoundPhase.Blackjack || !Enum.IsDefined(typeof(BlackjackResult), result)
            || !State.TryAddSummonedUnits(playerCards))
        {
            return false;
        }

        LastBlackjackResult = result;
        SetPhase(RoundPhase.Deployment);
        return true;
    }

    public bool TryCompleteBlackjack(Guid roundId, BlackjackResult result, IReadOnlyList<UnitSummonCard> playerCards)
    {
        return roundId == CurrentRoundId && TryCompleteBlackjack(result, playerCards);
    }

    public bool TryStartBattle()
    {
        if (CurrentPhase != RoundPhase.Deployment)
        {
            return false;
        }

        SetPhase(RoundPhase.Battle);
        return true;
    }

    public bool TryStartBattle(Guid roundId)
    {
        return roundId == CurrentRoundId && TryStartBattle();
    }

    public bool TryCompleteBattle(bool won, int goldReward)
    {
        if (CurrentPhase != RoundPhase.Battle || !State.TryGrantGold(goldReward))
        {
            return false;
        }

        LastBattleWon = won;
        SetPhase(RoundPhase.Result);
        return true;
    }

    public bool TryCompleteBattle(Guid roundId, bool won, int goldReward)
    {
        return roundId == CurrentRoundId && TryCompleteBattle(won, goldReward);
    }

    public bool TryStartNextRound(int chipsToGrant)
    {
        if (CurrentPhase != RoundPhase.Result || !State.TryAdvanceRound(chipsToGrant))
        {
            return false;
        }

        EnterPreparation();
        return true;
    }

    public bool TryEndRun()
    {
        if (CurrentPhase != RoundPhase.Result)
        {
            return false;
        }

        State = null;
        CurrentRoundId = Guid.Empty;
        LastBlackjackResult = null;
        LastBattleWon = null;
        SetPhase(RoundPhase.Inactive);
        return true;
    }

    private void EnterPreparation()
    {
        CurrentRoundId = Guid.NewGuid();
        LastBlackjackResult = null;
        LastBattleWon = null;
        SetPhase(RoundPhase.Preparation);
    }

    private void SetPhase(RoundPhase phase)
    {
        CurrentPhase = phase;
        PhaseChanged?.Invoke(phase);
    }
}
