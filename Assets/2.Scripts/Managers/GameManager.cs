using System;
using System.Collections.Generic;
using BlackjackRoguelike.Relics;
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

    public bool CanAbsorbUnits => CurrentPhase == RoundPhase.Deployment && !IsRelicShopOpen && !IsDeckViewOpen;
    public bool CanOpenRelicShop => (CurrentPhase is RoundPhase.BlackjackResolved or RoundPhase.Deployment)
        && !State.IsRelicShopBlocked && !State.HasPendingAceConversion;
    public bool IsRelicShopOpen { get; private set; }
    public bool IsDeckViewOpen { get; private set; }

    public event Action<RoundPhase> PhaseChanged;
    public event Action<OwnedUnit, Guid> UnitAbsorbed;

    public bool TryStartRun(int startingChips, int startingGold, IReadOnlyList<CardDataSO> deckCards = null)
    {
        if (CurrentPhase != RoundPhase.Inactive || startingChips <= 0 || startingGold < 0)
        {
            return false;
        }

        State = new RunState(startingChips, startingGold, deckCards);
        EnterPreparation();
        return true;
    }

    internal bool TryResumeRun(RunState state, bool stageWon)
    {
        if (CurrentPhase != RoundPhase.Inactive || state == null)
        {
            return false;
        }

        State = state;
        if (stageWon)
        {
            CurrentRoundId = Guid.NewGuid();
            LastBattleWon = true;
            SetPhase(RoundPhase.Result);
        }
        else
        {
            EnterPreparation();
        }
        return true;
    }

    public bool TrySpendGold(int cost)
    {
        return CurrentPhase == RoundPhase.Preparation && State.TrySpendGold(cost);
    }

    public bool TryOpenRelicShop()
    {
        if (!CanOpenRelicShop || IsRelicShopOpen)
        {
            return false;
        }

        IsRelicShopOpen = true;
        return true;
    }

    public void CloseRelicShop()
    {
        IsRelicShopOpen = false;
    }

    public bool TryBuyRelic(RelicDataSO relic, IReadOnlyList<CardInstance> selectedCards = null)
    {
        if (!IsRelicShopOpen || !CanOpenRelicShop || !State.TryBuyRelic(relic, selectedCards)) return false;

        if (State.IsRelicShopBlocked) CloseRelicShop();
        return true;
    }

    public bool TryOpenDeckView()
    {
        if (State == null || State.HasPendingAceConversion || IsDeckViewOpen)
        {
            return false;
        }

        IsDeckViewOpen = true;
        return true;
    }

    public void CloseDeckView()
    {
        IsDeckViewOpen = false;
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

    public bool TryResolveBlackjack(Guid roundId, BlackjackResult result) =>
        TryResolveBlackjack(roundId, new BlackjackResolution(result,
            result == BlackjackResult.Draw ? BlackjackWinType.None : null, null, null));

    internal bool TryResolveBlackjack(Guid roundId, BlackjackResolution resolution)
    {
        if (roundId != CurrentRoundId || CurrentPhase != RoundPhase.Blackjack
            || !Enum.IsDefined(typeof(BlackjackResult), resolution.Outcome))
        {
            return false;
        }

        LastBlackjackResult = resolution.Outcome;
        State.RecordBlackjackResult(roundId, resolution);
        SetPhase(RoundPhase.BlackjackResolved);
        return true;
    }

    public bool TryCompleteBlackjack(BlackjackResult result, IReadOnlyList<UnitSummonCard> playerCards)
    {
        bool canSummon = (CurrentPhase == RoundPhase.Blackjack && !State.HasBlackjackQuest)
            || (CurrentPhase == RoundPhase.BlackjackResolved && LastBlackjackResult == result);
        if (!canSummon || State.HasPendingAceConversion || IsRelicShopOpen || !Enum.IsDefined(typeof(BlackjackResult), result)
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
        if (CurrentPhase != RoundPhase.Deployment || IsRelicShopOpen)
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
        if (CurrentPhase != RoundPhase.Battle || !State.TryGrantRoundGold(goldReward))
        {
            return false;
        }

        LastBattleWon = won;
        State.RecordRoundResult(CurrentRoundId, won);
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

        CloseDeckView();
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
