using System;
using System.Collections.Generic;
using System.Linq;

public sealed class RunBlackjackBridge : IDisposable
{
    private readonly GameManager game;
    private readonly BlackjackManager manager;
    private readonly Dictionary<CardInstance, Suit> dealtSuits = new Dictionary<CardInstance, Suit>();
    private readonly Dictionary<CardInstance, CardInstance> originalCards = new();
    private readonly HashSet<CardInstance> convertedAces = new();
    private Guid roundId;
    private UnitSummonCard[] summonCards;
    private CardInstance[] resolvedPlayerCards;
    private int resolvedPlayerTotal;

    public Hand Player => manager.DeckManager.PlayerHand;
    public Hand Dealer => manager.DeckManager.DealerHand;
    public IReadOnlyList<CardInstance> PlayerCards => resolvedPlayerCards ?? Player.Hands;
    public int PlayerTotal => resolvedPlayerCards == null ? Player.CurrentSum : resolvedPlayerTotal;
    public bool IsNaturalBlackjackWin { get; private set; }
    internal bool IsDealerNaturalBlackjackWin { get; private set; }
    internal bool IsPlayerCharlieWin { get; private set; }
    internal bool IsDealerCharlieWin { get; private set; }
    public int SummonStatModifierPercent { get; private set; }
    internal IReadOnlyList<UnitSummonCard> SummonCards => summonCards ?? Array.Empty<UnitSummonCard>();
    internal IReadOnlyList<CardInstance> AceCandidates { get; private set; } = Array.Empty<CardInstance>();
    internal int AceSelectionCount { get; private set; }
    // A win returns twice the stake to the run's int balance.
    internal int MaxBetGold => game.State is RunState run ? Math.Min(run.Gold, int.MaxValue - run.Gold) : 0;
    internal bool IsPlayerTurn => manager.CurrentState == BlackjackState.PlayerTurn;
    public bool CanHit => IsPlayerTurn
        && !Player.IsFiveCardCharlie && Player.CurrentSum < 21 && manager.DeckManager.Deck.CardCount > 0;

    public RunBlackjackBridge(GameManager game, BlackjackManager manager)
    {
        this.game = game;
        this.manager = manager;
    }

    public bool TryDeal(int betGold = 0)
    {
        if (game.CurrentPhase != RoundPhase.Preparation || manager.CurrentState != BlackjackState.None
            || game.State.PlayerDeck.Count < 4 || game.State.Chips == 0 || manager.BettingGold != 0
            || betGold < 0 || betGold > MaxBetGold)
        {
            return false;
        }

        if (betGold > 0)
        {
            // The teammate's betting API only increments the stake after a successful debit.
            // The debit must happen before the core leaves Preparation.
            manager.Betting(betGold);
            if (manager.BettingGold != betGold)
            {
                return false;
            }
        }

        if (!game.TryStartBlackjack())
        {
            return false;
        }

        Clear();
        roundId = game.CurrentRoundId;
        // The run owns the original cards. Changed ranks use matching faces for this deal.
        RunState run = game.State;
        foreach (CardInstance original in run.PlayerDeck)
        {
            CardDataSO data = run.GetDealingCardData(original);
            CardInstance dealt = data == original.Data ? original : new CardInstance(data);
            manager.DeckManager.Deck.AddCard(dealt);
            dealtSuits.Add(dealt, run.GetEffectiveSuit(original));
            originalCards.Add(dealt, original);
        }

        // Listen before starting the deal so opening naturals are handled here too.
        manager.BlackjackResultEvent += OnBlackjackResult;
        manager.StartBlackjack();
        return true;
    }

    public void Hit()
    {
        if (CanHit)
        {
            manager.PlayerHit();
        }
    }

    internal void Stand()
    {
        if (IsPlayerTurn)
        {
            manager.PlayerStand();
        }
    }

    public Suit GetDealtSuit(CardInstance card) => dealtSuits[card];

    internal Rank GetDealtRank(CardInstance card) => convertedAces.Contains(card) ? Rank.Ace : card.Data.Rank;

    private void OnBlackjackResult(BlackjackResult outcome)
    {
        GameManager.BlackjackResult? result = outcome switch
        {
            BlackjackResult.PlayerWin or BlackjackResult.PSpecialWin => GameManager.BlackjackResult.Win,
            BlackjackResult.DealerWin or BlackjackResult.DSpecialWin => GameManager.BlackjackResult.Loss,
            BlackjackResult.Draw => GameManager.BlackjackResult.Draw,
            _ => null
        };
        if (result == null || game.CurrentPhase != RoundPhase.Blackjack || game.CurrentRoundId != roundId)
        {
            return;
        }

        Dispose();
        resolvedPlayerCards = Player.Hands.ToArray();
        resolvedPlayerTotal = Player.CurrentSum;
        IsNaturalBlackjackWin = result == GameManager.BlackjackResult.Win && Player.IsBlackjack;
        IsDealerNaturalBlackjackWin = outcome == BlackjackResult.DSpecialWin && Dealer.IsBlackjack;
        IsPlayerCharlieWin = result == GameManager.BlackjackResult.Win && Player.IsFiveCardCharlie;
        IsDealerCharlieWin = outcome == BlackjackResult.DSpecialWin && Dealer.IsFiveCardCharlie;
        SummonStatModifierPercent = result switch
        {
            GameManager.BlackjackResult.Win => resolvedPlayerTotal == 21 ? 20 : 10,
            GameManager.BlackjackResult.Loss => Player.IsBust ? -20 : -10,
            _ => 0
        };
        summonCards = CreateSummonCards();
        BlackjackWinType winType = result.Value switch
        {
            GameManager.BlackjackResult.Draw => BlackjackWinType.None,
            _ when IsNaturalBlackjackWin || IsDealerNaturalBlackjackWin => BlackjackWinType.NaturalBlackjack,
            _ when IsPlayerCharlieWin || IsDealerCharlieWin => BlackjackWinType.FiveCardCharlie,
            _ => BlackjackWinType.Regular
        };
        var resolution = new BlackjackResolution(result.Value, winType, resolvedPlayerTotal, resolvedPlayerCards.Length);
        if (!game.TryResolveBlackjack(roundId, resolution) || !game.State.HasPendingAceConversion) return;

        RunState run = game.State;
        CardInstance[] hand = resolvedPlayerCards.Select(card => originalCards[card]).ToArray();
        AceSelectionCount = run.GetAceSelectionCount(hand);
        AceCandidates = resolvedPlayerCards.Where(card => run.GetEffectiveRank(originalCards[card]) != Rank.Ace).ToArray();
        if (AceSelectionCount == 0) TryConvertAces(Array.Empty<CardInstance>());
    }

