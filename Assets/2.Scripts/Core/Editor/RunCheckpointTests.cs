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

    private static RelicDataSO GetRelic(string name) => Resources.Load<RelicDataSO>($"Relics/{name}");

    private static object Invoke(object owner, string method, params object[] args) =>
        owner.GetType().GetMethod(method, PrivateInstance).Invoke(owner, args);
}
