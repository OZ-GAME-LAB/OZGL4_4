using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class CorePlayBlackjackTests
{
    private CardDataSO[] cards;

    [SetUp]
    public void SetUp()
    {
        cards = Resources.LoadAll<CardDataSO>("SOs/Cards");
    }

    [Test]
    public void StandingLetsDealerDrawToSeventeen()
    {
        var round = Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        round.Stand();

        Assert.AreEqual(18, round.Player.CurrentSum);
        Assert.AreEqual(17, round.Dealer.CurrentSum);
        Assert.AreEqual(3, round.Dealer.CardCount);
        Assert.AreEqual(GameManager.BlackjackResult.Win, round.Result);
    }

    [Test]
    public void BustEndsTheHandButKeepsEveryDrawnSummonCard()
    {
        var round = Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        round.Hit();

        Assert.AreEqual(GameManager.BlackjackResult.Loss, round.Result);
        Assert.IsFalse(round.CanHit);
        CollectionAssert.AreEqual(new[] {UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardSuit.Spades, UnitSummonCard.CardSuit.Clubs},
            round.CreateSummonCards().Select(card => card.Suit));
    }

    [Test]
    public void LowAceSummonsWithOnePointOfItsSuit()
    {
        var round = Deal("Heart_A", "Club_8", "Spade_6", "Diamond_9", "Club_8", "Diamond_8");
        round.Hit();
        round.Stand();
        var gameObject = new GameObject("Core blackjack test");
        try
        {
            var game = gameObject.AddComponent<GameManager>();
            Assert.IsTrue(game.TryStartRun(1, 0));
            Assert.IsTrue(game.TryStartBlackjack());
            Assert.IsTrue(game.TryCompleteBlackjack(game.CurrentRoundId, round.Result.Value, round.CreateSummonCards()));

            Assert.AreEqual(15, round.Player.CurrentSum);
            Assert.AreEqual(1, game.State.OwnedUnits[0].Strength);
            Assert.AreEqual(6, game.State.OwnedUnits[1].Agility);
            Assert.AreEqual(8, game.State.OwnedUnits[2].Luck);
        }
        finally
        {
            Object.DestroyImmediate(gameObject);
        }
    }

    private CorePlayBlackjack Deal(params string[] ids)
    {
        var deck = new DeckBase();
        foreach (string id in ids)
        {
            deck.AddCard(new CardInstance(cards.Single(card => card.CardID == id)));
        }
        return new CorePlayBlackjack(deck);
    }
}
