using System;

public sealed class CorePlayBlackjack
{
    private const int MaximumCards = 5;
    private readonly DeckBase deck;

    public Hand Player { get; } = new Hand();
    public Hand Dealer { get; } = new Hand();
    public GameManager.BlackjackResult? Result { get; private set; }
    public bool CanHit => !Result.HasValue && Player.CardCount < MaximumCards && deck.CardCount > 0;

    public CorePlayBlackjack(DeckBase deck)
    {
        if (deck == null || deck.CardCount < 4)
        {
            throw new ArgumentException("Blackjack needs at least four cards.", nameof(deck));
        }

        this.deck = deck;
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
            CardDataSO card = Player.Hands[i].Data;
            UnitSummonCard.CardSuit suit = card.Suit switch
            {
                Suit.Heart => UnitSummonCard.CardSuit.Hearts,
                Suit.Club => UnitSummonCard.CardSuit.Clubs,
                Suit.Spade => UnitSummonCard.CardSuit.Spades,
                Suit.Diamond => UnitSummonCard.CardSuit.Diamonds,
                _ => throw new InvalidOperationException($"Unsupported card suit: {card.Suit}")
            };

            bool aceIsLow = card.Rank == Rank.Ace && lowAces > 0;
            if (aceIsLow)
            {
                lowAces--;
            }

            cards[i] = new UnitSummonCard(suit, (UnitSummonCard.CardRank)card.Rank, aceIsLow);
        }

        return cards;
    }

    private void DrawTo(Hand hand)
    {
        hand.AddCardToHand(deck.DrawCard());
    }
}
