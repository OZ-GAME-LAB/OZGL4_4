using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RunBlackjackBridgeTests
{
    private const int ShuffleSeed = 767;
    private const BindingFlags InstanceMethods = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo hitInProgress = typeof(BlackjackManager).GetField("isHit", InstanceMethods);
    private static readonly (int Percent, int Adjustment, int Strength)[] summonCases = { (10, 2, 15), (-20, -3, 10) };
    private static readonly (string Up, string Hole, GameManager.BlackjackResult Result, bool Revealed)[] naturalCases =
    {
        ("Club_5", "Diamond_7", GameManager.BlackjackResult.Win, false),
        ("Club_A", "Diamond_10", GameManager.BlackjackResult.Draw, true)
    };
    private static readonly (string Relic, Suit Suit, UnitSummonCard.CardSuit SummonSuit)[] sealCases =
    {
        ("SuitSealHeart", Suit.Heart, UnitSummonCard.CardSuit.Hearts),
        ("SuitSealSpade", Suit.Spade, UnitSummonCard.CardSuit.Spades),
        ("SuitSealDiamond", Suit.Diamond, UnitSummonCard.CardSuit.Diamonds),
        ("SuitSealClub", Suit.Club, UnitSummonCard.CardSuit.Clubs)
    };
    private static readonly (string Relic, Rank Rank, int Total)[] rankCases =
    {
        ("RaisinCake", Rank.Ten, 21),
        ("StrangePotion", Rank.Six, 17)
    };
    private static readonly (int Hits, int Conversions)[] scarabCases = { (0, 2), (3, 4) };

    private Random.State previousRandom;
    private float previousTimeScale;
    private string savePath;
    private CardDataSO[] cards;
    private CoreRoundFlowDemo demo;
    private GameManager game;
    private BlackjackManager manager;
    private RunBlackjackBridge bridge;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        previousRandom = Random.state;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 12f;
        cards = Resources.LoadAll<CardDataSO>("SOs/Cards");
        savePath = Path.Combine(Path.GetTempPath(), $"core-blackjack-{System.Guid.NewGuid():N}.json");
        SceneManager.sceneLoaded += SetUpCoreScene;
        try
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/1.Scenes/core.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => demo != null, "core scene load");
        }
        finally
        {
            SceneManager.sceneLoaded -= SetUpCoreScene;
        }

        CallDemo("Start");
        typeof(CoreRoundFlowDemo).GetField("tableCamera", InstanceMethods).SetValue(demo, null);
        bridge = (RunBlackjackBridge)typeof(CoreRoundFlowDemo).GetField("blackjack", InstanceMethods).GetValue(demo);
    }

    private void SetUpCoreScene(Scene scene, LoadSceneMode mode)
    {
        var root = scene.GetRootGameObjects().Single(obj => obj.GetComponent<CoreRoundFlowDemo>() != null);
        demo = root.GetComponent<CoreRoundFlowDemo>();
        demo.enabled = false;
        game = root.GetComponent<GameManager>();
        manager = root.GetComponent<BlackjackManager>();
        Assert.That(manager, Is.Not.Null, "The core scene needs the team's BlackjackManager.");

        var store = typeof(CoreRoundFlowDemo).GetField("checkpointStore", InstanceMethods);
        store.SetValue(demo, System.Activator.CreateInstance(store.FieldType, savePath));
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (savePath != null)
        {
            File.Delete(savePath);
            File.Delete(savePath + ".tmp");
        }
        if (Application.isPlaying)
        {
            Time.timeScale = previousTimeScale;
            Random.state = previousRandom;
            yield return new ExitPlayMode();
        }
    }

    [UnityTest]
    public IEnumerator CoreDealsRunCardsThroughBlackjackManagerAndReceivesStand()
    {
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
        CallDemo("StartBlackjack");

        Assert.AreEqual(90, goldBeforeDealing);
        Assert.AreEqual(0, cardsBeforeDealing);
        Assert.AreEqual(10, manager.BettingGold);
        yield return WaitForOpeningDeal();
        Assert.AreEqual(BlackjackState.PlayerTurn, manager.CurrentState);
        Assert.AreEqual(18, manager.DeckManager.PlayerHand.CurrentSum);
        Assert.AreEqual(9, manager.DeckManager.DealerHand.CurrentSum);
        manager.PlayerStand();
        yield return WaitForResult();
        Assert.AreEqual(RoundPhase.BlackjackResolved, game.CurrentPhase);
        Assert.AreEqual(GameManager.BlackjackResult.Draw, game.LastBlackjackResult);
        Assert.AreEqual(100, game.State.Gold);
    }

    [UnityTest]
    public IEnumerator CoreUsesTheDeploymentAndBattleHudPrefabs()
    {
        var demoFields = new SerializedObject(demo);
        var battle = game.GetComponent<BattleManager>();
        var field = (BattleFieldView)demoFields.FindProperty("battleFieldView").objectReferenceValue;
        var deploymentView = (DeploymentFieldView)demoFields.FindProperty("deploymentFieldView").objectReferenceValue;
        var statHud = (UnitStatHud)demoFields.FindProperty("battleUnitStatHud").objectReferenceValue;
        var hud = (BattleHud)demoFields.FindProperty("battleControlsHud").objectReferenceValue;
        var deploymentController = field.GetComponent<DeploymentController>();
        var deploymentHud = hud.GetComponent<DeploymentHud>();

        Assert.AreSame(battle, SceneReference(deploymentView, "battle"));
        Assert.AreSame(battle, SceneReference(deploymentController, "battle"));
        Assert.AreSame(deploymentView, SceneReference(deploymentController, "fieldView"));
        Assert.AreSame(Camera.main, SceneReference(deploymentController, "worldCamera"));
        Assert.AreSame(battle, SceneReference(deploymentHud, "battle"));
        Assert.AreSame(deploymentController, SceneReference(deploymentHud, "controller"));
        Assert.AreSame(battle, SceneReference(statHud, "battle"));
        Assert.AreSame(field, SceneReference(statHud, "fieldView"));
        Assert.AreSame(Camera.main, SceneReference(statHud, "worldCamera"));
        Assert.IsNotNull(demoFields.FindProperty("battleStageBanner").objectReferenceValue);
        Assert.IsNotNull(demoFields.FindProperty("battleTurnOrder").objectReferenceValue);
        Assert.IsNotNull(demoFields.FindProperty("battleTurnSlots").objectReferenceValue);

        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;

        typeof(CoreRoundFlowDemo).GetField("tableCamera", InstanceMethods).SetValue(demo, Camera.main);
        yield return Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        manager.PlayerStand();
        yield return WaitForResult();
        CallDemo("SummonBlackjackHand");
        CallDemo("LateUpdate");
        var ally = battle.Deployment.Units[0];
        Assert.IsTrue(deploymentView.isActiveAndEnabled);
        Assert.IsTrue(deploymentController.isActiveAndEnabled);
        Assert.IsTrue(deploymentHud.isActiveAndEnabled);
        Assert.IsTrue(deploymentView.TryGetAllyView(ally.Id, out _));
        var slot = new GridPosition(GridLine.Front, 0);
        Assert.IsTrue(battle.Deployment.Place(ally, slot));
        var material = battle.Deployment.Units[1];
        Assert.IsTrue(battle.TryAbsorb(ally, material));
        Assert.IsFalse(deploymentView.TryGetAllyView(material.Id, out _));
        var upgraded = battle.Deployment.Grid.GetUnit(slot);
        Assert.IsTrue(deploymentView.TryGetAllyView(upgraded.Id, out BattleUnitView upgradedView));
        Assert.AreSame(upgraded, upgradedView.Unit);

        var startButton = (BattleHudButton)SceneReference(deploymentHud, "startButton");
        var button = (UnityEngine.UI.Button)SceneReference(startButton, "button");
        Assert.IsTrue(button.IsInteractable());
        bool introStarted = false;
        field.RoundIntroStarted += () => introStarted = true;
        button.onClick.Invoke();
        Assert.AreEqual(RoundPhase.Battle, game.CurrentPhase);
        Assert.IsNotNull(battle.Flow);
        Assert.IsTrue(field.TryGetView(upgraded, out _));
        Assert.IsFalse(deploymentView.TryGetAllyView(upgraded.Id, out _));
        Assert.IsTrue(statHud.isActiveAndEnabled);
        yield return WaitFor(() => introStarted, "native battle round intro");
    }

    [UnityTest]
    public IEnumerator OpeningDealIgnoresBlackjackInputAndDefaultsToHit()
    {
        var two = cards.Single(card => card.CardID == "Heart_2");
        Assert.IsTrue(game.TryStartRun(1, 80, Enumerable.Repeat(two, 8).ToArray()));
        CallDemo("StartBlackjack");
        Assert.AreEqual(BlackjackState.Preparation, manager.CurrentState);

        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            void Press(Key key, int horizontal = 0)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                CallDemo("ReadBlackjackInput", keyboard, horizontal, key == Key.Enter);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
            }

            Press(Key.H);
            Press(Key.S);
            Press(Key.RightArrow, 1);
            Press(Key.Enter);
            Assert.AreEqual(BlackjackState.Preparation, manager.CurrentState);
            Assert.AreEqual(0, bridge.Player.CardCount);

            yield return WaitForOpeningDeal();
            Assert.AreEqual(BlackjackState.PlayerTurn, manager.CurrentState);
            Assert.AreEqual(2, bridge.Player.CardCount);
            Press(Key.Enter);
            Assert.AreEqual(BlackjackState.PlayerTurn, manager.CurrentState);
            yield return WaitFor(() => bridge.Player.CardCount == 3, "Hit after opening deal");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    [UnityTest]
    public IEnumerator NextStageRestoresStartingSlotsAndReplacesThemAfterRedeployment()
    {
        var battle = game.GetComponent<BattleManager>();
        IEnumerator Summon()
        {
            Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
            Assert.AreEqual(BlackjackState.None, manager.CurrentState);
            Assert.AreEqual(0, manager.DeckManager.PlayerHand.CardCount);
            CallDemo("StartBlackjack");
            yield return WaitForOpeningDeal();
            if (manager.CurrentState == BlackjackState.PlayerTurn) manager.PlayerStand();
            yield return WaitForResult();
            CallDemo("SummonBlackjackHand");
            Assert.AreEqual(RoundPhase.Deployment, game.CurrentPhase);
            Assert.AreEqual(BlackjackState.None, manager.CurrentState);
        }
        IEnumerator WinAndAdvance()
        {
            Assert.IsTrue(game.TryCompleteBattle(true, 0));
            CallDemo("ContinueRun");
            yield return Summon();
        }

        CallDemo("StartRunFromLobby");
        yield return Summon();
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
        yield return WinAndAdvance();

        var restored = battle.Deployment;
        Assert.AreEqual(2, restored.DeployedUnits.Count);
        Assert.AreEqual(first.Id, restored.Grid.GetUnit(front).Id);
        Assert.AreEqual(second.Id, restored.Grid.GetUnit(back).Id);
        Assert.IsFalse(restored.Grid.GetUnit(back).IsDead);
        Assert.IsTrue(restored.Remove(restored.Grid.GetUnit(front)));
        Assert.IsTrue(restored.Place(restored.Grid.GetUnit(back), moved));
        CallDemo("StartBattle");
        yield return WinAndAdvance();
        Assert.AreEqual(1, battle.Deployment.DeployedUnits.Count);
        Assert.AreEqual(second.Id, battle.Deployment.Grid.GetUnit(moved).Id);

        CallDemo("StartBattle");
        CallDemo("ForceDefeat");
        Assert.AreEqual(RoundPhase.Result, game.CurrentPhase);
        var activeResult = typeof(CoreRoundFlowDemo).GetField("activeRunResult", InstanceMethods);
        yield return WaitFor(() =>
        {
            CallDemo("Update");
            return activeResult.GetValue(demo) != null;
        }, "defeat summary");
        CallDemo("CloseRunResult");
        CallDemo("StartRunFromLobby");
        yield return Summon();
        Assert.IsEmpty(battle.Deployment.DeployedUnits);
    }

    [UnityTest]
    public IEnumerator DealerKeepsDrawingAtSeventeenUntilPassingThePlayer()
    {
        yield return Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5", "Heart_2", "Spade_2");
        manager.PlayerStand();
        yield return WaitForResult();
        Assert.AreEqual(18, bridge.Player.CurrentSum);
        Assert.AreEqual(19, bridge.Dealer.CurrentSum);
        Assert.AreEqual(4, bridge.Dealer.CardCount);
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(-10, bridge.SummonStatModifierPercent);
        Assert.That(bridge.PlayerCards.Select(card => card.Data.CardID), Is.EqualTo(new[] { "Heart_10", "Spade_8" }));
    }

    [UnityTest]
    public IEnumerator BustEndsTheHandButKeepsEveryDrawnSummonCard()
    {
        yield return Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
        bridge.Hit();
        yield return WaitForResult();
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(-20, bridge.SummonStatModifierPercent);
        Assert.IsFalse(bridge.CanHit);
        Assert.IsFalse(bridge.Dealer.Hands[1].isOpened);
        Assert.IsTrue(bridge.TrySummon());
        Assert.IsFalse(bridge.TrySummon());
        CollectionAssert.AreEqual(new[] { "warrior", "archer", "rogue" },
            game.State.OwnedUnits.Select(unit => unit.UnitTypeId));
    }

    [UnityTest]
    public IEnumerator PublishedResultIsAuthoritativeAndWonOrLostHandRemainsAvailable()
    {
        yield return Deal("Heart_10", "Club_9", "Spade_8", "Diamond_3", "Club_5");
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

    [UnityTest]
    public IEnumerator ThreeCardTwentyOneWinGetsTheBonusWithoutBeingANatural()
    {
        yield return Deal("Heart_10", "Club_9", "Spade_8", "Diamond_8", "Club_3");
        bridge.Hit();
        yield return WaitForResult();

        Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
        Assert.AreEqual(21, bridge.PlayerTotal);
        Assert.AreEqual(3, bridge.PlayerCards.Count);
        Assert.IsFalse(bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(20, bridge.SummonStatModifierPercent);
        AssertResolution(game.State.LastBlackjackResolution, GameManager.BlackjackResult.Win, BlackjackWinType.Regular, 21, 3);
    }

    [UnityTest]
    public IEnumerator SummonPreviewAndUnitApplyTheOutcomeAfterRelics(
        [ValueSource(nameof(summonCases))] (int Percent, int Adjustment, int Strength) summonCase)
    {
        var (percent, adjustment, expectedStrength) = summonCase;
        var deploymentManager = game.GetComponent<BattleManager>();
        yield return Deal("Heart_10", "Club_9", "Diamond_8", "Spade_3", "Club_5");
        if (percent < 0) bridge.Hit();
        else manager.PlayerStand();
        yield return WaitForResult();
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

    [UnityTest]
    public IEnumerator DebuffAlsoAppliesToALowAce()
    {
        yield return Deal("Heart_A", "Club_8", "Spade_6", "Diamond_9", "Club_8", "Diamond_8");
        yield return HitAndWait();
        manager.PlayerStand();
        yield return WaitForResult();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(15, bridge.PlayerTotal);
        Assert.AreEqual(-10, bridge.SummonStatModifierPercent);
        Assert.AreEqual(0, game.State.OwnedUnits[0].Strength);
        Assert.AreEqual(-1, game.State.OwnedUnits[0].StrengthBreakdown.BlackjackAdjustment);
        Assert.AreEqual(5, game.State.OwnedUnits[1].Agility);
        Assert.AreEqual(7, game.State.OwnedUnits[2].Luck);
    }

    [UnityTest]
    public IEnumerator NaturalResolvesDuringDealAndAllowsPurchasesBeforeSummoning(
        [ValueSource(nameof(naturalCases))] (string Up, string Hole, GameManager.BlackjackResult Result, bool Revealed) naturalCase)
    {
        var (upCard, holeCard, expected, revealed) = naturalCase;
        yield return Deal(10, "Heart_A", upCard, "Spade_10", holeCard);
        yield return WaitForResult();
        Assert.AreEqual(RoundPhase.BlackjackResolved, game.CurrentPhase);
        Assert.AreEqual(expected, game.LastBlackjackResult);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 90 : 80, game.State.Gold);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win, bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 20 : 0, bridge.SummonStatModifierPercent);
        BlackjackWinType winType = expected == GameManager.BlackjackResult.Win
            ? BlackjackWinType.NaturalBlackjack : BlackjackWinType.None;
        AssertResolution(game.State.LastBlackjackResolution, expected, winType, 21, 2);
        Assert.AreEqual(revealed, bridge.Dealer.Hands[1].isOpened);
        Assert.IsTrue(game.TryOpenRelicShop());
        Assert.IsTrue(game.TryBuyRelic(Resources.Load<RelicDataSO>("Relics/StrawberryShortcake")));
        Assert.IsFalse(bridge.TrySummon());
        game.CloseRelicShop();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(expected == GameManager.BlackjackResult.Win ? 15 : 12, game.State.OwnedUnits[0].Strength);
    }

    [UnityTest]
    public IEnumerator ThreeCardTwentyOneLosesToDealerNatural()
    {
        yield return Deal(10, "Heart_10", "Club_A", "Spade_6", "Diamond_10", "Club_5");
        bridge.Hit();
        yield return WaitForResult();
        Assert.AreEqual(21, bridge.Player.CurrentSum);
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.AreEqual(70, game.State.Gold);
        Assert.IsTrue(OutcomeFlag("IsDealerNaturalBlackjackWin"));
        Assert.IsFalse(OutcomeFlag("IsDealerCharlieWin"));
        AssertResolution(game.State.LastBlackjackResolution, GameManager.BlackjackResult.Loss, BlackjackWinType.NaturalBlackjack, 21, 3);
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(3, game.State.OwnedUnits.Count);
        Assert.AreEqual(BlackjackState.None, manager.CurrentState);
    }

    [UnityTest]
    public IEnumerator FifthCardAutomaticallyResolvesCharlieAndKeepsEverySummon()
    {
        BlackjackResolution? published = null;
        game.PhaseChanged += phase =>
        {
            if (phase == RoundPhase.BlackjackResolved)
                published = game.State.LastBlackjackResolution;
        };

        yield return Deal("Heart_2", "Club_6", "Spade_2", "Diamond_5", "Club_2", "Diamond_2", "Heart_2", "Spade_10");
        Assert.IsNull(game.State.LastBlackjackResolution);
        for (int i = 0; i < 3; i++) yield return HitAndWait();
        bridge.Hit();
        yield return WaitForResult();
        Assert.AreEqual(BlackjackResult.PSpecialWin, manager.CurrentResult);
        Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
        Assert.IsTrue(OutcomeFlag("IsPlayerCharlieWin"));
        Assert.IsTrue(game.State.LastBlackjackWasCharlieWin);
        AssertResolution(published, GameManager.BlackjackResult.Win, BlackjackWinType.FiveCardCharlie, 10, 5);
        Assert.IsFalse(bridge.IsNaturalBlackjackWin);
        Assert.IsFalse(bridge.CanHit);
        Assert.AreEqual(8, game.State.PlayerDeck.Count);
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(5, game.State.OwnedUnits.Count);
        Assert.AreEqual(published, game.State.LastBlackjackResolution);
    }

    [UnityTest]
    public IEnumerator DealerCharlieEndsDrawingAndIsReportedSeparatelyFromNatural()
    {
        yield return Deal(10, "Heart_10", "Club_2", "Spade_8", "Diamond_2", "Heart_2", "Spade_2", "Heart_3", "Club_10");
        manager.PlayerStand();
        yield return WaitForResult();

        Assert.AreEqual(5, bridge.Dealer.CardCount);
        Assert.AreEqual(11, bridge.Dealer.CurrentSum);
        Assert.AreEqual(1, manager.DeckManager.Deck.CardCount);
        Assert.AreEqual(BlackjackResult.DSpecialWin, manager.CurrentResult);
        Assert.AreEqual(GameManager.BlackjackResult.Loss, game.LastBlackjackResult);
        Assert.IsTrue(OutcomeFlag("IsDealerCharlieWin"));
        Assert.IsFalse(game.State.LastBlackjackWasCharlieWin);
        Assert.IsFalse(OutcomeFlag("IsDealerNaturalBlackjackWin"));
        AssertResolution(game.State.LastBlackjackResolution, GameManager.BlackjackResult.Loss, BlackjackWinType.FiveCardCharlie, 18, 2);
        Assert.AreEqual(70, game.State.Gold);
    }

    [UnityTest]
    public IEnumerator TooFewCardsDoesNotSpendGoldOrAChip()
    {
        Assert.IsTrue(game.TryStartRun(1, 20, cards.Take(3).ToArray()));
        Assert.IsFalse(bridge.TryDeal(10));
        Assert.AreEqual(20, game.State.Gold);
        Assert.AreEqual(0, manager.BettingGold);
        Assert.AreEqual(1, game.State.Chips);
        Assert.AreEqual(RoundPhase.Preparation, game.CurrentPhase);
        yield break;
    }

    [UnityTest]
    public IEnumerator SealPurchaseChangesExactlyThreeDeckCardsForTheNextDeal(
        [ValueSource(nameof(sealCases))] (string Relic, Suit Suit, UnitSummonCard.CardSuit SummonSuit) sealCase)
    {
        var (relicName, suit, expectedSummonSuit) = sealCase;
        string id = suit == Suit.Heart ? "Spade_9" : "Heart_9";
        yield return Deal(id, id, id, id);
        manager.PlayerStand();
        yield return WaitForResult();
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
        yield return WaitForOpeningDeal();
        Assert.AreSame(selected[0], bridge.Player.Hands[0]);
        Assert.AreEqual(suit, bridge.GetDealtSuit(selected[0]));
        Assert.AreEqual(18, bridge.Player.CurrentSum);
        manager.PlayerStand();
        yield return WaitForResult();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual(expectedSummonSuit, game.State.OwnedUnits[2].SummonCard.Suit);
        Assert.AreEqual(game.State.OwnedUnits[1].SummonCard.Suit, game.State.OwnedUnits[3].SummonCard.Suit);
    }

    [UnityTest]
    public IEnumerator ShopRankRelicsChangeTheNextDealAndSummon(
        [ValueSource(nameof(rankCases))] (string Relic, Rank Rank, int Total) rankCase)
    {
        var (relicName, changedRank, changedTotal) = rankCase;
        var shop = typeof(CoreRoundFlowDemo).GetField("relicShop", InstanceMethods).GetValue(demo);
        var shopType = shop.GetType();
        yield return Deal("Heart_8", "Spade_8", "Diamond_A", "Club_7");
        manager.PlayerStand();
        yield return WaitForResult();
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
        Assert.IsEmpty(game.State.OwnedRelics);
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
        yield return WaitForOpeningDeal();
        if (changedTotal == 21) yield return WaitForResult();
        Assert.AreEqual(changedTotal, bridge.PlayerTotal);
        Assert.AreEqual(changedTotal == 21, bridge.IsNaturalBlackjackWin);
        Assert.AreEqual(changedRank, bridge.PlayerCards[0].Data.Rank);
        Assert.AreEqual(Suit.Heart, bridge.GetDealtSuit(bridge.PlayerCards[0]));
        Assert.AreSame(ace, bridge.PlayerCards[1]);
        Assert.AreEqual(changedRank, bridge.Dealer.Hands[0].Data.Rank);
        if (game.CurrentPhase == RoundPhase.Blackjack) manager.PlayerStand();
        yield return WaitForResult();
        Assert.IsTrue(bridge.TrySummon());
        Assert.AreEqual((UnitSummonCard.CardRank)changedRank, game.State.OwnedUnits[2].SummonCard.Rank);
    }

    [UnityTest]
    public IEnumerator ScarabRewardConvertsTheCurrentHandAndKeepsAcesWhenContinuing(
        [ValueSource(nameof(scarabCases))] (int Hits, int Conversions) scarabCase)
    {
        var (hits, expectedConversions) = scarabCase;
        var scarab = Resources.Load<RelicDataSO>("Relics/CursedScarab");
        var reward = Resources.Load<RelicDataSO>("Relics/RadiantScarabOfTheSunGod");
        string[] order = hits == 0
            ? new[] { "Heart_8", "Spade_3", "Diamond_10", "Club_7", "Heart_2", "Spade_10" }
            : new[] { "Heart_3", "Spade_10", "Diamond_3", "Club_7", "Heart_4", "Spade_4", "Club_4" };
        Assert.IsTrue(game.TryStartRun(1, 400, CardsInDealOrder(order)));

        for (int stage = 1; stage <= 4; stage++)
        {
            Assert.IsNull(game.State.LastBlackjackResolution);
            Assert.IsFalse(game.State.LastBlackjackWasCharlieWin);
            Random.InitState(ShuffleSeed);
            Assert.IsTrue(bridge.TryDeal());
            yield return WaitForOpeningDeal();
            for (int i = 0; i < hits; i++) yield return HitAndWait();
            manager.PlayerStand();
            yield return WaitForResult();
            Assert.AreEqual(GameManager.BlackjackResult.Win, game.LastBlackjackResult);
            Assert.AreEqual(hits == 3, game.State.LastBlackjackWasCharlieWin);

            if (stage == 1)
            {
                Assert.IsTrue(game.TryOpenRelicShop());
                Assert.IsTrue(game.TryBuyRelic(scarab));
                var deck = game.State.PlayerDeck.ToDictionary(card => card.Data.CardID);
                var seal = Resources.Load<RelicDataSO>("Relics/SuitSealClub");
                Assert.IsTrue(game.TryBuyRelic(seal, order.Take(3).Select(id => deck[id]).ToArray()));
                if (hits == 0)
                {
                    var cake = Resources.Load<RelicDataSO>("Relics/RaisinCake");
                    Assert.IsTrue(game.TryBuyRelic(cake, new[] { deck["Heart_8"], deck["Heart_2"], deck["Spade_3"] }));
                }
                game.CloseRelicShop();
                var getProgress = typeof(RunState).GetMethod("GetQuestProgress", InstanceMethods);
                Assert.AreEqual(0, getProgress.Invoke(game.State, new object[] { scarab }));
            }
            if (stage < 4)
            {
                Assert.IsTrue(bridge.TrySummon());
                Assert.IsTrue(game.TryStartBattle());
                Assert.IsTrue(game.TryCompleteBattle(true, 0));
                CallDemo("ContinueRun");
            }
        }

        Assert.IsFalse(game.State.OwnsRelic(scarab));
        Assert.IsTrue(game.State.OwnsRelic(reward));
        Assert.IsFalse(game.TryOpenRelicShop());
        Assert.IsFalse(bridge.TrySummon());
        var hand = bridge.PlayerCards.ToArray();
        int settledTotal = bridge.PlayerTotal;
        var tryConvert = typeof(RunBlackjackBridge).GetMethod("TryConvertAces", InstanceMethods);
        Assert.IsFalse((bool)tryConvert.Invoke(bridge, new object[] { new[] { hand[0], hand[0] } }));

        for (int i = 0; i < expectedConversions; i++)
            CallDemo("NavigateAceSelection", i == 0 ? 0 : 1, true);
        CallDemo("NavigateAceSelection", 0, true);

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

        var originalState = game.State;
        CallDemo("ReturnToLobby");
        CallDemo("LoadProgress");
        CallDemo("ResumeRunFromLobby");
        Assert.That(game.State, Is.Not.Null.And.Not.SameAs(originalState));
        Assert.IsTrue(game.State.OwnsRelic(reward));
        Assert.IsFalse(game.State.OwnsRelic(scarab));
        var deckById = game.State.PlayerDeck.ToDictionary(card => card.Data.CardID);
        string[] converted = new[] { order[0], order[2] }.Concat(order.Skip(4).Take(expectedConversions - 2)).ToArray();
        Assert.That(converted.Select(id => game.State.GetEffectiveRank(deckById[id])), Is.All.EqualTo(Rank.Ace));
        Assert.AreEqual(Suit.Club, game.State.GetEffectiveSuit(deckById[order[0]]));
        Assert.AreNotEqual(Rank.Ace, deckById[order[0]].Data.Rank);
        Assert.AreNotEqual(Rank.Ace, game.State.GetEffectiveRank(deckById[order[^1]]));
        CallDemo("ContinueRun");
        Random.InitState(ShuffleSeed);
        Assert.IsTrue(bridge.TryDeal());
        yield return WaitForOpeningDeal();
        Assert.That(bridge.PlayerCards.Select(card => card.Data.Rank), Is.EqualTo(new[] { Rank.Ace, Rank.Ace }));
    }

    private IEnumerator Deal(params string[] ids) => Deal(0, ids);

    private IEnumerator Deal(int betGold, params string[] ids)
    {
        Assert.IsTrue(game.TryStartRun(1, 80, CardsInDealOrder(ids)));
        Random.InitState(ShuffleSeed);
        Assert.IsTrue(bridge.TryDeal(betGold));
        yield return WaitForOpeningDeal();
    }

    private CardDataSO[] CardsInDealOrder(string[] ids)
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
        return ordered;
    }

    private void CallDemo(string method, params object[] args) =>
        typeof(CoreRoundFlowDemo).GetMethod(method, InstanceMethods).Invoke(demo, args);

    private bool OutcomeFlag(string name) =>
        (bool)typeof(RunBlackjackBridge).GetProperty(name, InstanceMethods).GetValue(bridge);

    private static void AssertResolution(BlackjackResolution? published, GameManager.BlackjackResult outcome,
        BlackjackWinType winType, int playerTotal, int playerCardCount)
    {
        Assert.IsTrue(published.HasValue);
        BlackjackResolution resolution = published.Value;
        Assert.AreEqual(outcome, resolution.Outcome);
        Assert.AreEqual(winType, resolution.WinType);
        Assert.AreEqual(playerTotal, resolution.PlayerTotal);
        Assert.AreEqual(playerCardCount, resolution.PlayerCardCount);
    }

    private static Object SceneReference(Object component, string field) =>
        new SerializedObject(component).FindProperty(field).objectReferenceValue;

    private IEnumerator WaitForOpeningDeal() => WaitFor(
        () => manager.CurrentState != BlackjackState.Preparation, "opening deal");

    private IEnumerator WaitForResult() => WaitFor(
        () => game.CurrentPhase == RoundPhase.BlackjackResolved && manager.CurrentState == BlackjackState.Result,
        "blackjack result");

    private IEnumerator HitAndWait()
    {
        int expectedCount = bridge.Player.CardCount + 1;
        bridge.Hit();
        // The card is added before the manager releases its Hit lock.
        yield return WaitFor(
            () => bridge.Player.CardCount == expectedCount && !(bool)hitInProgress.GetValue(manager),
            "Hit and its follow-up delay");
    }

    private static IEnumerator WaitFor(System.Func<bool> condition, string step)
    {
        float deadline = Time.realtimeSinceStartup + 8f;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), $"Timed out waiting for {step}.");
            yield return null;
        }
    }
}
