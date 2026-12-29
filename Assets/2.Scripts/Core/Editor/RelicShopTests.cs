using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEngine;

public sealed class RelicShopTests
{
    private GameManager game;
    private CardDataSO[] cards;

    [SetUp]
    public void SetUp()
    {
        game = new GameObject("Relic shop test").AddComponent<GameManager>();
        cards = Resources.LoadAll<CardDataSO>("SOs/Cards");
        Assert.That(game.TryStartRun(1, 80, cards), Is.True);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(game.gameObject);
    }

    [Test]
    public void ShopStopsProgressWhileOpenAndKeepsPurchasesUntilTheRunEnds()
    {
        var flat = LoadRelic("StrawberryShortcake");
        var percent = LoadRelic("SteelHelmet");
        var summon = new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Five);

        Assert.That(game.TryOpenRelicShop(), Is.False);
        Assert.That(game.TryStartBlackjack(), Is.True);
        Assert.That(game.TryOpenRelicShop(), Is.False);
        Assert.That(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win), Is.True);
        Assert.That(game.State.LastBlackjackResolution.HasValue, Is.True);
        var resolution = game.State.LastBlackjackResolution.Value;
        Assert.That(resolution.Outcome, Is.EqualTo(GameManager.BlackjackResult.Win));
        Assert.That(resolution.WinType, Is.Null);
        Assert.That(resolution.PlayerTotal, Is.Null);
        Assert.That(resolution.PlayerCardCount, Is.Null);
        Assert.That(game.TryBuyRelic(flat), Is.False);
        Assert.That(game.TryOpenRelicShop(), Is.True);
        Assert.That(game.TryBuyRelic(flat), Is.True);
        Assert.That(game.TryBuyRelic(flat), Is.False);
        Assert.That(game.State.Gold, Is.EqualTo(50));
        Assert.That(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[] { summon }), Is.False);
        game.CloseRelicShop();
        Assert.That(game.TryCompleteBlackjack(GameManager.BlackjackResult.Loss, new[] { summon }), Is.False);
        Assert.That(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[] { summon }), Is.True);
        Assert.That(game.State.OwnedUnits[0].Strength, Is.EqualTo(6));

        Assert.That(game.TryOpenRelicShop(), Is.True);
        Assert.That(game.CanAbsorbUnits, Is.False);
        Assert.That(game.TryStartBattle(), Is.False);
        Assert.That(game.TryBuyRelic(percent), Is.True);
        Assert.That(game.TryBuyRelic(LoadRelic("BlueberryParfait")), Is.False);
        Assert.That(game.State.Gold, Is.Zero);
        Assert.That(game.State.OwnedUnits[0].Strength, Is.EqualTo(6));
        game.CloseRelicShop();
        Assert.That(game.TryStartBattle(), Is.True);
        Assert.That(game.TryOpenRelicShop(), Is.False);
        Assert.That(game.TryCompleteBattle(true, 5), Is.True);
        Assert.That(game.TryStartNextRound(1), Is.True);
        Assert.That(game.TryStartBlackjack(), Is.True);
        Assert.That(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[] { summon }), Is.True);
        Assert.That(game.State.OwnedUnits[1].Strength, Is.EqualTo(8));
        Assert.That(game.State.OwnedRelics.Count, Is.EqualTo(2));
        Assert.That(game.State.Gold, Is.EqualTo(5));
        Assert.That(game.TryStartBattle(), Is.True);
        Assert.That(game.TryCompleteBattle(false, 0), Is.True);
        Assert.That(game.TryEndRun(), Is.True);
        Assert.That(game.TryStartRun(1, 80, cards), Is.True);
        Assert.That(game.State.OwnedRelics, Is.Empty);
    }

    [Test]
    public void DeckViewOverlaysTheShopAndResetsWhenTheRunEnds()
    {
        Assert.That(game.TryOpenDeckView(), Is.True);
        game.CloseDeckView();
        Assert.That(game.TryStartBlackjack(), Is.True);
        Assert.That(game.TryOpenDeckView(), Is.True);
        game.CloseDeckView();

        var result = GameManager.BlackjackResult.Win;
        Assert.That(game.TryResolveBlackjack(game.CurrentRoundId, result), Is.True);
        Assert.That(game.TryOpenRelicShop(), Is.True);
        Assert.That(game.TryOpenDeckView(), Is.True);
        game.CloseDeckView();
        Assert.That(game.IsRelicShopOpen, Is.True);
        game.CloseRelicShop();

        Assert.That(game.TryCompleteBlackjack(result), Is.True);
        Assert.That(game.TryOpenDeckView(), Is.True);
        Assert.That(game.CanAbsorbUnits, Is.False);
        game.CloseDeckView();
        Assert.That(game.CanAbsorbUnits, Is.True);
        Assert.That(game.TryStartBattle(), Is.True);
        Assert.That(game.TryOpenDeckView(), Is.True);
        game.CloseDeckView();

        Assert.That(game.TryCompleteBattle(true, 0), Is.True);
        Assert.That(game.TryOpenDeckView(), Is.True);
        Assert.That(game.TryEndRun(), Is.True);
        Assert.That(game.IsDeckViewOpen, Is.False);
        Assert.That(game.TryOpenDeckView(), Is.False);
    }

    private static RelicDataSO LoadRelic(string assetName)
    {
        var relic = Resources.Load<RelicDataSO>($"Relics/{assetName}");
        Assert.That(relic, Is.Not.Null);
        return relic;
    }
}
