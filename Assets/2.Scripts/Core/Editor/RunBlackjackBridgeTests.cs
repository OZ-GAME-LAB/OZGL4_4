using System.Linq;
using System.Reflection;
using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RunBlackjackBridgeTests
{
    private const int ShuffleSeed = 767;
    private const BindingFlags InstanceMethods = BindingFlags.Instance | BindingFlags.NonPublic;
    private Scene scene;
    private Random.State previousRandom;
    private CardDataSO[] cards;
    private GameManager game;
    private BlackjackManager manager;
    private RunBlackjackBridge bridge;

    [SetUp]
    public void SetUp()
    {
        previousRandom = Random.state;
        cards = Resources.LoadAll<CardDataSO>("SOs/Cards");
        scene = EditorSceneManager.OpenPreviewScene("Assets/1.Scenes/core.unity");
        var root = scene.GetRootGameObjects().Single(obj => obj.GetComponent<CoreRoundFlowDemo>() != null);
        game = root.GetComponent<GameManager>();
        manager = root.GetComponent<BlackjackManager>();
        Assert.That(manager, Is.Not.Null, "The core scene needs the team's BlackjackManager.");
        // EditMode does not run Awake. DealerAI accesses the manager through its singleton.
        typeof(BlackjackManager).GetMethod("Awake", InstanceMethods).Invoke(manager, null);
        bridge = new RunBlackjackBridge(game, manager);
    }

    [TearDown]
    public void TearDown()
    {
        EditorSceneManager.ClosePreviewScene(scene);
        Random.state = previousRandom;
    }

    [Test]
    public void CoreDealsRunCardsThroughBlackjackManagerAndReceivesStand()
    {
        var demo = game.GetComponent<CoreRoundFlowDemo>();
        typeof(CoreRoundFlowDemo).GetMethod("Start", InstanceMethods).Invoke(demo, null);
        Assert.IsTrue(game.TryStartRun(1, 100, Enumerable.Repeat(cards.First(c => c.CardID == "Heart_9"), 4).ToArray()));
        Assert.IsFalse(bridge.TryDeal(101));
        Assert.AreEqual(100, game.State.Gold);
        Assert.AreEqual(1, game.State.Chips);
        Assert.AreEqual(0, manager.BettingGold);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);

        int goldBeforeDealing = -1;
        int cardsBeforeDealing = -1;
        game.PhaseChanged += phase =>
        {
            if (phase == RoundPhase.Blackjack)
            {
                goldBeforeDealing = game.State.Gold;
                cardsBeforeDealing = manager.DeckManager.PlayerHand.CardCount;
            }
        };
        typeof(CoreRoundFlowDemo).GetField("selectedBetGold", InstanceMethods).SetValue(demo, 10);
        typeof(CoreRoundFlowDemo).GetMethod("StartBlackjack", InstanceMethods).Invoke(demo, null);

        Assert.AreEqual(90, goldBeforeDealing);
        Assert.AreEqual(0, cardsBeforeDealing);
        Assert.AreEqual(10, manager.BettingGold);
        Assert.AreEqual(BlackjackState.PlayerTurn, manager.CurrentState);
        Assert.AreEqual(18, manager.DeckManager.PlayerHand.CurrentSum);
        Assert.AreEqual(9, manager.DeckManager.DealerHand.CurrentSum);
        manager.PlayerStand();
        Assert.AreEqual(RoundPhase.BlackjackResolved, game.CurrentPhase);
        Assert.AreEqual(GameManager.BlackjackResult.Draw, game.LastBlackjackResult);
        Assert.AreEqual(100, game.State.Gold);
    }

    [Test]
    public void NextStageRestoresStartingSlotsAndReplacesThemAfterRedeployment()
    {
        var demo = game.GetComponent<CoreRoundFlowDemo>();
        var battle = game.GetComponent<BattleManager>();
        void CallDemo(string method) => typeof(CoreRoundFlowDemo).GetMethod(method, InstanceMethods).Invoke(demo, null);
        void Summon()
        {
            Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
            Assert.AreEqual(BlackjackState.None, manager.CurrentState);
            Assert.AreEqual(0, manager.DeckManager.PlayerHand.CardCount);
            CallDemo("StartBlackjack");
            manager.PlayerStand();
            CallDemo("SummonBlackjackHand");
            Assert.AreEqual(RoundPhase.Deployment, game.CurrentPhase);
            Assert.AreEqual(BlackjackState.None, manager.CurrentState);
        }
        void WinAndAdvance()
        {
            Assert.IsTrue(game.TryCompleteBattle(true, 0));
            CallDemo("ContinueRun");
            Summon();
        }

        // The preview scene has no Play Mode lifecycle.
        typeof(BattleManager).GetMethod("OnDisable", InstanceMethods).Invoke(battle, null);
        typeof(BattleManager).GetMethod("OnEnable", InstanceMethods).Invoke(battle, null);
        CallDemo("Start");
        CallDemo("StartRunFromLobby");
        Summon();
        var front = new GridPosition(GridLine.Front, 2);
        var back = new GridPosition(GridLine.Back, 0);
        var moved = new GridPosition(GridLine.Front, 1);
        var first = battle.Deployment.Units[0];
        var second = battle.Deployment.Units[1];
        Assert.IsTrue(battle.Deployment.Place(first, front));
        Assert.IsTrue(battle.Deployment.Place(second, back));
        CallDemo("StartBattle");
        Assert.IsTrue(battle.Deployment.Grid.Move(first, moved));
        second.TakeDamage(int.MaxValue);
        Assert.IsTrue(battle.Deployment.Grid.Remove(second));
        WinAndAdvance();

        var restored = battle.Deployment;
        Assert.AreEqual(2, restored.DeployedUnits.Count);
        Assert.AreEqual(first.Id, restored.Grid.GetUnit(front).Id);
        Assert.AreEqual(second.Id, restored.Grid.GetUnit(back).Id);
        Assert.IsFalse(restored.Grid.GetUnit(back).IsDead);
        Assert.IsTrue(restored.Remove(restored.Grid.GetUnit(front)));
        Assert.IsTrue(restored.Place(restored.Grid.GetUnit(back), moved));
        CallDemo("StartBattle");
        WinAndAdvance();
        Assert.AreEqual(1, battle.Deployment.DeployedUnits.Count);
        Assert.AreEqual(second.Id, battle.Deployment.Grid.GetUnit(moved).Id);

        CallDemo("StartBattle");
        CallDemo("ForceDefeat");
        CallDemo("StartRunFromLobby");
        Summon();
        Assert.IsEmpty(battle.Deployment.DeployedUnits);
    }

    [Test]
    public void StandingLetsDealerDrawToSeventeen()
    {
        Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        manager.PlayerStand();
        Assert.AreEqual(18, bridge.Player.CurrentSum);
        Assert.AreEqual(17, bridge.Dealer.CurrentSum);
        Assert.AreEqual(3, bridge.Dealer.CardCount);
        Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
        Assert.AreEqual(10, bridge.SummonStatModifierPercent);
        Assert.That(bridge.PlayerCards.Select(card => card.Data.CardID), Is.EqualTo(new[] { "Heart_10", "Spade_8" }));
    }

    [Test]
    public void BustEndsTheHandButKeepsEveryDrawnSummonCard()
    {
        Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        bridge.Hit();
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(-20, bridge.SummonStatModifierPercent);
        Assert.IsFalse(bridge.CanHit);
        Assert.IsFalse(bridge.Dealer.Hands[1].isOpened);
        Assert.IsTrue(bridge.TrySummon());
        Assert.IsFalse(bridge.TrySummon());
        CollectionAssert.AreEqual(new[] { "warrior", "archer", "rogue" },
            game.State.OwnedUnits.Select(unit => unit.UnitTypeId));
    }

    [Test]
    public void PublishedResultIsAuthoritativeAndWonOrLostHandRemainsAvailable()
    {
        Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        Assert.AreEqual(18, bridge.Player.CurrentSum);
        typeof(BlackjackManager).GetMethod("FinishGame", InstanceMethods)
            .Invoke(manager, new object[] { BlackjackResult.DealerWin });

        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(-10, bridge.SummonStatModifierPercent);
        manager.ConfirmResult();
        Assert.AreEqual(0, bridge.Player.CardCount);
        Assert.AreEqual(18, bridge.PlayerTotal);
        Assert.That(bridge.PlayerCards.Select(card => card.Data.CardID), Is.EqualTo(new[] { "Heart_10", "Spade_8" }));
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(2, game.State.OwnedUnits.Count);
    }

    [Test]
    public void ThreeCardTwentyOneWinGetsTheBonusWithoutBeingANatural()
    {
        Deal("Heart_10", "Club_9", "Spade_8", "Diamond_8", "Club_3");
        bridge.Hit();

        Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
        Assert.AreEqual(21, bridge.PlayerTotal);
        Assert.AreEqual(3, bridge.PlayerCards.Count);
        Assert.IsFalse(bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(20, bridge.SummonStatModifierPercent);
    }

    [TestCase(10, 2, 15)]
    [TestCase(-20, -3, 10)]
    public void SummonPreviewAndUnitApplyTheOutcomeAfterRelics(int percent, int adjustment, int expectedStrength)
    {
        var deploymentManager = game.GetComponent<BattleManager>();
        var demo = game.GetComponent<CoreRoundFlowDemo>();
        void CallDemo(string method) => typeof(CoreRoundFlowDemo).GetMethod(method, InstanceMethods).Invoke(demo, null);
        typeof(BattleManager).GetMethod("OnDisable", InstanceMethods).Invoke(deploymentManager, null);
        typeof(BattleManager).GetMethod("OnEnable", InstanceMethods).Invoke(deploymentManager, null);
        CallDemo("Start");
        bridge = (RunBlackjackBridge)typeof(CoreRoundFlowDemo).GetField("blackjack", InstanceMethods).GetValue(demo);
        Deal("Heart_10", "Club_9", "Diamond_8", "Spade_3", "Club_5");
        if (percent < 0) bridge.Hit();
        else manager.PlayerStand();
        Assert.AreEqual(percent, bridge.SummonStatModifierPercent);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(Resources.Load<RelicDataSO>("Relics/SteelHelmet")));
        game.CloseRelicShop();
        var summonCards = (System.Collections.Generic.IReadOnlyList<UnitSummonCard>)typeof(RunBlackjackBridge)
            .GetProperty("SummonCards", InstanceMethods).GetValue(bridge);
        var previewArgs = new object[] { summonCards[0], default(UnitStatBreakdown) };
        Assert.IsTrue((bool)typeof(RunState).GetMethod("TryPreviewSummonPrimaryStat", InstanceMethods)
            .Invoke(game.State, previewArgs));
        var preview = (UnitStatBreakdown)previewArgs[1];
        Assert.AreEqual(3, preview.RelicBonus);
        Assert.AreEqual(adjustment, preview.BlackjackAdjustment);
        Assert.AreEqual(expectedStrength, preview.Total);

        CallDemo("SummonBlackjackHand");
        var summonedWarrior = game.State.OwnedUnits.Single(unit => unit.UnitTypeId == "warrior");
        Assert.AreEqual(preview.Total, summonedWarrior.Strength);
        Assert.AreEqual(preview.BlackjackAdjustment, summonedWarrior.StrengthBreakdown.BlackjackAdjustment);
        Assert.AreEqual(0, summonedWarrior.AgilityBreakdown.BlackjackAdjustment);
        var statLabel = (string)typeof(PreparationUnitView)
            .GetMethod("FormatStat", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { "STR", summonedWarrior.StrengthBreakdown });
        StringAssert.Contains($"STR {expectedStrength}", statLabel);
        StringAssert.Contains(adjustment < 0 ? "-3 Debuff" : "+2 Buff", statLabel);

        var warrior = deploymentManager.Deployment.Units.Single(unit => unit.Data.UnitTypeId == "warrior");
        var front = new GridPosition(GridLine.Front, 1);
        Assert.IsTrue(deploymentManager.Deployment.Place(warrior, front));
        CallDemo("StartBattle");
        Assert.AreEqual(RoundPhase.Battle, game.CurrentPhase);
        Assert.AreSame(warrior, deploymentManager.Deployment.Grid.GetUnit(front));
        Assert.AreSame(warrior, deploymentManager.Flow.Order.Single(unit => unit.Team == BattleTeam.Ally));
    }

    [Test]
    public void DebuffAlsoAppliesToALowAce()
    {
        Deal("Heart_A", "Club_8", "Spade_6", "Diamond_9", "Club_8", "Diamond_8");
        bridge.Hit();
        manager.PlayerStand();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(15, bridge.PlayerTotal);
        Assert.AreEqual(-10, bridge.SummonStatModifierPercent);
        Assert.AreEqual(0, game.State.OwnedUnits[0].Strength);
        Assert.AreEqual(-1, game.State.OwnedUnits[0].StrengthBreakdown.BlackjackAdjustment);
        Assert.AreEqual(5, game.State.OwnedUnits[1].Agility);
        Assert.AreEqual(7, game.State.OwnedUnits[2].Luck);
    }

    [TestCase("Club_5", "Diamond_7", GameManager.BlackjackResult.Win, false)]
    [TestCase("Club_A", "Diamond_10", GameManager.BlackjackResult.Draw, true)]
    public void NaturalResolvesDuringDealAndAllowsPurchasesBeforeSummoning(
        string upCard, string holeCard, GameManager.BlackjackResult expected, bool revealed)
    {
        Deal(10, "Heart_A", upCard, "Spade_10", holeCard);
        Assert.AreEqual(RoundPhase.BlackjackResolved, game.CurrentPhase);
        Assert.AreEqual(expected, game.LastBlackjackResult);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 90 : 80, game.State.Gold);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win, bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 20 : 0, bridge.SummonStatModifierPercent);
        Assert.AreEqual(revealed, bridge.Dealer.Hands[1].isOpened);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(Resources.Load<RelicDataSO>("Relics/StrawberryShortcake")));
        Assert.IsFalse(bridge.TrySummon());
        game.CloseRelicShop();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 15 : 12, game.State.OwnedUnits[0].Strength);
    }

    [Test]
    public void ThreeCardTwentyOneLosesToDealerNatural()
    {
        Deal(10, "Heart_10", "Club_A", "Spade_6", "Diamond_10", "Club_5");
        bridge.Hit();
        Assert.AreEqual(21, bridge.Player.CurrentSum);
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(70, game.State.Gold);
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(3, game.State.OwnedUnits.Count);
        Assert.AreEqual(BlackjackState.None, manager.CurrentState);
    }

    [Test]
    public void FifthCardStopsHitsButAllowsStandAndPreservesTheRunDeck()
    {
        Deal(Enumerable.Repeat("Heart_2", 12).ToArray());
        for (int i = 0; i < 4; i++) bridge.Hit();
        Assert.AreEqual(5, bridge.Player.CardCount);
        Assert.IsFalse(bridge.CanHit);
        Assert.AreEqual(12, game.State.PlayerDeck.Count);
        manager.PlayerStand();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(5, game.State.OwnedUnits.Count);
    }

    [Test]
    public void TooFewCardsDoesNotSpendGoldOrAChip()
    {
        Assert.IsTrue(game.TryStartRun(1, 20, cards.Take(3).ToArray()));
        Assert.IsFalse(bridge.TryDeal(10));
        Assert.AreEqual(20, game.State.Gold);
        Assert.AreEqual(0, manager.BettingGold);
        Assert.AreEqual(1, game.State.Chips);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
    }

    [TestCase("SuitSealHeart", Suit.Heart, UnitSummonCard.CardSuit.Hearts)]
    [TestCase("SuitSealSpade", Suit.Spade, UnitSummonCard.CardSuit.Spades)]
    [TestCase("SuitSealDiamond", Suit.Diamond, UnitSummonCard.CardSuit.Diamonds)]
    [TestCase("SuitSealClub", Suit.Club, UnitSummonCard.CardSuit.Clubs)]
    public void SealPurchaseChangesExactlyThreeDeckCardsForTheNextDeal(
        string relicName, Suit suit, UnitSummonCard.CardSuit expectedSummonSuit)
    {
        string id = suit == Suit.Heart ? "Spade_9" : "Heart_9";
        Deal(id, id, id, id);
        manager.PlayerStand();
        var seal = Resources.Load<RelicDataSO>($"Relics/{relicName}");
        var selected = new[] { bridge.Player.Hands[0], bridge.Dealer.Hands[0], bridge.Dealer.Hands[1] };
        var unselected = bridge.Player.Hands[1];
        var originalSuit = selected[0].Data.Suit;
        Assert.That(game.TryOpenRelicShop(), Is.True);

        var foreignCard = new CardInstance(selected[2].Data);
        Assert.That(game.TryBuyRelic(seal, selected.Take(2).ToArray()), Is.False);
        Assert.That(game.TryBuyRelic(seal, new[] { selected[0], selected[0], selected[2] }), Is.False);
        Assert.That(game.TryBuyRelic(seal, new[] { selected[0], selected[1], foreignCard }), Is.False);
        Assert.That(game.State.Gold, Is.EqualTo(80));
        Assert.That(game.State.OwnedRelics, Is.Empty);
        Assert.That(selected.Select(game.State.GetEffectiveSuit), Is.EqualTo(selected.Select(card => card.Data.Suit)));

        Assert.That(game.TryBuyRelic(seal, selected), Is.True);
        Assert.That(game.State.Gold, Is.EqualTo(30));
        Assert.That(selected.Select(game.State.GetEffectiveSuit), Is.All.EqualTo(suit));
        Assert.That(game.State.GetEffectiveSuit(unselected), Is.EqualTo(unselected.Data.Suit));
        Assert.That(selected[0].Data.Suit, Is.EqualTo(originalSuit));
        Assert.AreEqual(originalSuit, bridge.GetDealtSuit(selected[0]));
        game.CloseRelicShop();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreNotEqual(expectedSummonSuit, game.State.OwnedUnits[0].SummonCard.Suit);
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 0));
        Assert.IsTrue(game.TryStartNextRound(1));

        Random.InitState(ShuffleSeed);
        Assert.IsTrue(bridge.TryDeal());
        Assert.AreSame(selected[0], bridge.Player.Hands[0]);
        Assert.AreEqual(suit, bridge.GetDealtSuit(selected[0]));
        Assert.AreEqual(18, bridge.Player.CurrentSum);
        manager.PlayerStand();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(expectedSummonSuit, game.State.OwnedUnits[2].SummonCard.Suit);
        Assert.AreEqual(game.State.OwnedUnits[1].SummonCard.Suit, game.State.OwnedUnits[3].SummonCard.Suit);
    }

    [TestCase("RaisinCake", Rank.Ten, 21)]
    [TestCase("StrangePotion", Rank.Six, 17)]
    public void ShopRankRelicsChangeTheNextDealAndSummon(string relicName, Rank changedRank, int changedTotal)
    {
        var demo = game.GetComponent<CoreRoundFlowDemo>();
        typeof(CoreRoundFlowDemo).GetMethod("Start", InstanceMethods).Invoke(demo, null);
        var shop = typeof(CoreRoundFlowDemo).GetField("relicShop", InstanceMethods).GetValue(demo);
        var shopType = shop.GetType();
        Deal("Heart_8", "Spade_8", "Diamond_A", "Club_7");
        manager.PlayerStand();
        var relic = Resources.Load<RelicDataSO>($"Relics/{relicName}");
        var selected = new[] { bridge.PlayerCards[0], bridge.Dealer.Hands[0], bridge.Dealer.Hands[1] };
        var ace = bridge.PlayerCards[1];
        Assert.IsTrue(game.TryOpenRelicShop());

        Assert.IsFalse(game.TryBuyRelic(relic, selected.Take(2).ToArray()));
        Assert.IsFalse(game.TryBuyRelic(relic, new[] { selected[0], selected[0], selected[2] }));
        Assert.IsFalse(game.TryBuyRelic(relic, new[] { selected[0], selected[1], new CardInstance(selected[2].Data) }));
        Assert.IsFalse(game.TryBuyRelic(relic, new[] { selected[0], selected[1], ace }));
        Assert.AreEqual(80, game.State.Gold);
        Assert.IsEmpty(game.State.OwnedRelics);
        Assert.That(selected.Select(game.State.GetEffectiveRank), Is.EqualTo(new[] { Rank.Eight, Rank.Eight, Rank.Seven }));

        var relics = (RelicDataSO[])shopType.GetField("relics", InstanceMethods).GetValue(shop);
        int relicIndex = System.Array.IndexOf(relics, relic);
        Assert.That(relicIndex, Is.GreaterThanOrEqualTo(0));
        var navigate = shopType.GetMethod("Navigate", InstanceMethods);
        void Press(Vector2Int direction, bool confirm = false) => navigate.Invoke(shop, new object[] { direction, confirm, false });
        var down = new Vector2Int(0, 1);
        for (int i = 0; i < relicIndex; i++) Press(down);
        Press(Vector2Int.zero, true);
        var eligible = (CardInstance[])shopType.GetField("eligibleCards", InstanceMethods).GetValue(shop);
        CollectionAssert.AreEquivalent(selected, eligible);
        Press(Vector2Int.zero, true);
        Press(Vector2Int.right, true);
        Press(Vector2Int.right, true);
        Press(down, true);

        Assert.AreEqual(30, game.State.Gold);
        CollectionAssert.AreEqual(new[] { relic }, game.State.OwnedRelics);
        Assert.IsFalse(game.TryBuyRelic(relic, selected));
        Assert.AreEqual(changedRank, game.State.GetEffectiveRank(selected[0]));
        Assert.AreEqual(changedRank, game.State.GetEffectiveRank(selected[1]));
        Assert.AreEqual((Rank)((int)changedRank - 1), game.State.GetEffectiveRank(selected[2]));
        Assert.AreEqual(Rank.Eight, selected[0].Data.Rank);
        Assert.AreEqual(Rank.Ace, game.State.GetEffectiveRank(ace));
        Assert.AreEqual(19, bridge.PlayerTotal);

        navigate.Invoke(shop, new object[] { Vector2Int.zero, false, true });
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(UnitSummonCard.CardRank.Eight, game.State.OwnedUnits[0].SummonCard.Rank);
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 0));
        Assert.IsTrue(game.TryStartNextRound(1));

        Random.InitState(ShuffleSeed);
        Assert.IsTrue(bridge.TryDeal());
        Assert.AreEqual(changedTotal, bridge.PlayerTotal);
        Assert.AreEqual(changedTotal == 21, bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(changedRank, bridge.PlayerCards[0].Data.Rank);
        Assert.AreEqual(Suit.Heart, bridge.GetDealtSuit(bridge.PlayerCards[0]));
        Assert.AreSame(ace, bridge.PlayerCards[1]);
        Assert.AreEqual(changedRank, bridge.Dealer.Hands[0].Data.Rank);
        if (game.CurrentPhase == RoundPhase.Blackjack) manager.PlayerStand();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual((UnitSummonCard.CardRank)changedRank, game.State.OwnedUnits[2].SummonCard.Rank);
    }

    private void Deal(params string[] ids) => Deal(0, ids);

    private void Deal(int betGold, params string[] ids)
    {
        // Invert the team's shuffle for a known deal without bypassing StartBlackjack.
        var deck = new DeckBase();
        var source = ids.Select(id => new CardInstance(cards.Single(c => c.CardID == id))).ToArray();
        foreach (var card in source) deck.AddCard(card);
        Random.InitState(ShuffleSeed);
        deck.ShuffleDeck();
        var ordered = new CardDataSO[ids.Length];
        foreach (var card in source)
        {
            ordered[System.Array.IndexOf(source, deck.DrawCard())] = card.Data;
        }
        Assert.IsTrue(game.TryStartRun(1, 80, ordered));
        Random.InitState(ShuffleSeed);
        Assert.IsTrue(bridge.TryDeal(betGold));
    }
}
