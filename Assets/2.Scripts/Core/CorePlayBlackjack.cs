using System;
using System.Collections.Generic;

public sealed class CorePlayBlackjack
{
    private const int MaximumCards = 5;
    private readonly DeckBase deck;
    private readonly Func<CardInstance, Suit> getEffectiveSuit;
    private readonly Dictionary<CardInstance, Suit> dealtSuits = new Dictionary<CardInstance, Suit>();

    public Hand Player { get; } = new Hand();
    public Hand Dealer { get; } = new Hand();
    public GameManager.BlackjackResult? Result { get; private set; }
    public bool CanHit => !Result.HasValue && Player.CardCount < MaximumCards && deck.CardCount > 0;

    public CorePlayBlackjack(DeckBase deck, Func<CardInstance, Suit> getEffectiveSuit = null)
    {
        if (deck == null || deck.CardCount < 4)
        {
            throw new ArgumentException("Blackjack needs at least four cards.", nameof(deck));
        }

        this.deck = deck;
        this.getEffectiveSuit = getEffectiveSuit;
        for (int i = 0; i < 2; i++)
        {
            DrawTo(Player);
            DrawTo(Dealer);
        }

        if (Player.CurrentSum == 21)
        {
            Stand();
        }
    }

    public Suit GetDealtSuit(CardInstance card) => dealtSuits[card];

    public void Hit()
    {
        if (!CanHit)
        {
            return;
        }

        DrawTo(Player);
        if (Player.CurrentSum >= 21)
        {
            Stand();
        }
    }

    public void Stand()
    {
        if (Result.HasValue)
        {
            return;
        }

        if (Player.CurrentSum > 21)
        {
            Result = GameManager.BlackjackResult.Loss;
            return;
        }

        while (Dealer.CurrentSum < 17 && deck.CardCount > 0)
        {
            DrawTo(Dealer);
        }

        bool playerNatural = Player.CurrentSum == 21 && Player.CardCount == 2;
        bool dealerNatural = Dealer.CurrentSum == 21 && Dealer.CardCount == 2;
        if (playerNatural != dealerNatural)
        {
            Result = playerNatural ? GameManager.BlackjackResult.Win : GameManager.BlackjackResult.Loss;
        }
        else if (Dealer.CurrentSum > 21 || Player.CurrentSum > Dealer.CurrentSum)
        {
            Result = GameManager.BlackjackResult.Win;
        }
        else
        {
            Result = Player.CurrentSum == Dealer.CurrentSum
                ? GameManager.BlackjackResult.Draw
                : GameManager.BlackjackResult.Loss;
        }
    }

    public UnitSummonCard[] CreateSummonCards()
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

    private void DrawTo(Hand hand)
    {
        CardInstance card = deck.DrawCard();
        dealtSuits.Add(card, getEffectiveSuit?.Invoke(card) ?? card.Data.Suit);
        hand.AddCardToHand(card);
    }
}
