using System;
using System.Collections.Generic;

public sealed class RunBlackjackBridge
{
    private const int MaximumCards = 5;
    private readonly GameManager game;
    private readonly BlackjackManager manager;
    private readonly Dictionary<CardInstance, Suit> dealtSuits = new Dictionary<CardInstance, Suit>();
    private Guid roundId;
    private UnitSummonCard[] summonCards;

    public Hand Player => manager.DeckManager.PlayerHand;
    public Hand Dealer => manager.DeckManager.DealerHand;
    public bool CanHit => manager.CurrentState == BlackjackState.PlayerTurn
        && Player.CardCount < MaximumCards && manager.DeckManager.Deck.CardCount > 0;

    public RunBlackjackBridge(GameManager game, BlackjackManager manager)
    {
        this.game = game;
        this.manager = manager;
    }

    public bool TryDeal()
    {
        if (game.CurrentPhase != RoundPhase.Preparation || manager.CurrentState != BlackjackState.None
            || game.State.PlayerDeck.Count < 4 || !game.TryStartBlackjack())
        {
            return false;
        }

        Clear();
        roundId = game.CurrentRoundId;
        // The core scene disables DeckManager.Start. The run owns the cards and their seals.
        foreach (CardInstance card in game.State.PlayerDeck)
        {
            manager.DeckManager.Deck.AddCard(card);
            dealtSuits.Add(card, game.State.GetEffectiveSuit(card));
        }

        // A natural can finish synchronously during the initial deal.
        manager.BlackjackStateChanged += OnBlackjackStateChanged;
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

    public Suit GetDealtSuit(CardInstance card) => dealtSuits[card];

    private void OnBlackjackStateChanged(BlackjackState state)
    {
        if (state != BlackjackState.None)
        {
            return;
        }

        manager.BlackjackStateChanged -= OnBlackjackStateChanged;
        summonCards = CreateSummonCards();
        game.TryResolveBlackjack(roundId, ReadResult());
    }

    // BlackjackManager logs its result but only publishes state. Read the settled hands
    // without revealing a dealer card that DealerAI deliberately left face down.
    private GameManager.BlackjackResult ReadResult()
    {
        if (Player.IsBust) return GameManager.BlackjackResult.Loss;
        if (Dealer.IsBust) return GameManager.BlackjackResult.Win;
        if (Player.IsBlackjack != Dealer.IsBlackjack)
        {
            return Player.IsBlackjack ? GameManager.BlackjackResult.Win : GameManager.BlackjackResult.Loss;
        }

        if (Player.CurrentSum == Dealer.CurrentSum) return GameManager.BlackjackResult.Draw;
        return Player.CurrentSum > Dealer.CurrentSum ? GameManager.BlackjackResult.Win : GameManager.BlackjackResult.Loss;
    }

    public bool TrySummon()
    {
        return game.CurrentPhase == RoundPhase.BlackjackResolved && !game.IsDeckViewOpen
            && game.LastBlackjackResult is GameManager.BlackjackResult result
            && game.TryCompleteBlackjack(roundId, result, summonCards);
    }

    public void Clear()
    {
        manager.BlackjackStateChanged -= OnBlackjackStateChanged;
        summonCards = null;
        dealtSuits.Clear();
        while (Player.CardCount > 0) manager.DeckManager.ReturnCardToDeck(Player);
        while (Dealer.CardCount > 0) manager.DeckManager.ReturnCardToDeck(Dealer);
        var deck = manager.DeckManager.Deck;
        while (deck.CardCount > 0) deck.DrawCard();
    }

    private UnitSummonCard[] CreateSummonCards()
    {
        var cards = new UnitSummonCard[Player.CardCount];
        int baseTotal = 0;
        foreach (CardInstance card in Player.Hands)
        {
            baseTotal += card.Data.GetBaseValue();
        }

        int lowAces = (baseTotal - Player.CurrentSum) / 10;
        for (int i = 0; i < cards.Length; i++)
        {
            CardInstance card = Player.Hands[i];
            Suit dealtSuit = GetDealtSuit(card);
            UnitSummonCard.CardSuit suit = dealtSuit switch
            {
                Suit.Heart => UnitSummonCard.CardSuit.Hearts,
                Suit.Club => UnitSummonCard.CardSuit.Clubs,
                Suit.Spade => UnitSummonCard.CardSuit.Spades,
                Suit.Diamond => UnitSummonCard.CardSuit.Diamonds,
                _ => throw new InvalidOperationException($"Unsupported card suit: {dealtSuit}")
            };

            bool aceIsLow = card.Data.Rank == Rank.Ace && lowAces > 0;
            if (aceIsLow)
            {
                lowAces--;
            }

            cards[i] = new UnitSummonCard(suit, (UnitSummonCard.CardRank)card.Data.Rank, aceIsLow);
        }

        return cards;
    }
}
