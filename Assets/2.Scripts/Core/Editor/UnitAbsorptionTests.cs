using System.Text.RegularExpressions;
using BlackjackRoguelike.Relics;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class UnitAbsorptionTests
{
    private GameManager game;
    private OwnedUnit warrior;
    private OwnedUnit rogue;

    [SetUp]
    public void SetUp()
    {
        game = new GameObject("Core").AddComponent<GameManager>();
        Assert.IsTrue(game.TryStartRun(1, 0));
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[]
        {
            new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Five),
            new UnitSummonCard(UnitSummonCard.CardSuit.Clubs, UnitSummonCard.CardRank.Three),
            new UnitSummonCard(UnitSummonCard.CardSuit.Spades, UnitSummonCard.CardRank.Four)
        }));
        warrior = game.State.OwnedUnits[0];
        rogue = game.State.OwnedUnits[1];
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(game.gameObject);
    }

    [Test]
    public void OnlySuccessfulAbsorptionsNotifyAfterTheRosterAndStatsChange()
    {
        var archer = game.State.OwnedUnits[2];
        int notifications = 0;
        game.UnitAbsorbed += (target, materialId) =>
        {
            notifications++;
            Assert.AreSame(warrior, target);
            Assert.AreEqual(notifications == 1 ? rogue.InstanceId : archer.InstanceId, materialId);
            CollectionAssert.DoesNotContain(game.State.OwnedUnits, notifications == 1 ? rogue : archer);
            Assert.AreEqual(3, target.Luck);
            Assert.AreEqual(notifications == 1 ? 0 : 4, target.Agility);
        };

        Assert.IsFalse(game.TryAbsorb(warrior.InstanceId, warrior.InstanceId));
        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));
        Assert.AreEqual(1, notifications);
        Assert.IsFalse(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));
        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, archer.InstanceId));
        Assert.AreEqual(2, notifications);
    }

    [Test]
    public void CardSuitsChooseTheClassAndAbsorptionAddsThePrimaryStats()
    {
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 0));
        Assert.IsTrue(game.TryStartNextRound(1));
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[]
        {
            new UnitSummonCard(UnitSummonCard.CardSuit.Diamonds, UnitSummonCard.CardRank.Queen)
        }));
        var archer = game.State.OwnedUnits[2];
        var mage = game.State.OwnedUnits[3];
        Assert.AreEqual("warrior", warrior.UnitTypeId);
        Assert.AreEqual("rogue", rogue.UnitTypeId);
        Assert.AreEqual("archer", archer.UnitTypeId);
        Assert.AreEqual("mage", mage.UnitTypeId);

        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));
        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, archer.InstanceId));
        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, mage.InstanceId));

        CollectionAssert.AreEqual(new[] { warrior }, game.State.OwnedUnits);
        Assert.AreEqual("warrior", warrior.UnitTypeId);
        Assert.AreEqual(5, warrior.Strength);
        Assert.AreEqual(4, warrior.Agility);
        Assert.AreEqual(10, warrior.Intelligence);
        Assert.AreEqual(3, warrior.Luck);
    }

    [Test]
    public void EndingRunReturnsToLobbyWithoutRunData()
    {
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 5));
        Assert.IsTrue(game.TryStartNextRound(1));
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Loss));
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(false, 0));
        Assert.AreEqual(5, game.State.Gold);
        Assert.AreEqual(3, game.State.OwnedUnits.Count);

        game.PhaseChanged += phase =>
        {
            if (phase == RoundPhase.Inactive)
            {
                Assert.IsNull(game.State);
                Assert.AreEqual(System.Guid.Empty, game.CurrentRoundId);
            }
        };

        Assert.IsTrue(game.TryEndRun());
        Assert.AreEqual(RoundPhase.Inactive, game.CurrentPhase);
        Assert.IsTrue(game.TryStartRun(1, 0));
        Assert.AreEqual(0, game.State.Gold);
        Assert.AreEqual(0, game.State.OwnedUnits.Count);
    }

    [Test]
    public void BattleRejectsAbsorptionWithoutNotifying()
    {
        game.UnitAbsorbed += (_, _) => Assert.Fail("Absorption during battle");
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsFalse(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));
        Assert.AreEqual(0, warrior.Luck);
        CollectionAssert.Contains(game.State.OwnedUnits, rogue);
    }

    [Test]
    public void AbsorptionListenerCanUseTheUpdatedUnitAsMaterialImmediately()
    {
        var archer = game.State.OwnedUnits[2];
        var view = new GameObject("Warrior").AddComponent<PreparationUnitView>();
        view.transform.SetParent(game.transform);
        Assert.IsTrue(view.TryBind(game.State, warrior.InstanceId));
        game.UnitAbsorbed += (target, _) =>
        {
            if (target == warrior)
            {
                Assert.IsTrue(game.TryAbsorb(archer.InstanceId, warrior.InstanceId));
            }
        };

        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));

        Assert.IsFalse(view.gameObject.activeSelf);
        Assert.AreEqual(1, game.State.OwnedUnits.Count);
        Assert.AreEqual(5, archer.Strength);
        Assert.AreEqual(3, archer.Luck);
    }

    [Test]
    public void BattleBoundLabelShowsRecalculatedDeploymentStatsAfterAbsorption()
    {
        var table = Resources.Load<CombatValueTable>("SOs/Battle/Combat/CombatValueTable");
        var traitTable = Resources.Load<UnitTraitTable>("SOs/Battle/Combat/UnitTraitTable");
        Assert.IsNotNull(traitTable);
        Assert.IsNotNull(table);
        var deployment = new BattleDeployment(new[] { Calculate(warrior), Calculate(rogue) }, 3);
        var position = new GridPosition(GridLine.Front, 0);
        Assert.IsTrue(deployment.Place(deployment.Units[0], position));
        game.UnitAbsorbed += (target, materialId) =>
            Assert.IsTrue(deployment.ApplyAbsorption(Calculate(target), materialId.ToString()));

        var view = game.gameObject.AddComponent<PreparationUnitView>();
        var label = game.gameObject.AddComponent<TextMesh>();
        using var serialized = new SerializedObject(view);
        serialized.FindProperty("statsLabel").objectReferenceValue = label;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsTrue(view.TryBind(game.State, warrior.InstanceId, deployment));
        StringAssert.Contains("ATK 15", label.text);
        StringAssert.Contains("HP 150", label.text);

        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));

        StringAssert.Contains("ATK 23", label.text);
        StringAssert.Contains("HP 150", label.text);
        Assert.AreEqual(23, deployment.Grid.GetUnit(position).Data.Attack);
        Assert.AreEqual(150, deployment.Grid.GetUnit(position).Data.MaxHealth);

        BattleUnitData Calculate(OwnedUnit unit)
        {
            Assert.IsTrue(traitTable.TryGetTraits(unit.UnitTypeId, out var traits));
            Assert.IsTrue(CombatValueCalculator.TryCalculate(unit, table, traits.DisplayName, traits.Skill, out var data));
            return data;
        }
    }

    [Test]
    public void LabelWithoutBattleDataRefreshesPrimaryStatsAfterAbsorption()
    {
        var view = game.gameObject.AddComponent<PreparationUnitView>();
        var label = game.gameObject.AddComponent<TextMesh>();
        using var serialized = new SerializedObject(view);
        serialized.FindProperty("statsLabel").objectReferenceValue = label;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsTrue(view.TryBind(game.State, rogue.InstanceId));
        Assert.IsTrue(view.TryBind(game.State, warrior.InstanceId));
        StringAssert.Contains("LCK 0", label.text);
        game.UnitAbsorbed += (_, _) => StringAssert.Contains("LCK 3", label.text);

        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, rogue.InstanceId));

        Assert.IsTrue(view.gameObject.activeSelf);
        StringAssert.Contains("LCK 3", label.text);
        StringAssert.DoesNotContain("ATK", label.text);
        StringAssert.DoesNotContain("HP", label.text);
    }

    [Test]
    public void ChainedAbsorptionKeepsRelicBonusesSeparateAndRefreshesTheLabel()
    {
        Assert.IsTrue(game.TryStartBattle());
        Assert.IsTrue(game.TryCompleteBattle(true, 30));
        Assert.IsTrue(game.TryStartNextRound(1));
        Assert.IsTrue(game.TryStartBlackjack());
        Assert.IsTrue(game.TryResolveBlackjack(game.CurrentRoundId, GameManager.BlackjackResult.Win));
        Assert.IsTrue(game.TryOpenRelicShop());
        var cake = Resources.Load<RelicDataSO>("Relics/StrawberryShortcake");
        Assert.IsTrue(game.TryBuyRelic(cake));
        game.CloseRelicShop();
        Assert.IsTrue(game.TryCompleteBlackjack(GameManager.BlackjackResult.Win, new[]
        {
            new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Eight),
            new UnitSummonCard(UnitSummonCard.CardSuit.Hearts, UnitSummonCard.CardRank.Nine)
        }));
        var intermediate = game.State.OwnedUnits[3];
        var material = game.State.OwnedUnits[4];

        var view = game.gameObject.AddComponent<PreparationUnitView>();
        var label = game.gameObject.AddComponent<TextMesh>();
        using var serialized = new SerializedObject(view);
        serialized.FindProperty("statsLabel").objectReferenceValue = label;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsTrue(view.TryBind(game.State, warrior.InstanceId));

        Assert.IsTrue(game.TryAbsorb(intermediate.InstanceId, material.InstanceId));
        Assert.AreEqual(19, intermediate.Strength);
        Assert.AreEqual(9, intermediate.StrengthBreakdown.AbsorptionBonus);
        Assert.AreEqual(2, intermediate.StrengthBreakdown.RelicBonus);
        Assert.IsTrue(game.TryAbsorb(warrior.InstanceId, intermediate.InstanceId));
        Assert.AreEqual(24, warrior.Strength);
        Assert.AreEqual(17, warrior.StrengthBreakdown.AbsorptionBonus);
        Assert.AreEqual(2, warrior.StrengthBreakdown.RelicBonus);
        StringAssert.Contains("STR 24 (+17 Absorb +2 Relic)", Regex.Replace(label.text, "<[^>]+>", ""));
    }
}
