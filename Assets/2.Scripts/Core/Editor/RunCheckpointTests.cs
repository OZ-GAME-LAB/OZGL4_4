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
        Assert.AreEqual(3, game.State.OwnedRelics.Count);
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

    [TestCase(0, 2)]
    [TestCase(3, 4)]
    public void ScarabRewardConvertsTheCurrentHandAndKeepsAcesWhenContinuing(int hits, int expectedConversions)
    {
        var scarab = GetRelic("CursedScarab");
        var reward = GetRelic("RadiantScarabOfTheSunGod");
        string[] order = hits == 0
            ? new[] { "Heart_8", "Spade_10", "Diamond_10", "Club_7", "Heart_2", "Spade_3" }
            : new[] { "Heart_3", "Spade_10", "Diamond_3", "Club_7", "Heart_4", "Spade_4", "Club_4" };
        UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
        try
        {
            const int seed = 767;
            Assert.IsTrue(game.TryStartRun(1, 400, DeckInDealOrder(order, seed)));
            var bridge = (RunBlackjackBridge)ReadField("blackjack");
            for (int stage = 1; stage <= 4; stage++)
            {
                UnityEngine.Random.InitState(seed);
                Assert.IsTrue(bridge.TryDeal());
                for (int i = 0; i < hits; i++) bridge.Hit();
                demo.GetComponent<BlackjackManager>().PlayerStand();
                Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);

                if (stage == 1)
                {
                    Assert.IsTrue(game.TryOpenRelicShop());
                    Assert.IsTrue(game.TryBuyRelic(scarab));
                    var deck = game.State.PlayerDeck;
                    Assert.IsTrue(game.TryBuyRelic(GetRelic("SuitSealClub"),
                        new[] { order[0], order[1], order[2] }.Select(id => deck.Single(card => card.Data.CardID == id)).ToArray()));
                    if (hits == 0)
                    {
                        Assert.IsTrue(game.TryBuyRelic(GetRelic("RaisinCake"), new[] { "Heart_8", "Heart_2", "Spade_3" }
                            .Select(id => deck.Single(card => card.Data.CardID == id)).ToArray()));
                    }
                    game.CloseRelicShop();
                    Assert.AreEqual(0, Invoke(game.State, "GetQuestProgress", scarab));
                }
                if (stage < 4)
                {
                    Assert.IsTrue(bridge.TrySummon());
                    Assert.IsTrue(game.TryStartBattle());
                    Assert.IsTrue(game.TryCompleteBattle(true, 0));
                    Invoke(demo, "ContinueRun");
                }
            }

            Assert.IsFalse(game.State.OwnsRelic(scarab));
            Assert.IsTrue(game.State.OwnsRelic(reward));
            Assert.IsFalse(game.TryOpenRelicShop());
            Assert.IsFalse(bridge.TrySummon());
            var hand = bridge.PlayerCards.ToArray();
            int settledTotal = bridge.PlayerTotal;
            Assert.IsFalse((bool)Invoke(bridge, "TryConvertAces", (object)new[] { hand[0], hand[0] }));

            for (int i = 0; i < expectedConversions; i++)
                Invoke(demo, "NavigateAceSelection", i == 0 ? 0 : 1, true);
            Invoke(demo, "NavigateAceSelection", 0, true);

            Assert.AreEqual(settledTotal, bridge.PlayerTotal);
            Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
            Assert.IsTrue(bridge.TrySummon());
            var summoned = game.State.OwnedUnits.Skip(game.State.OwnedUnits.Count - hand.Length).ToArray();
            Assert.That(summoned.Take(expectedConversions).Select(unit => unit.SummonCard.Rank),
                Is.All.EqualTo(UnitSummonCard.CardRank.Ace));
            Assert.AreEqual(UnitSummonCard.CardSuit.Clubs, summoned[0].SummonCard.Suit);
            Assert.AreEqual(1, summoned[0].LuckBreakdown.RelicBonus);
            int highAceBonus = hits == 0 ? summoned[1].LuckBreakdown.RelicBonus : summoned[3].AgilityBreakdown.RelicBonus;
            Assert.AreEqual(6, highAceBonus);
            Assert.IsTrue(game.TryStartBattle());
            Assert.IsTrue(game.TryCompleteBattle(true, 0));

            OpenLobby();
            SelectContinue();
            Assert.IsTrue(game.State.OwnsRelic(reward));
            Assert.IsFalse(game.State.OwnsRelic(scarab));
            var deckById = game.State.PlayerDeck.ToDictionary(card => card.Data.CardID);
            string[] converted = new[] { order[0], order[2] }.Concat(order.Skip(4).Take(expectedConversions - 2)).ToArray();
            Assert.That(converted.Select(id => game.State.GetEffectiveRank(deckById[id])), Is.All.EqualTo(Rank.Ace));
            Assert.AreEqual(Suit.Club, game.State.GetEffectiveSuit(deckById[order[0]]));
            Assert.AreNotEqual(Rank.Ace, deckById[order[0]].Data.Rank);
            Assert.AreNotEqual(Rank.Ace, game.State.GetEffectiveRank(deckById[order[^1]]));
            Invoke(demo, "ContinueRun");
            UnityEngine.Random.InitState(seed);
            bridge = (RunBlackjackBridge)ReadField("blackjack");
            Assert.IsTrue(bridge.TryDeal());
            Assert.That(bridge.PlayerCards.Select(card => card.Data.Rank), Is.All.EqualTo(Rank.Ace));
        }
        finally
        {
            UnityEngine.Random.state = previousRandom;
        }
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
    public void MalformedSaveKeepsNewGameAvailable()
    {
        File.WriteAllText(savePath, "{ broken JSON");
        OpenLobby();
        Assert.IsNull(ReadField("savedRun"));
        Assert.IsNotNull(ReadField("saveStatus"));
        PressLobby(Vector2Int.zero, confirm: true);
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

    private int HighestStage()
    {
        object progress = ReadField("progress");
        return (int)progress.GetType().GetField("highestStage").GetValue(progress);
    }

    private object ReadField(string name) => typeof(CoreRoundFlowDemo).GetField(name, PrivateInstance).GetValue(demo);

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

    private CardDataSO[] DeckInDealOrder(string[] order, int seed)
    {
        var catalog = (CardDataSO[])ReadField("deckCards");
        var original = order.Select(id => new CardInstance(catalog.Single(card => card.CardID == id))).ToArray();
        var deck = new DeckBase();
        foreach (var card in original) deck.AddCard(card);
        UnityEngine.Random.InitState(seed);
        deck.ShuffleDeck();
        var shuffled = new CardDataSO[original.Length];
        foreach (var card in original) shuffled[Array.IndexOf(original, deck.DrawCard())] = card.Data;
        return shuffled;
    }

    private static RelicDataSO GetRelic(string name) => Resources.Load<RelicDataSO>($"Relics/{name}");

    private static object Invoke(object owner, string method, params object[] args) =>
        owner.GetType().GetMethod(method, PrivateInstance).Invoke(owner, args);
}