    internal bool TryConvertAces(IReadOnlyList<CardInstance> selectedCards)
    {
        if (game.CurrentPhase != RoundPhase.BlackjackResolved || game.CurrentRoundId != roundId
            || !game.State.HasPendingAceConversion || selectedCards == null
            || selectedCards.Any(card => !AceCandidates.Contains(card))) return false;

        RunState run = game.State;
        CardInstance[] hand = resolvedPlayerCards.Select(card => originalCards[card]).ToArray();
        CardInstance[] selectedOriginals = selectedCards.Select(card => originalCards[card]).ToArray();
        if (!run.TryConvertAces(hand, selectedOriginals)) return false;

        convertedAces.UnionWith(selectedCards);
        AceCandidates = Array.Empty<CardInstance>();
        AceSelectionCount = 0;
        summonCards = CreateSummonCards();
        return true;
    }

    public void Dispose()
    {
        if (manager != null)
        {
            manager.BlackjackResultEvent -= OnBlackjackResult;
        }
    }

    public bool TrySummon()
    {
        if (game.CurrentPhase != RoundPhase.BlackjackResolved || game.IsDeckViewOpen
            || game.LastBlackjackResult is not GameManager.BlackjackResult result
            || !game.TryCompleteBlackjack(roundId, result, summonCards))
        {
            return false;
        }

        if (manager.CurrentState == BlackjackState.Result)
        {
            manager.ConfirmResult();
        }

        return true;
    }

    public void Clear()
    {
        Dispose();
        roundId = Guid.Empty;
        summonCards = null;
        resolvedPlayerCards = null;
        resolvedPlayerTotal = 0;
        IsNaturalBlackjackWin = false;
        IsDealerNaturalBlackjackWin = false;
        IsPlayerCharlieWin = false;
        IsDealerCharlieWin = false;
        SummonStatModifierPercent = 0;
        dealtSuits.Clear();
        originalCards.Clear();
        convertedAces.Clear();
        AceCandidates = Array.Empty<CardInstance>();
        AceSelectionCount = 0;
        while (Player.CardCount > 0) manager.DeckManager.ReturnCardToDeck(Player);
        while (Dealer.CardCount > 0) manager.DeckManager.ReturnCardToDeck(Dealer);
        var deck = manager.DeckManager.Deck;
        while (deck.CardCount > 0) deck.DrawCard();
    }

    private UnitSummonCard[] CreateSummonCards()
    {
        var cards = new UnitSummonCard[resolvedPlayerCards.Length];
        int baseTotal = resolvedPlayerCards.Sum(card => convertedAces.Contains(card) ? 11 : card.Data.GetBaseValue());
        int lowAces = (baseTotal - resolvedPlayerTotal) / 10;
        if (convertedAces.Count > 0)
        {
            // 소환에 쓰는 에이스 값만 다시 계산하고 이미 정산한 블랙잭 결과는 유지한다.
            int aceCount = resolvedPlayerCards.Count(card => GetDealtRank(card) == Rank.Ace);
            lowAces = Math.Min(aceCount, Math.Max(0, (baseTotal - 21 + 9) / 10));
        }

        for (int i = 0; i < cards.Length; i++)
        {
            CardInstance card = resolvedPlayerCards[i];
            Suit dealtSuit = GetDealtSuit(card);
            UnitSummonCard.CardSuit suit = dealtSuit switch
            {
                Suit.Heart => UnitSummonCard.CardSuit.Hearts,
                Suit.Club => UnitSummonCard.CardSuit.Clubs,
                Suit.Spade => UnitSummonCard.CardSuit.Spades,
                Suit.Diamond => UnitSummonCard.CardSuit.Diamonds,
                _ => throw new InvalidOperationException($"Unsupported card suit: {dealtSuit}")
            };

            Rank rank = GetDealtRank(card);
            bool aceIsLow = rank == Rank.Ace && lowAces > 0;
            if (aceIsLow)
            {
                lowAces--;
            }

            cards[i] = new UnitSummonCard(suit, (UnitSummonCard.CardRank)rank,
                aceIsLow, SummonStatModifierPercent);
        }

        return cards;
    }
}
