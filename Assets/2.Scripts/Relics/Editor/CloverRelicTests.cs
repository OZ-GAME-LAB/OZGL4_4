using System;
using System.Collections.Generic;
using System.Reflection;
using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEngine;
using SummonRank = UnitSummonCard.CardRank;
using SummonSuit = UnitSummonCard.CardSuit;

public sealed class CloverRelicTests
{
    private RelicDataSO clover;
    private RelicDataSO reward;
    private QuestRelicRun run;
    private List<RelicDataSO> owned;

    [SetUp]
    public void SetUp()
    {
        clover = Resources.Load<RelicDataSO>("Relics/TornLeafClover");
        reward = Resources.Load<RelicDataSO>("Relics/FiveLeafClover");
        Assert.IsNotNull(clover);
        Assert.IsNotNull(reward);
        run = new QuestRelicRun();
        owned = new List<RelicDataSO> { clover };
    }

    [Test]
    public void ShopChargesOnceAndOnlyOffersTheQuest()
    {
        Assert.AreEqual(RelicRarity.Epic, clover.Rarity);
        Assert.AreEqual(RelicOwnershipType.PermanentUnique, clover.OwnershipType);
        Assert.AreEqual(RelicRarity.Legendary, reward.Rarity);
        Assert.IsNotNull(clover.Icon);
        Assert.IsNotNull(reward.Icon);
        Assert.AreEqual(reward, ((QuestRelicEffectSO)clover.Effect).RewardRelic);
        var owner = new GameObject("Clover shop test");
        try
        {
            var game = owner.AddComponent<GameManager>();
            Assert.IsTrue(game.TryStartRun(1, 300));
            Assert.IsTrue(game.TryStartBlackjack());
            Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Draw));
            Assert.IsTrue(game.TryOpenRelicShop());
            Assert.IsFalse(game.TryBuyRelic(reward));
            Assert.IsTrue(game.TryBuyRelic(clover));
            Assert.IsFalse(game.TryBuyRelic(clover));
            Assert.AreEqual(150, game.State.Gold);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(owner);
        }
    }

    [Test]
    public void OnlyPlayerCharlieWinsCountAndTheThirdWinConvertsTheCurrentSummon()
    {
        Guid first = Guid.NewGuid();
        Assert.IsTrue(run.RecordBlackjackResult(first, true, owned, winType: BlackjackWinType.FiveCardCharlie));
        Assert.IsFalse(run.RecordBlackjackResult(first, true, owned, winType: BlackjackWinType.FiveCardCharlie));
        run.RecordRoundResult(first, true, owned);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned, winType: BlackjackWinType.Regular);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned, winType: BlackjackWinType.NaturalBlackjack);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned);
        run.RecordBlackjackResult(Guid.NewGuid(), null, owned, winType: BlackjackWinType.None);
        run.RecordBlackjackResult(Guid.NewGuid(), false, owned, winType: BlackjackWinType.FiveCardCharlie);
        Assert.AreEqual(1, run.GetProgress(clover));
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned, winType: BlackjackWinType.FiveCardCharlie);
        Assert.AreEqual(2, run.GetProgress(clover));
        var two = new UnitSummonCard(SummonSuit.Hearts, SummonRank.Two);
        Assert.AreEqual(SummonRank.Two, SummonStatRelics.GetEffectiveSummonCard(two, owned, true).Rank);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned, winType: BlackjackWinType.FiveCardCharlie);
        CollectionAssert.AreEqual(new[] { reward }, owned);
        Assert.AreEqual(3, run.GetProgress(clover));
        Assert.IsFalse(run.CanOfferQuest(clover, owned));
        Assert.AreEqual(SummonRank.Ten, SummonStatRelics.GetEffectiveSummonCard(two, owned, true).Rank);
        Assert.AreEqual(SummonRank.Two, SummonStatRelics.GetEffectiveSummonCard(two, owned, false).Rank);
        Assert.AreEqual(SummonRank.Two, two.Rank);
    }

    [Test]
    public void OrdinaryBlackjackQuestsCanProgressAlongsideTheClover()
    {
        var scarab = Resources.Load<RelicDataSO>("Relics/CursedScarab");
        owned.Add(scarab);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned);
        run.RecordBlackjackResult(Guid.NewGuid(), true, owned, winType: BlackjackWinType.FiveCardCharlie);
        Assert.AreEqual(2, run.GetProgress(scarab));
        Assert.AreEqual(1, run.GetProgress(clover));
        run.RecordBlackjackResult(Guid.NewGuid(), false, owned, winType: BlackjackWinType.FiveCardCharlie);
        CollectionAssert.AreEqual(new[] { clover }, owned);
        Assert.AreEqual(1, run.GetProgress(clover));
    }

    [TestCase(2)]
    [TestCase(3)]
    public void RestoredProgressSelectsTheCorrectRelic(int wins)
    {
        var restore = typeof(QuestRelicRun).GetMethod("TryRestoreProgress", BindingFlags.NonPublic | BindingFlags.Instance);
        object[] args = { clover, wins, null };
        Assert.IsTrue((bool)restore.Invoke(run, args));
        Assert.AreEqual(wins, run.GetProgress(clover));
        Assert.AreSame(wins == 3 ? reward : clover, args[2]);
    }

    [Test]
    public void CharlieTransformsAllFiveSummonsWithoutChangingTheOriginalCards()
    {
        var ranks = new[] { SummonRank.Two, SummonRank.Three, SummonRank.Four, SummonRank.Five, SummonRank.Six };
        var expected = new[] { SummonRank.Ten, SummonRank.Nine, SummonRank.Eight, SummonRank.Seven, SummonRank.Six };
        var relics = new[] { reward };
        for (int i = 0; i < ranks.Length; i++)
        {
            var original = new UnitSummonCard((SummonSuit)(i % 4 + 1), ranks[i]);
            var transformed = SummonStatRelics.GetEffectiveSummonCard(original, relics, true);
            Assert.AreEqual(expected[i], transformed.Rank);
            Assert.AreEqual(original.Suit, transformed.Suit);
            Assert.AreEqual(ranks[i], original.Rank);
        }
    }

    [TestCase(SummonRank.Ace, true, 11)]
    [TestCase(SummonRank.Ace, false, 11)]
    [TestCase(SummonRank.Seven, false, 5)]
    [TestCase(SummonRank.Eight, false, 4)]
    [TestCase(SummonRank.Nine, false, 3)]
    [TestCase(SummonRank.Ten, false, 2)]
    [TestCase(SummonRank.Jack, false, 2)]
    [TestCase(SummonRank.Queen, false, 2)]
    [TestCase(SummonRank.King, false, 2)]
    public void ReversalPrecedesStatBonusesAndKeepsTheWinModifier(SummonRank SummonRank, bool lowAce, int expected)
    {
        const BindingFlags constructor = BindingFlags.Instance | BindingFlags.NonPublic;
        var original = (UnitSummonCard)Activator.CreateInstance(typeof(UnitSummonCard), constructor,
            null, new object[] { SummonSuit.Hearts, SummonRank, lowAce, 10 }, null);
        var relics = new[] { reward, Resources.Load<RelicDataSO>("Relics/StrawberryShortcake") };
        var card = SummonStatRelics.GetEffectiveSummonCard(original, relics, true);
        var bonus = SummonStatRelics.CalculateBonus(card, relics);
        var unit = (OwnedUnit)Activator.CreateInstance(typeof(OwnedUnit), constructor, null, new object[] { card, bonus }, null);
        Assert.AreEqual(expected + 1, unit.Strength - unit.StrengthBreakdown.BlackjackAdjustment);
        Assert.AreEqual((int)Math.Ceiling((expected + 1) * 0.1m), unit.StrengthBreakdown.BlackjackAdjustment);
    }
}
