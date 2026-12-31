using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RunCheckpointTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private Scene scene;
    private CoreRoundFlowDemo demo;
    private GameManager game;
    private BattleManager battle;
    private string savePath;

    [SetUp]
    public void SetUp()
    {
        savePath = Path.Combine(Path.GetTempPath(), $"core-checkpoint-{Guid.NewGuid():N}.json");
        OpenLobby();
    }

    [TearDown]
    public void TearDown()
    {
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        File.Delete(savePath);
        File.Delete(savePath + ".tmp");
    }

    [Test]
    public void ContinueAfterVictoryRestoresRewardsUnitsFormationAndRelicCards()
    {
        Invoke(demo, "StartRunFromLobby");
        var state = game.State;
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryOpenRelicShop());
        var selected = new[] { "Heart_8", "Heart_7", "Spade_8" }
            .Select(id => state.PlayerDeck.Single(card => card.Data.CardID == id)).ToArray();
        Assert.IsTrue(game.TryBuyRelic(GetRelic("SuitSealClub"), selected));
        Assert.IsTrue(game.TryBuyRelic(GetRelic("RaisinCake"), selected));
        Assert.IsTrue(game.TryBuyRelic(GetRelic("SteelHelmet")));
        game.CloseRelicShop();

        var summon = new[] {
            new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Ace),
            new UnitSummonCard(UnitSummonCard.CardSuit.Spades, UnitSummonCard.CardRank.Seven)
        };
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, summon));
        var unit = state.OwnedUnits[0];
        Assert.IsTrue(game.TryAbsorb(unit.InstanceId, state.OwnedUnits[1].InstanceId));
        var slot = new GridPosition(GridLine.Back, 2);
        Assert.IsTrue(battle.Deployment.Place(battle.Deployment.Units.Single(), slot));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 17));
        int victoryGold = state.Gold;

        OpenLobby();
        Assert.IsNull(game.State);
        SelectContinue();
        Assert.AreEqual(RoundPhase.Result, game.CurrentPhase);
        Assert.AreEqual(true, game.LastBattleWon);
        Assert.AreEqual(1, game.State.RoundNumber);
        Assert.AreEqual(victoryGold, game.State.Gold);
        Assert.AreEqual(0, game.State.Chips);
        CollectionAssert.AreEqual(new[] { GetRelic("SteelHelmet") }, game.State.OwnedRelics);
        Assert.AreEqual(52, game.State.PlayerDeck.Count);
        var restored = game.State.OwnedUnits.Single();
        Assert.AreEqual(unit.InstanceId, restored.InstanceId);
        Assert.AreEqual(unit.StrengthBreakdown, restored.StrengthBreakdown);
        Assert.AreEqual(unit.AgilityBreakdown, restored.AgilityBreakdown);
        var heartEight = game.State.PlayerDeck.Single(card => card.Data.CardID == "Heart_8");
        Assert.AreEqual(Suit.Club, game.State.GetEffectiveSuit(heartEight));
        Assert.AreEqual(Rank.Ten, game.State.GetEffectiveRank(heartEight));
        Assert.AreEqual(Rank.Eight, heartEight.Data.Rank);

        Invoke(demo, "ContinueRun");
        Assert.AreEqual(2, game.State.RoundNumber);
        Assert.AreEqual(1, game.State.Chips);
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win));
        var restoreFormation = typeof(RunState).GetMethod("RestoreStartingFormation", PrivateInstance);
        restoreFormation.Invoke(game.State, new object[] { battle.Deployment });
        Assert.AreEqual(unit.InstanceId.ToString(), battle.Deployment.Grid.GetUnit(slot)?.Id);
    }

    [Test]
    public void PirateMapAndTreasureChestRestoreAcrossStagesAndBoostOnlyGoldGains()
    {
        var map = GetRelic("PirateTreasureMap");
        var chest = GetRelic("PirateKingTreasureChest");
        Invoke(demo, "StartRunFromLobby");
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryOpenRelicShop());
        int goldBeforePurchase = game.State.Gold;
        Assert.IsFalse(game.TryBuyRelic(chest));
        Assert.IsTrue(game.TryBuyRelic(map));
        Assert.AreEqual(goldBeforePurchase - 75, game.State.Gold);
        Assert.IsFalse(game.TryBuyRelic(map));
        game.CloseRelicShop();

        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 17));
        Assert.IsFalse(game.TryCompleteBattle(true, 17));
        Invoke(demo, "ContinueRun");
        WinStage();

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(2, game.State.RoundNumber);
        Assert.AreEqual(2, Invoke(game.State, "GetQuestProgress", map));
        Assert.IsTrue(game.State.OwnsRelic(map));
        Invoke(demo, "ContinueRun");
        int goldBeforeThirdWin = game.State.Gold;
        WinStage();
        Assert.AreEqual(goldBeforeThirdWin + 17, game.State.Gold);
        Assert.That(game.State.OwnedRelics, Is.EqualTo(new[] { chest }));

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(3, game.State.RoundNumber);
        Assert.That(game.State.OwnedRelics, Is.EqualTo(new[] { chest }));
        Invoke(demo, "ContinueRun");

        var blackjack = demo.GetComponent<BlackjackManager>();
        int goldBeforeBets = game.State.Gold;
        blackjack.Betting(10);
        Assert.AreEqual(goldBeforeBets - 10, game.State.Gold);
        blackjack.DecreaseBetting(10);
        Assert.AreEqual(goldBeforeBets, game.State.Gold);

        blackjack.Betting(50);
        Invoke(blackjack, "FinishGame", BlackjackResult.Draw);
        Assert.AreEqual(goldBeforeBets, game.State.Gold);
        blackjack.ConfirmResult();
        blackjack.Betting(50);
        Invoke(blackjack, "FinishGame", BlackjackResult.PlayerWin);
        Assert.AreEqual(goldBeforeBets + 60, game.State.Gold);
        blackjack.ConfirmResult();

        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsFalse(game.TryBuyRelic(map));
        game.CloseRelicShop();
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 17));
        Assert.AreEqual(goldBeforeBets + 60 + 20, game.State.Gold);
    }

    [Test]
    public void ScarabSurvivesADrawIsDestroyedOnLossAndCanBeRepurchasedInTheSameRun()
    {
        var scarab = GetRelic("CursedScarab");
        Assert.IsTrue(game.TryStartRun(1, 300, (CardDataSO[])ReadField("deckCards")));
        Assert.AreEqual(1f, game.State.AllyDamageTakenMultiplier);
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(scarab));
        Assert.AreEqual(1.2f, game.State.AllyDamageTakenMultiplier);
        Assert.AreEqual(180, game.State.Gold);
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Draw);
        Invoke(demo, "ContinueRun");

        ResolveBlackjack(GameManager.BlackjackResult.Win);
        Assert.AreEqual(1, Invoke(game.State, "GetQuestProgress", scarab));
        FinishStage(GameManager.BlackjackResult.Win);
        Invoke(demo, "ContinueRun");

        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.State.OwnsRelic(scarab));
        Assert.AreEqual(1.2f, game.State.AllyDamageTakenMultiplier);
        Assert.AreEqual(1, Invoke(game.State, "GetQuestProgress", scarab));
        FinishStage(GameManager.BlackjackResult.Draw);
        Invoke(demo, "ContinueRun");

        ResolveBlackjack(GameManager.BlackjackResult.Loss);
        Assert.IsFalse(game.State.OwnsRelic(scarab));
        Assert.AreEqual(1f, game.State.AllyDamageTakenMultiplier);
        Assert.AreEqual(0, Invoke(game.State, "GetQuestProgress", scarab));
        BuyQuestFromShop(scarab);
        Assert.AreEqual(60, game.State.Gold);
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Loss);

        OpenLobby();
        SelectContinue();
        Assert.That(game.State.OwnedRelics, Is.EqualTo(new[] { scarab }));
        Assert.AreEqual(1.2f, game.State.AllyDamageTakenMultiplier);
        Assert.AreEqual(0, Invoke(game.State, "GetQuestProgress", scarab));
    }

    [Test]
    public void ScarabDamageTakenMultiplierReturnsToNormalAfterQuestCompletion()
    {
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(GetRelic("CursedScarab")));
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Draw);

        for (int wins = 0; wins < 2; wins++)
        {
            Invoke(demo, "ContinueRun");
            ResolveBlackjack(GameManager.BlackjackResult.Win);
            Assert.AreEqual(1.2f, game.State.AllyDamageTakenMultiplier);
            FinishStage(GameManager.BlackjackResult.Win);
        }

        Invoke(demo, "ContinueRun");
        ResolveBlackjack(GameManager.BlackjackResult.Win);
        Assert.IsTrue(game.State.OwnsRelic(GetRelic("RadiantScarabOfTheSunGod")));
        Assert.AreEqual(1f, game.State.AllyDamageTakenMultiplier);
    }

    [Test]
    public void ElDoradoMapBlocksTheShopAndReturnsToStockAfterDefeat()
    {
        var map = GetRelic("MapToElDorado");
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(map));
        Assert.AreEqual(30, game.State.Gold);
        Assert.IsFalse(game.IsRelicShopOpen);
        Assert.IsFalse(game.TryOpenRelicShop());
        Assert.IsFalse(game.TryBuyRelic(GetRelic("StrawberryShortcake")));
        FinishStage(GameManager.BlackjackResult.Draw);
        Invoke(demo, "ContinueRun");

        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsFalse(game.TryOpenRelicShop());
        FinishStage(GameManager.BlackjackResult.Draw, won: false);
        Assert.IsFalse(game.State.OwnsRelic(map));
        Assert.AreEqual(0, Invoke(game.State, "GetQuestProgress", map));
        OpenLobby();
        Assert.IsNull(ReadField("savedRun"));
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        BuyQuestFromShop(map);
    }

    [Test]
    public void ElDoradoHeartRestoresAndGrantsInterestFromTheBalanceBeforePayout()
    {
        var map = GetRelic("MapToElDorado");
        var heart = GetRelic("HeartOfElDorado");
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(map));
        FinishStage(GameManager.BlackjackResult.Draw, reward: 17);
        Assert.AreEqual(1f, game.State.AllyDamageDealtMultiplier);
        Invoke(demo, "ContinueRun");
        WinStage();

        OpenLobby();
        SelectContinue();
        Assert.IsTrue(game.State.OwnsRelic(map));
        Assert.AreEqual(2, Invoke(game.State, "GetQuestProgress", map));
        Invoke(demo, "ContinueRun");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsFalse(game.TryOpenRelicShop());
        FinishStage(GameManager.BlackjackResult.Draw, reward: 17);
        Assert.That(game.State.OwnedRelics, Is.EqualTo(new[] { heart }));
        Assert.AreEqual(81, game.State.Gold);
        Assert.AreEqual(1.02f, game.State.AllyDamageDealtMultiplier);

        OpenLobby();
        SelectContinue();
        Assert.That(game.State.OwnedRelics, Is.EqualTo(new[] { heart }));
        Assert.AreEqual(1.02f, game.State.AllyDamageDealtMultiplier);
        Invoke(demo, "ContinueRun");
        Assert.IsTrue(game.TrySpendGold(21));
        Assert.AreEqual(1.02f, game.State.AllyDamageDealtMultiplier);
        Assert.IsTrue(game.TrySpendGold(1));
        Assert.AreEqual(1.01f, game.State.AllyDamageDealtMultiplier);
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsFalse(game.TryBuyRelic(map));
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Draw, reward: 17);
        Assert.AreEqual(59 + 17 + 11, game.State.Gold);
        Assert.AreEqual(1.02f, game.State.AllyDamageDealtMultiplier);
    }

    [Test]
    public void InterruptedStageRestartsFromPreparationAndDefeatKeepsTheHighestStage()
    {
        Invoke(demo, "StartRunFromLobby");
        WinStage();
        Invoke(demo, "ContinueRun");
        int savedGold = game.State.Gold;
        Assert.IsTrue(game.TrySpendGold(10));
        Assert.IsTrue(game.TryStartBlackjack());

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        Assert.AreEqual(2, game.State.RoundNumber);
        Assert.AreEqual(1, game.State.Chips);
        Assert.AreEqual(savedGold, game.State.Gold);
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(false, 0));

        OpenLobby();
        Assert.IsNull(ReadField("savedRun"));
        Assert.AreEqual(2, HighestStage());
        Invoke(demo, "StartRunFromLobby");
        Assert.AreEqual(1, game.State.RoundNumber);
        Assert.AreEqual(2, HighestStage());
    }

    [TestCase(false, 2, 1)]
    [TestCase(true, 5, 3)]
    public void FinishedRunShowsItsSummaryUntilConfirmedAndSurvivesRestart(bool clear, int stage, int blackjackWins)
    {
        Invoke(demo, "StartRunFromLobby");
        ResolveCharlie(GameManager.BlackjackResult.Win);
        var relic = GetRelic("SteelHelmet");
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(relic));
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Win);
        Invoke(demo, "Update");
        Assert.IsNull(ReadField("activeRunResult"));

        OpenLobby();
        object previousRun = ReadPublicField(ReadField("progress"), "lastRun");
        Assert.IsTrue(previousRun == null || (int)ReadPublicField(previousRun, "stage") == 0);
        SelectContinue();
        Invoke(demo, "ContinueRun");
        ResolveCharlie(GameManager.BlackjackResult.Loss);
        FinishStage(GameManager.BlackjackResult.Loss, won: clear);
        if (clear)
        {
            Invoke(demo, "ContinueRun");
            WinStage();
            Invoke(demo, "ContinueRun");
            ResolveBlackjack(GameManager.BlackjackResult.Draw);
            FinishStage(GameManager.BlackjackResult.Draw);
            Invoke(demo, "ContinueRun");
            WinStage();
        }

        int finalGold = game.State.Gold;
        AssertSummary();
        Invoke(demo, "ContinueRun");
        Assert.AreEqual(RoundPhase.Result, game.CurrentPhase);
        Invoke(demo, "OnBattleFinished", clear ? BattleResult.Victory : BattleResult.Defeat);
        Invoke(demo, "Update");
        Assert.AreSame(ReadPublicField(ReadField("progress"), "lastRun"), ReadField("activeRunResult"));
        Invoke(demo, "Update");
        Assert.AreEqual(RoundPhase.Result, game.CurrentPhase);
        Invoke(demo, "CloseRunResult");
        Assert.IsNull(game.State);
        Assert.IsNull(ReadField("activeRunResult"));
        AssertSummary();
        OpenLobby();
        Assert.IsNull(ReadField("savedRun"));
        AssertSummary();

        void AssertSummary()
        {
            object summary = ReadPublicField(ReadField("progress"), "lastRun");
            Assert.IsNotNull(summary);
            Assert.AreEqual(stage, ReadPublicField(summary, "stage"));
            Assert.AreEqual(clear, ReadPublicField(summary, "cleared"));
            Assert.AreEqual(blackjackWins, ReadPublicField(summary, "blackjackWins"));
            Assert.AreEqual(1, ReadPublicField(summary, "charlieWins"));
            Assert.AreEqual(finalGold, ReadPublicField(summary, "finalGold"));
            Assert.AreEqual(clear ? stage : stage - 1, summary.GetType().GetProperty("ClearedStages").GetValue(summary));
            CollectionAssert.AreEqual(new[] { relic.DisplayName }, (string[])ReadPublicField(summary, "relicNames"));
        }
    }

    [Test]
    public void NewGameRequiresConfirmationBeforeReplacingAResumableRun()
    {
        Invoke(demo, "StartRunFromLobby");
        WinStage();
        Invoke(demo, "ContinueRun");
        OpenLobby();

        PressLobby(Vector2Int.zero, confirm: true);
        Assert.IsNull(game.State);
        PressLobby(Vector2Int.zero, back: true);
        Assert.IsNull(game.State);
        Assert.IsNotNull(ReadField("savedRun"));

        PressLobby(Vector2Int.zero, confirm: true);
        PressLobby(new Vector2Int(0, 1));
        PressLobby(Vector2Int.zero, confirm: true);
        Assert.AreEqual(1, game.State.RoundNumber);
        Assert.AreEqual(2, HighestStage());

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(1, game.State.RoundNumber);
        Assert.AreEqual(2, HighestStage());
    }

    [Test]
    public void SkippingTheFirstRunTutorialIsRememberedForLaterNewGames()
    {
        PressLobby(Vector2Int.zero, confirm: true);
        Assert.IsTrue(TutorialPromptOpen());
        Assert.IsNull(game.State);

        PressTutorial(Vector2Int.zero, back: true);
        Assert.IsFalse(TutorialPromptOpen());
        Assert.IsNull(game.State);

        PressLobby(Vector2Int.zero, confirm: true);
        PressTutorial(Vector2Int.right, confirm: true);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        Assert.IsFalse(TutorialFlag("TutorialActive"));

        OpenLobby();
        PressLobby(Vector2Int.zero, confirm: true);
        PressLobby(Vector2Int.up, confirm: true);
        Assert.IsFalse(TutorialPromptOpen());
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        Assert.IsFalse(TutorialFlag("TutorialActive"));
    }

    [Test]
    public void FirstRunTutorialResumesAndFinishesWhenTheShopClosesWithoutAPurchase()
    {
        PressLobby(Vector2Int.zero, confirm: true);
        PressTutorial(Vector2Int.zero, confirm: true);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        Assert.IsTrue(TutorialFlag("TutorialActive"));

        OpenLobby();
        SelectContinue();
        Assert.IsFalse(TutorialPromptOpen());
        Assert.IsTrue(TutorialFlag("TutorialActive"));

        ResolveBlackjack(GameManager.BlackjackResult.Loss);
        Assert.IsTrue(TutorialFlag("RequiresTutorialShop"));
        int gold = game.State.Gold;
        Invoke(demo, "OpenRelicShop");
        Assert.IsTrue(game.IsRelicShopOpen);
        Invoke(demo, "NavigateRelicShop", Vector2Int.zero, false, true);

        Assert.IsFalse(game.IsRelicShopOpen);
        Assert.IsFalse(TutorialFlag("RequiresTutorialShop"));
        Assert.IsFalse(TutorialFlag("TutorialActive"));
        Assert.AreEqual(gold, game.State.Gold);
        Assert.IsEmpty(game.State.OwnedRelics);
        Assert.AreEqual(RoundPhase.BlackjackResolved, game.CurrentPhase);

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        Assert.IsFalse(TutorialFlag("TutorialActive"));
    }

    [Test]
    public void WitchDessertIsAwardedOnlyOnWinAndRestoresAsAnOwnedStack()
    {
        RelicDataSO witch = GetPr36Relic("WitchGingerbreadHouse");
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Invoke(game.State, "SetRelicShopStock", 0, new[] { witch.RelicId });
        Invoke(demo, "OpenRelicShop");
        Assert.IsTrue(game.IsRelicShopOpen);
        int gold = game.State.Gold;
        Invoke(demo, "NavigateRelicShop", Vector2Int.zero, true, false);
        Invoke(demo, "NavigateRelicShop", Vector2Int.zero, true, false);
        CollectionAssert.AreEqual(new[] { witch }, game.State.OwnedRelics);
        Assert.AreEqual(gold - witch.ShopPrice, game.State.Gold);
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Draw, reward: 100);

        foreach (var outcome in new[] { GameManager.BlackjackResult.Loss, GameManager.BlackjackResult.Draw })
        {
            Invoke(demo, "ContinueRun");
            ResolveBlackjack(outcome);
            CollectionAssert.AreEqual(new[] { witch }, game.State.OwnedRelics);
            FinishStage(outcome);
        }

        Invoke(demo, "ContinueRun");
        gold = game.State.Gold;
        ResolveBlackjack(GameManager.BlackjackResult.Win);
        Assert.AreEqual(2, game.State.OwnedRelics.Count);
        RelicDataSO dessert = game.State.OwnedRelics[1];
        CollectionAssert.Contains(new[] { GetRelic("StrawberryShortcake"), GetRelic("BlueberryParfait"),
            GetRelic("PistachioMacaron"), GetRelic("LemonTart") }, dessert);
        Assert.AreEqual(gold, game.State.Gold);
        Assert.IsFalse(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win));
        Assert.AreEqual(2, game.State.OwnedRelics.Count);

        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(dessert));
        Assert.IsFalse(game.TryBuyRelic(dessert));
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Win);

        OpenLobby();
        SelectContinue();
        CollectionAssert.AreEqual(new[] { witch, dessert, dessert }, game.State.OwnedRelics);
        Assert.AreEqual(gold - dessert.ShopPrice, game.State.Gold);
    }

    [Test]
    public void CloverRestoresCharlieProgressAndTransformsTheThirdWinningSummon()
    {
        RelicDataSO clover = GetPr36Relic("TornLeafClover");
        RelicDataSO reward = GetPr36Relic("FiveLeafClover");
        Invoke(demo, "StartRunFromLobby");
        ResolveBlackjack(GameManager.BlackjackResult.Draw);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(clover));
        game.CloseRelicShop();
        FinishStage(GameManager.BlackjackResult.Draw);

        Invoke(demo, "ContinueRun");
        ResolveBlackjack(GameManager.BlackjackResult.Win);
        Assert.AreEqual(0, Invoke(game.State, "GetQuestProgress", clover));
        FinishStage(GameManager.BlackjackResult.Win);

        for (int wins = 1; wins <= 2; wins++)
        {
            Invoke(demo, "ContinueRun");
            ResolveCharlie(GameManager.BlackjackResult.Win);
            Assert.AreEqual(wins, Invoke(game.State, "GetQuestProgress", clover));
            Assert.IsTrue(game.State.OwnsRelic(clover));
            FinishStage(GameManager.BlackjackResult.Win);
        }

        OpenLobby();
        SelectContinue();
        Assert.AreEqual(2, Invoke(game.State, "GetQuestProgress", clover));
        Invoke(demo, "ContinueRun");
        ResolveCharlie(GameManager.BlackjackResult.Win);
        Assert.IsFalse(game.State.OwnsRelic(clover));
        Assert.IsTrue(game.State.OwnsRelic(reward));
        var card = new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Two);
        object[] preview = { card, null };
        Assert.IsTrue((bool)Invoke(game.State, "TryPreviewSummonPrimaryStat", preview));
        Assert.AreEqual(10, ((UnitStatBreakdown)preview[1]).Total);
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[] { card }));
        var unit = game.State.OwnedUnits.Single();
        Assert.AreEqual(10, unit.Strength);
        Assert.AreEqual(UnitSummonCard.CardRank.Ten, unit.SummonCard.Rank);
        Assert.AreEqual(UnitSummonCard.CardRank.Two, card.Rank);
    }

    [Test]
    public void MalformedSaveKeepsNewGameAvailable()
    {
        File.WriteAllText(savePath, "{ broken JSON");
        OpenLobby();
        Assert.IsNull(ReadField("savedRun"));
        Assert.IsNotNull(ReadField("saveStatus"));
        PressLobby(Vector2Int.zero, confirm: true);
        PressTutorial(Vector2Int.right, confirm: true);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        OpenLobby();
        SelectContinue();
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
    }

    private void OpenLobby()
    {
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        scene = EditorSceneManager.OpenPreviewScene("Assets/1.Scenes/core.unity");
        var root = scene.GetRootGameObjects().Single(obj => obj.GetComponent<CoreRoundFlowDemo>() != null);
        demo = root.GetComponent<CoreRoundFlowDemo>();
        game = root.GetComponent<GameManager>();
        battle = root.GetComponent<BattleManager>();
        Invoke(battle, "OnDisable");
        Invoke(battle, "OnEnable");
        Invoke(root.GetComponent<BlackjackManager>(), "Awake");
        var store = typeof(CoreRoundFlowDemo).GetField("checkpointStore", PrivateInstance);
        store.SetValue(demo, Activator.CreateInstance(store.FieldType, savePath));
        Invoke(demo, "Start");
    }

    private void SelectContinue()
    {
        PressLobby(new Vector2Int(0, 1));
        PressLobby(Vector2Int.zero, confirm: true);
    }

    private void PressLobby(Vector2Int direction, bool confirm = false, bool back = false)
    {
        object lobby = ReadField("lobby");
        object action = Invoke(lobby, "Navigate", direction, confirm, back, true, ReadField("savedRun") != null);
        Invoke(demo, "ApplyLobbyAction", action);
    }

    private void PressTutorial(Vector2Int direction, bool confirm = false, bool back = false)
    {
        object tutorial = ReadField("tutorial");
        object choice = Invoke(tutorial, "NavigatePrompt", direction, confirm, back);
        Invoke(demo, "ApplyTutorialChoice", choice);
    }

    private bool TutorialPromptOpen()
    {
        object tutorial = ReadField("tutorial");
        return (bool)tutorial.GetType().GetProperty("IsPromptOpen", PrivateInstance).GetValue(tutorial);
    }

    private bool TutorialFlag(string name) =>
        (bool)typeof(CoreRoundFlowDemo).GetProperty(name, PrivateInstance).GetValue(demo);

    private int HighestStage()
    {
        object progress = ReadField("progress");
        return (int)progress.GetType().GetField("highestStage").GetValue(progress);
    }

    private object ReadField(string name) => typeof(CoreRoundFlowDemo).GetField(name, PrivateInstance).GetValue(demo);

    private static object ReadPublicField(object owner, string name) => owner.GetType().GetField(name).GetValue(owner);

    private void WinStage()
    {
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 17));
    }

    private void ResolveBlackjack(GameManager.BlackjackResult result)
    {
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, result));
    }

    private void ResolveCharlie(GameManager.BlackjackResult outcome)
    {
        Assert.IsTrue(game.TryStartBlackjack());
        var constructor = typeof(BlackjackResolution).GetConstructors(PrivateInstance).Single();
        object resolution = constructor.Invoke(new object[] { outcome, BlackjackWinType.FiveCardCharlie, null, null });
        Assert.IsTrue((bool)Invoke(game, "TryResolveBlackjack", game.CurrentRoundId, resolution));
    }

    private void FinishStage(GameManager.BlackjackResult result, bool won = true, int reward = 0)
    {
        Assert.IsTrue(game.TryCompleteBlackjack(result));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(won, reward));
    }

    private void BuyQuestFromShop(RelicDataSO relic)
    {
        object shop = ReadField("relicShop");
        var stock = (RelicDataSO[])shop.GetType().GetField("relics", PrivateInstance).GetValue(shop);
        int index = Array.IndexOf(stock, relic);
        Assert.That(index, Is.GreaterThanOrEqualTo(0));
        Assert.AreEqual(-1, Array.IndexOf(stock, ((QuestRelicEffectSO)relic.Effect).RewardRelic));
        Assert.IsTrue(game.TryOpenRelicShop());
        for (int i = 0; i < index; i++) Invoke(shop, "Navigate", Vector2Int.up, false, false);
        Invoke(shop, "Navigate", Vector2Int.zero, true, false);
        Assert.IsTrue(game.State.OwnsRelic(relic));
    }

    private static RelicDataSO GetRelic(string name) => Resources.Load<RelicDataSO>($"Relics/{name}");

    private static RelicDataSO GetPr36Relic(string name)
    {
        RelicDataSO relic = GetRelic(name);
        if (relic == null) Assert.Ignore($"{name} is supplied by PR #36.");
        return relic;
    }

    private static object Invoke(object owner, string method, params object[] args) =>
        owner.GetType().GetMethod(method, PrivateInstance).Invoke(owner, args);
}
