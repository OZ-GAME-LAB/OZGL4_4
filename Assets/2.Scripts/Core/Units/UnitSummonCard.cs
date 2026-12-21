public readonly struct UnitSummonCard
{
    public enum CardSuit
    {
        Hearts = 1,
        Clubs,
        Spades,
        Diamonds
    }

    public enum CardRank
    {
        Ace = 1,
        Two,
        Three,
        Four,
        Five,
        Six,
        Seven,
        Eight,
        Nine,
        Ten,
        Jack,
        Queen,
        King
    }

    public CardSuit Suit { get; }
    public CardRank Rank { get; }
    internal int BlackjackStatPercent { get; }

    private readonly bool aceIsLow;

    public UnitSummonCard(CardSuit suit, CardRank rank) : this(suit, rank, false)
    {
    }

    internal UnitSummonCard(CardSuit suit, CardRank rank, bool aceIsLow, int blackjackStatPercent = 0)
    {
        Suit = suit;
        Rank = rank;
        this.aceIsLow = aceIsLow;
        BlackjackStatPercent = blackjackStatPercent;
    }

    internal bool IsValid => (Suit is CardSuit.Hearts or CardSuit.Clubs or CardSuit.Spades or CardSuit.Diamonds)
        && (int)Rank >= (int)CardRank.Ace && (int)Rank <= (int)CardRank.King;

    internal int SummonValue => Rank switch
    {
        CardRank.Ace => aceIsLow ? 1 : 11,
        CardRank.Jack or CardRank.Queen or CardRank.King => 10,
        _ => (int)Rank
    };
}
