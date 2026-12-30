public enum BlackjackWinType
{
    None,
    Regular,
    NaturalBlackjack,
    FiveCardCharlie
}

public readonly struct BlackjackResolution
{
    // Outcome is from the player's perspective. WinType describes the winner's hand.
    public GameManager.BlackjackResult Outcome { get; }
    public BlackjackWinType? WinType { get; }
    public int? PlayerTotal { get; }
    public int? PlayerCardCount { get; }

    // The outcome-only GameManager API can resolve a round without hand details.
    internal BlackjackResolution(GameManager.BlackjackResult outcome, BlackjackWinType? winType,
        int? playerTotal, int? playerCardCount)
    {
        Outcome = outcome;
        WinType = winType;
        PlayerTotal = playerTotal;
        PlayerCardCount = playerCardCount;
    }
}
