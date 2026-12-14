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

    public UnitSummonCard(CardSuit suit, CardRank rank)
    {
        Suit = suit;
        Rank = rank;
    }

    internal bool IsValid => (Suit is CardSuit.Hearts or CardSuit.Clubs or CardSuit.Spades or CardSuit.Diamonds)
        && (int)Rank >= (int)CardRank.Ace && (int)Rank <= (int)CardRank.King;

    internal int SummonValue => Rank switch
    {
        CardRank.Ace => 11,
        CardRank.Jack or CardRank.Queen or CardRank.King => 10,
        _ => (int)Rank
    };
}
