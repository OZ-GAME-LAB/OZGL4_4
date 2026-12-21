using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CoreRoundFlowDemo : MonoBehaviour
{
    private const int UnitsPerRow = 3;
    private const int RosterPageSize = 5;
    private const float EnemyTurnDelay = 0.45f;
    private const int PlaytestStartingGold = 150;
    private static readonly string[] TableColors = { "Green", "Burgundy", "Navy", "Black" };

    [SerializeField] private GameManager gameManager;
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private BlackjackManager blackjackManager;
    [SerializeField] private PreparationUnitView warriorTemplate;
    [SerializeField] private PreparationUnitView rogueTemplate;
    [SerializeField] private PreparationUnitView archerTemplate;
    [SerializeField] private PreparationUnitView mageTemplate;
    [SerializeField] private TextMesh instructionLabel;

    private readonly List<PreparationUnitView> unitViews = new List<PreparationUnitView>();
    private readonly List<AttackResult> attackResults = new List<AttackResult>();
    private readonly HashSet<Guid> newlySummoned = new HashSet<Guid>();
    private readonly Dictionary<CardInstance, float> sealRevealTimes = new();
    private readonly PlaytestCardArt cardArt = new PlaytestCardArt();
    private readonly PlaytestDeckView deckView = new PlaytestDeckView();
    private readonly PlaytestLobby lobby = new PlaytestLobby();
    private CardDataSO[] deckCards;
    private PlaytestRelicShop relicShop;
    private RunBlackjackBridge blackjack;
    private GridPosition cursor;
    private int unitIndex;
    private bool FinalStageWon => gameManager.LastBattleWon == true
        && !battleManager.HasStage(gameManager.State.RoundNumber + 1);
    private string lastRunStatus;
    private Guid? absorptionMaterial;
    private Guid? absorptionRecipient;
    private bool viewsDirty;
    private float nextEnemyAction;
    private string battleMessage;
    private GUIStyle hudStyle;
    private GUIStyle headingStyle;
    private GUIStyle unitStatsStyle;
    private GUIStyle centeredStyle;
    private GUIStyle summonStatStyle;
    private Camera tableCamera;
    private SpriteRenderer tableBackdrop;
    private int selectedTableColor;
    private readonly GUIContent unitStatsContent = new GUIContent();
    private Vector2Int unitViewScreenSize;

    private void Start()
    {
        warriorTemplate.gameObject.SetActive(false);
        rogueTemplate.gameObject.SetActive(false);
        archerTemplate.gameObject.SetActive(false);
        mageTemplate.gameObject.SetActive(false);
        instructionLabel.gameObject.SetActive(false);
        tableCamera = Camera.main;
        if (Application.isPlaying && tableCamera != null)
        {
            var table = new GameObject("Playtest table");
            table.transform.SetParent(tableCamera.transform, false);
            table.transform.localPosition = Vector3.forward * (tableCamera.farClipPlane * 0.9f);
            tableBackdrop = table.AddComponent<SpriteRenderer>();
            SetTableColor(0);
            tableBackdrop.sortingOrder = short.MinValue;
        }

        deckCards = Resources.LoadAll<CardDataSO>("SOs/Cards")
            .OrderBy(card => card.Suit).ThenBy(card => card.Rank).ToArray();
        cardArt.Load(deckCards);
        relicShop = new PlaytestRelicShop(gameManager);
        blackjack = new RunBlackjackBridge(gameManager, blackjackManager);
        if (deckCards.Length < 4)
        {
            battleMessage = "Card assets are missing. Check Resources/SOs/Cards.";
            return;
        }

        battleManager.BattleFinished += OnBattleFinished;
        gameManager.PhaseChanged += OnPhaseChanged;
        gameManager.UnitAbsorbed += OnUnitAbsorbed;
    }

    private void OnDestroy()
    {
        blackjack?.Dispose();
        battleManager.BattleFinished -= OnBattleFinished;
        gameManager.PhaseChanged -= OnPhaseChanged;
        gameManager.UnitAbsorbed -= OnUnitAbsorbed;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (lobby.IsCodexOpen)
        {
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                lobby.CloseCodex();
            }
            return;
        }
        if (gameManager.IsDeckViewOpen)
        {
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                gameManager.CloseDeckView();
            }
            return;
        }

        if (gameManager.IsRelicShopOpen)
        {
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                relicShop.GoBack();
            }
            return;
        }

        switch (gameManager.CurrentPhase)
        {
            case RoundPhase.Preparation when keyboard?.spaceKey.wasPressedThisFrame == true:
                StartBlackjack();
                break;
            case RoundPhase.Blackjack when keyboard != null:
                ReadBlackjackInput(keyboard);
                break;
            case RoundPhase.BlackjackResolved when keyboard?.spaceKey.wasPressedThisFrame == true:
                SummonBlackjackHand();
                break;
            case RoundPhase.Deployment when keyboard != null:
                ReadDeploymentInput(keyboard);
                break;
            case RoundPhase.Battle:
                if (PressedButton(DefeatButton))
                {
                    ForceDefeat();
                }
                else
                {
                    ReadBattleInput(keyboard);
                }
                break;
            case RoundPhase.Result when keyboard?.spaceKey.wasPressedThisFrame == true:
                ContinueRun();
                break;
            case RoundPhase.Inactive when deckCards?.Length >= 4 && keyboard?.spaceKey.wasPressedThisFrame == true:
                StartRunFromLobby();
                break;
        }
    }

    private void LateUpdate()
    {
        if (tableBackdrop != null && tableBackdrop.sprite != null)
        {
            // The core camera is orthographic. Fill the viewport without distorting the felt.
            Vector3 size = tableBackdrop.sprite.bounds.size;
            float height = 2 * tableCamera.orthographicSize;
            float scale = Mathf.Max(height / size.y, height * tableCamera.aspect / size.x);
            tableBackdrop.transform.localScale = new Vector3(scale, scale, 1);
        }

        var screenSize = new Vector2Int(Screen.width, Screen.height);
        if (gameManager.CurrentPhase == RoundPhase.Deployment && battleManager.Deployment != null
            && (viewsDirty || unitViewScreenSize != screenSize))
        {
            viewsDirty = false;
            unitViewScreenSize = screenSize;
            ShowSummonedUnits();
        }
        if (gameManager.CurrentPhase == RoundPhase.Deployment)
        {
            bool showUnits = !gameManager.IsRelicShopOpen && !gameManager.IsDeckViewOpen;
            foreach (var view in unitViews)
            {
                if (view != null && view.Unit != null && view.gameObject.activeSelf != showUnits)
                    view.gameObject.SetActive(showUnits);
            }
        }
    }

    private void OnUnitAbsorbed(OwnedUnit target, Guid materialId)
    {
        if (absorptionMaterial == materialId)
        {
            absorptionMaterial = null;
        }

        newlySummoned.Remove(materialId);
        absorptionRecipient = target.InstanceId;
        battleMessage = $"{target.UnitTypeId} absorbed a unit. Check the updated stat bonuses.";
        viewsDirty = true;
    }

    private void StartBlackjack()
    {
        newlySummoned.Clear();
        sealRevealTimes.Clear();
        blackjack.TryDeal();
    }

    private void ReadBlackjackInput(Keyboard keyboard)
    {
        if (keyboard.hKey.wasPressedThisFrame)
        {
            blackjack.Hit();
        }
        else if (keyboard.sKey.wasPressedThisFrame)
        {
            blackjackManager.PlayerStand();
        }
    }

    private void SummonBlackjackHand()
    {
        int previousCount = gameManager.State.OwnedUnits.Count;
        if (blackjack.TrySummon())
        {
            for (int i = previousCount; i < gameManager.State.OwnedUnits.Count; i++)
            {
                newlySummoned.Add(gameManager.State.OwnedUnits[i].InstanceId);
            }

            if (battleManager.Deployment != null)
            {
                gameManager.State.RestoreStartingFormation(battleManager.Deployment);
            }
            cursor = new GridPosition(GridLine.Front, 0);
            unitIndex = 0;
            if (battleManager.Deployment != null)
            {
                var units = battleManager.Deployment.Units;
                for (int i = 0; i < units.Count; i++)
                {
                    if (Guid.TryParse(units[i].Id, out Guid id) && newlySummoned.Contains(id))
                    {
                        unitIndex = i;
                        break;
                    }
                }
            }
            viewsDirty = true;
            battleMessage = null;
        }
    }

    private void OnPhaseChanged(RoundPhase phase)
    {
        // The live grid will change as units move and die during combat.
        if (phase == RoundPhase.Battle && battleManager.Deployment != null)
        {
            gameManager.State.RememberStartingFormation(battleManager.Deployment);
        }
    }

    private void ShowSummonedUnits()
    {
        ClearUnitViews();
        BattleDeployment deployment = battleManager.Deployment;
        IReadOnlyList<BattleUnit> roster = deployment.Units;
        if (absorptionRecipient is Guid recipient)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].Id == recipient.ToString())
                {
                    unitIndex = i;
                    break;
                }
            }
            absorptionRecipient = null;
        }
        unitIndex = Mathf.Clamp(unitIndex, 0, Mathf.Max(0, roster.Count - 1));
        int first = RosterPageStart;
        int end = Mathf.Min(first + RosterPageSize, roster.Count);
        Camera camera = Camera.main;
        float depth = camera.WorldToViewportPoint(warriorTemplate.transform.position).z;
        for (int i = first; i < end; i++)
        {
            string id = roster[i].Id;
            OwnedUnit unit = gameManager.State.OwnedUnits.First(owned => owned.InstanceId.ToString() == id);
            PreparationUnitView template = unit.UnitTypeId switch
            {
                "warrior" => warriorTemplate,
                "rogue" => rogueTemplate,
                "archer" => archerTemplate,
                _ => mageTemplate
            };
            int slot = i - first;
            float pageCenter = (end - first - 1) / 2f;
            float x = UseCompactRoster
                ? 0.5f + (slot - pageCenter) / RosterPageSize
                : (slot % UnitsPerRow + 1) / (UnitsPerRow + 1f);
            float y = UseCompactRoster
                ? Mathf.Lerp(144, DeploymentHudTop, 0.12f)
                : Mathf.Lerp(128, DeploymentHudTop, slot < UnitsPerRow ? 0.12f : 0.61f);
            Vector3 position = camera.ViewportToWorldPoint(new Vector3(x, 1 - y / Screen.height, depth));
            var view = Instantiate(template, position, template.transform.rotation);
            view.name = template.name;
            if (!view.TryBind(gameManager.State, unit.InstanceId, deployment))
            {
                Destroy(view.gameObject);
                continue;
            }

            if (view.StatsLabel != null && view.StatsLabel.TryGetComponent(out Renderer labelRenderer))
            {
                labelRenderer.enabled = false;
            }
            view.gameObject.SetActive(true);
            unitViews.Add(view);
        }
    }

    private void ReadDeploymentInput(Keyboard keyboard)
    {
        BattleDeployment deployment = battleManager.Deployment;
        if (deployment == null || deployment.Units.Count == 0)
        {
            return;
        }

        ReadCursor(keyboard);
        unitIndex = Mathf.Min(unitIndex, deployment.Units.Count - 1);
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            int previousPage = RosterPageStart;
            int direction = keyboard.shiftKey.isPressed ? -1 : 1;
            unitIndex = (unitIndex + direction + deployment.Units.Count) % deployment.Units.Count;
            viewsDirty |= previousPage != RosterPageStart;
        }

        if (keyboard.fKey.wasPressedThisFrame)
        {
            ReadAbsorptionSelection(deployment.Units[unitIndex]);
        }
        else if (keyboard.escapeKey.wasPressedThisFrame && absorptionMaterial.HasValue)
        {
            absorptionMaterial = null;
            battleMessage = null;
        }
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            PlaceSelectedUnit(deployment);
        }
        else if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            BattleUnit unit = deployment.Grid.GetUnit(cursor);
            if (unit != null)
            {
                deployment.Remove(unit);
                battleMessage = null;
            }
        }
        else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            if (battleManager.CanStartBattle)
            {
                StartBattle();
            }
            else
            {
                battleMessage = "Deploy at least one unit.";
            }
        }
    }

    private void PlaceSelectedUnit(BattleDeployment deployment)
    {
        if (unitIndex >= deployment.Units.Count)
        {
            return;
        }
        battleMessage = deployment.Place(deployment.Units[unitIndex], cursor)
            ? null
            : "Choose an empty slot or move a deployed unit.";
    }

    private void ReadAbsorptionSelection(BattleUnit selected)
    {
        Guid selectedId = Guid.Parse(selected.Id);
        if (!absorptionMaterial.HasValue)
        {
            absorptionMaterial = selectedId;
            battleMessage = $"Material: {RosterName(selected)}. Choose the recipient and press F.";
        }
        else if (absorptionMaterial.Value == selectedId)
        {
            absorptionMaterial = null;
            battleMessage = null;
        }
        else if (!gameManager.TryAbsorb(selectedId, absorptionMaterial.Value))
        {
            battleMessage = "This unit could not absorb the selected material.";
        }
    }

    private void StartBattle()
    {
        if (!battleManager.StartBattle())
        {
            battleMessage = "Unable to start this encounter.";
            return;
        }

        foreach (PreparationUnitView view in unitViews)
        {
            if (view != null)
            {
                view.gameObject.SetActive(false);
            }
        }

        EnemyParty enemies = battleManager.Enemies;
        enemies.Grid.TryGetPosition(enemies.Units[0], out cursor);
        battleMessage = null;
        nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
    }

    private void ReadBattleInput(Keyboard keyboard)
    {
        BattleFlow flow = battleManager.Flow;
        BattleUnit acting = flow?.CurrentUnit;
        if (acting == null)
        {
            return;
        }

        if (acting.Team == BattleTeam.Enemy)
        {
            if (Time.unscaledTime >= nextEnemyAction)
            {
                PlayEnemyTurn(acting);
            }
            return;
        }

        if (keyboard == null)
        {
            return;
        }

        ReadCursor(keyboard);
        if (keyboard.mKey.wasPressedThisFrame)
        {
            if (flow.CanMoveCurrentUnit(cursor))
            {
                flow.MoveCurrentUnit(cursor);
                battleMessage = $"{UnitName(acting)} moved.";
            }
            else
            {
                battleMessage = "Move one adjacent slot, once per turn.";
            }
        }
        else if (keyboard.aKey.wasPressedThisFrame)
        {
            if (flow.TryGetAttackTarget(cursor, out _))
            {
                Attack(flow, acting, cursor);
            }
            else
            {
                battleMessage = "Select an enemy. Warriors and rogues attack from the front row.";
            }
        }
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            flow.EndTurn();
            nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        }
    }

    private void PlayEnemyTurn(BattleUnit acting)
    {
        if (!battleManager.PlayEnemyTurn(out EnemyAction action, attackResults))
        {
            return;
        }

        nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        if (action.Type == EnemyActionType.Pass)
        {
            battleMessage = $"{UnitName(acting)} passed.";
            return;
        }

        battleMessage = $"{UnitName(acting)} {action.Type}: {FormatAttackResults()}";
    }

    private void Attack(BattleFlow flow, BattleUnit acting, GridPosition target)
    {
        if (flow.AttackWithCurrentUnit(target, attackResults))
        {
            battleMessage = $"{UnitName(acting)} Attack: {FormatAttackResults()}";
            nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        }
    }

    private string FormatAttackResults() => string.Join(", ", attackResults.Select(result =>
        result.Kind switch
        {
            AttackResultKind.Shield => $"{UnitName(result.Target)} +{result.Amount} shield",
            AttackResultKind.Stance => $"{UnitName(result.Target)} took counter stance",
            AttackResultKind.Counter => $"{UnitName(result.Target)} took {result.Amount} counter damage",
            _ => $"{UnitName(result.Target)} took {result.Amount} damage"
        }));

    private void ReadCursor(Keyboard keyboard)
    {
        int row = (int)cursor.Line;
        int lane = cursor.Lane;
        if (keyboard.leftArrowKey.wasPressedThisFrame) row--;
        if (keyboard.rightArrowKey.wasPressedThisFrame) row++;
        if (keyboard.upArrowKey.wasPressedThisFrame) lane--;
        if (keyboard.downArrowKey.wasPressedThisFrame) lane++;
        cursor = new GridPosition((GridLine)Mathf.Clamp(row, 0, BattleGrid.LineCount - 1),
            Mathf.Clamp(lane, 0, BattleGrid.LaneCount - 1));
    }

    private void OnBattleFinished(BattleResult result)
    {
        if (result == BattleResult.Defeat)
        {
            ReturnToLobbyAfterDefeat();
        }
    }

    private void ForceDefeat()
    {
        if (gameManager.TryCompleteBattle(gameManager.CurrentRoundId, false, 0))
        {
            ReturnToLobbyAfterDefeat();
        }
    }

    private void ReturnToLobbyAfterDefeat()
    {
        if (gameManager.LastBattleWon == false)
        {
            ReturnToLobby($"지난 런 · {gameManager.State.RoundNumber}스테이지 패배");
        }
    }

    private void ContinueRun()
    {
        if (FinalStageWon)
        {
            ReturnToLobby($"지난 런 · {gameManager.State.RoundNumber}스테이지 클리어");
            return;
        }

        if (gameManager.TryStartNextRound(1))
        {
            ClearRound();
            StartBlackjack();
        }
    }

    private void ReturnToLobby(string result)
    {
        if (gameManager.TryEndRun())
        {
            ClearRound();
            lastRunStatus = result;
        }
    }

    private void StartRunFromLobby()
    {
        if (gameManager.TryStartRun(1, PlaytestStartingGold, deckCards))
        {
            lastRunStatus = null;
            ClearRound();
            relicShop.Reset();
            StartBlackjack();
        }
    }

    private static Rect DefeatButton => new Rect(12, Mathf.Max(107, Screen.height - 48), 148, 34);
    private GUIStyle runPlate;
    private GUIStyle runButton;
    private GUIStyle primaryRunButton;
    private GUIStyle runTitle;
    private GUIStyle feltButton;
    private GUIStyle selectedFeltButton;
    private static Rect DeckViewButton => new Rect(Screen.width - 152, 10, 140, 36);
    private static Rect TableColorToolbar
    {
        get
        {
            float width = Mathf.Min(278, Screen.width * 0.41f);
            return new Rect(DeckViewButton.x - width - 8, DeckViewButton.y, width, DeckViewButton.height);
        }
    }

    private static bool PressedButton(Rect rect)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
        {
            return false;
        }

        Vector2 position = mouse.position.ReadValue();
        return rect.Contains(new Vector2(position.x, Screen.height - position.y));
    }

    private void ClearRound()
    {
        ClearUnitViews();
        battleManager.EndBattle();
        blackjack.Clear();
        newlySummoned.Clear();
        sealRevealTimes.Clear();
        absorptionMaterial = null;
        absorptionRecipient = null;
        battleMessage = null;
        viewsDirty = false;
    }

    private void ClearUnitViews()
    {
        foreach (PreparationUnitView view in unitViews)
        {
            if (view != null)
            {
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
        }

        unitViews.Clear();
    }

    private void OnGUI()
    {
        if (gameManager.State == null)
        {
            if (lobby.Draw(cardArt, deckCards?.Length >= 4, battleMessage ?? lastRunStatus))
            {
                StartRunFromLobby();
            }
            return;
        }

        DrawRunHud();
        if (tableBackdrop != null && !gameManager.IsDeckViewOpen && !gameManager.IsRelicShopOpen)
        {
            DrawFeltButtons();
        }
    }

    private void DrawFeltButtons()
    {
        feltButton ??= new GUIStyle(runPlate) { alignment = TextAnchor.MiddleCenter, fontSize = 12, normal = { textColor = Color.white } };
        selectedFeltButton ??= new GUIStyle(PlaytestMenuSkin.Panel("F_UI_Panel_O_2", 11))
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            normal = { textColor = new Color(0.17f, 0.10f, 0.09f) }
        };
        Rect bar = TableColorToolbar;
        float width = bar.width / TableColors.Length;
        for (int i = 0; i < TableColors.Length; i++)
        {
            var button = new Rect(bar.x + i * width, bar.y + 3, width - 3, bar.height - 6);
            if (GUI.Button(button, TableColors[i], i == selectedTableColor ? selectedFeltButton : feltButton) &&
                i != selectedTableColor)
            {
                SetTableColor(i);
            }
        }
    }

    private void SetTableColor(int index)
    {
        string suffix = index == 0 ? "" : TableColors[index];
        string path = "CorePlaytestTable" + suffix;
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogError($"Missing playtest table sprite: {path}", this);
            return;
        }

        tableBackdrop.sprite = sprite;
        selectedTableColor = index;
    }

    private void DrawRunHud()
    {
        hudStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
        headingStyle ??= new GUIStyle(hudStyle) { fontSize = 19, fontStyle = FontStyle.Bold };
        runPlate ??= PlaytestMenuSkin.Panel("F_UI_Panel_A", 9);
        runButton ??= PlaytestMenuSkin.Button(null, "A", 1, 14);
        primaryRunButton ??= PlaytestMenuSkin.Button(null, "B", 4, 14, highlighted: true);

        bool showingDeck = gameManager.IsDeckViewOpen;
        if (GUI.Button(DeckViewButton, showingDeck ? "Deck [Esc]" : "View Deck", runButton))
        {
            if (showingDeck)
            {
                gameManager.CloseDeckView();
            }
            else if (gameManager.TryOpenDeckView())
            {
                deckView.Open(gameManager.State);
            }
            return;
        }

        if (showingDeck)
        {
            deckView.Draw(hudStyle, headingStyle, runPlate, cardArt);
            return;
        }
        if (gameManager.IsRelicShopOpen)
        {
            relicShop.Draw(runPlate, runButton, primaryRunButton);
            return;
        }

        RoundPhase phase = gameManager.CurrentPhase;
        string status = phase switch
        {
            RoundPhase.Preparation => "Blackjack  |  Ready",
            RoundPhase.Blackjack => "Blackjack",
            RoundPhase.BlackjackResolved when blackjack.IsNaturalBlackjackWin => "Natural Blackjack",
            RoundPhase.BlackjackResolved => $"Blackjack · {gameManager.LastBlackjackResult}",
            RoundPhase.Deployment => "Absorb & deploy",
            RoundPhase.Battle => $"Battle  |  Round {battleManager.Flow?.Round}",
            RoundPhase.Result when FinalStageWon => $"Run clear  |  Gold {gameManager.State.Gold}",
            RoundPhase.Result => gameManager.LastBattleWon == true ? $"Victory  |  Gold {gameManager.State.Gold}" : "Defeat",
            _ => "Core playtest"
        };
        float width = Mathf.Min(435, TableColorToolbar.x - 22);
        var title = new Rect(12, 10, width, 36);
        GUI.Box(title, GUIContent.none, runPlate);
        runTitle ??= new GUIStyle(headingStyle) { wordWrap = false, clipping = TextClipping.Clip };
        runTitle.fontSize = width > 265 ? 19 : Mathf.Clamp(Mathf.FloorToInt(width / 13f), 10, 16);
        GUI.Label(new Rect(title.x + 11, title.y + 5, title.width - 22, 26),
            $"{status}  |  Stage {gameManager.State.RoundNumber}", runTitle);

        if (phase is RoundPhase.Blackjack or RoundPhase.BlackjackResolved)
        {
            DrawBlackjackHud(phase == RoundPhase.BlackjackResolved);
            return;
        }

        string instructions = phase switch
        {
            RoundPhase.Preparation => "Space: deal cards",
            RoundPhase.Deployment => "Select a unit, then choose a slot. To absorb, pick a material first or drag it onto a unit.",
            RoundPhase.Battle => "Arrows: slot. M: move to ally slot. A: attack enemy slot. Space: wait. Enemy turns run automatically.",
            RoundPhase.Result when FinalStageWon => "Space: return to lobby",
            RoundPhase.Result => "Space: next stage",
            _ => battleMessage
        };
        GUI.Label(new Rect(23, 51, Mathf.Min(620, Screen.width - 46), 43), instructions, hudStyle);

        if (gameManager.CanOpenRelicShop &&
            GUI.Button(new Rect(12, 98, 169, 30), RelicShopLabel, runButton))
        {
            relicShop.Open();
        }

        if (phase == RoundPhase.Deployment && battleManager.Deployment != null)
        {
            DrawDeploymentActions(battleManager.Deployment);
            DrawDeploymentUnitStats();
            DrawDeploymentHud(battleManager.Deployment);
        }
        else if (phase == RoundPhase.Battle && battleManager.Flow != null)
        {
            var flow = battleManager.Flow;
            GUI.Label(new Rect(24, 106, width - 24, 28),
                $"Turn: {UnitName(flow.CurrentUnit)} ({flow.CurrentUnit?.Team})  |  {battleMessage}", hudStyle);
            float boardWidth = Mathf.Min(900, Screen.width - 32);
            float x = (Screen.width - boardWidth) / 2;
            float y = Mathf.Max(140, (Screen.height - 222) / 2f);
            DrawGrid(battleManager.Deployment.Grid, new Rect(x, y, boardWidth / 2 - 4, 222), "Allies");
            DrawGrid(battleManager.Enemies.Grid, new Rect(x + boardWidth / 2 + 4, y, boardWidth / 2 - 4, 222), "Enemies");
            GUI.Button(DefeatButton, "Force defeat", runButton);
        }
    }

    internal static Rect DrawOverlayPanel(float maxWidth, float maxHeight, GUIStyle style)
    {
        const float top = 52;
        float availableHeight = Screen.height - top - 12;
        float width = Mathf.Min(maxWidth, Screen.width - 24);
        float height = Mathf.Min(maxHeight, availableHeight);
        var panel = new Rect((Screen.width - width) / 2, top + (availableHeight - height) / 2, width, height);
        GUI.Box(panel, GUIContent.none, style);
        return panel;
    }

    private string RelicShopLabel => $"Relic Shop  ·  {gameManager.State.Gold} G";

    private void DrawBlackjackHud(bool finished)
    {
        if (blackjack == null)
        {
            return;
        }

        Vector2 artSize = tableBackdrop != null && tableBackdrop.sprite != null
            ? tableBackdrop.sprite.rect.size : new Vector2(1672, 941);
        var table = new BlackjackTableLayout(new Vector2(Screen.width, Screen.height), artSize.x / artSize.y, finished);
        string dealerTotal = blackjack.Dealer.Hands.All(card => card.isOpened) ? $"  {blackjack.Dealer.CurrentSum}" : "";
        DrawTableHand(blackjack.Dealer.Hands, $"Dealer{dealerTotal}", table.DealerHand, table.HandLabelHeight);
        string playerLabel = finished && gameManager.LastBlackjackResult == GameManager.BlackjackResult.Win
            ? "Winning hand" : "Your hand";
        string modifier = finished ? $"  ·  Main stat {blackjack.SummonStatModifierPercent:+0;-0;0}%" : "";
        DrawTableHand(blackjack.PlayerCards, $"{playerLabel}  {blackjack.PlayerTotal}{modifier}",
            table.PlayerHand, table.HandLabelHeight, showAll: finished);

        if (finished)
        {
            var cards = blackjack.SummonCards;
            Rect preview = table.SummonPreview;
            float tileWidth = Mathf.Min(117, preview.width / Mathf.Max(1, cards.Count));
            float x = preview.center.x - cards.Count * tileWidth / 2;
            for (int i = 0; i < cards.Count; i++)
            {
                UnitSummonCard card = cards[i];
                string type = OwnedUnit.GetUnitTypeId(card.Suit);
                var tile = new Rect(x + i * tileWidth, preview.y, tileWidth - 4, preview.height);
                GUI.Box(tile, GUIContent.none, runPlate);
                DrawSummonPreview(tile, type, card);
            }

            Rect actions = table.Actions;
            float half = Mathf.Min(206, (actions.width - 10) / 2);
            if (GUI.Button(new Rect(actions.center.x - half - 5, actions.y, half, actions.height),
                $"Summon {cards.Count}  [Space]", primaryRunButton))
            {
                SummonBlackjackHand();
            }
            else if (gameManager.CanOpenRelicShop &&
                GUI.Button(new Rect(actions.center.x + 5, actions.y, half, actions.height), RelicShopLabel, runButton))
            {
                relicShop.Open();
            }
            return;
        }

        bool enabled = GUI.enabled;
        GUI.enabled = enabled && blackjack.CanHit;
        Rect controls = table.Actions;
        float buttonWidth = Mathf.Min(148, (controls.width - 10) / 2);
        bool hit = GUI.Button(new Rect(controls.center.x - buttonWidth - 5, controls.y, buttonWidth, controls.height), "Hit  [H]", runButton);
        GUI.enabled = enabled;
        if (hit) blackjack.Hit();
        if (GUI.Button(new Rect(controls.center.x + 5, controls.y, buttonWidth, controls.height), "Stand  [S]", primaryRunButton))
        {
            blackjackManager.PlayerStand();
        }
    }

    private void DrawSummonPreview(Rect tile, string type, UnitSummonCard card)
    {
        float lineHeight = tile.height / 2;
        var unitLabel = new Rect(tile.x, tile.y, tile.width, lineHeight);
        if (tile.width >= 84 && cardArt.DrawUnitIcon(new Rect(tile.x + 6, tile.y + 2, 16, lineHeight - 3), type))
        {
            unitLabel.xMin += 18;
        }
        GUI.Label(unitLabel, $"{char.ToUpperInvariant(type[0])}{type.Substring(1)}", centeredStyle);

        summonStatStyle ??= new GUIStyle(centeredStyle) { richText = true, wordWrap = false, clipping = TextClipping.Clip };
        summonStatStyle.fontSize = Mathf.Clamp(Mathf.FloorToInt(tile.width / 9), 9, 13);
        string stats = "—";
        if (gameManager.State.TryPreviewSummonPrimaryStat(card, out UnitStatBreakdown stat))
        {
            string statName = SummonStat(card.Suit);
            if (stat.BlackjackAdjustment != 0)
            {
                int before = stat.Total - stat.BlackjackAdjustment;
                string color = stat.BlackjackAdjustment < 0 ? "#FFABAB" : "#A8E6A2";
                string change = $"<color={color}>{stat.Total} ({stat.BlackjackAdjustment:+0;-0})</color>";
                stats = tile.width >= 103 ? $"{statName} {before} → {change}" : $"{statName} {change}";
            }
            else
            {
                stats = $"{statName} {stat.Total}";
            }
        }
        GUI.Label(new Rect(tile.x + 3, tile.y + lineHeight, tile.width - 6, lineHeight), stats, summonStatStyle);
    }

    private static string SummonStat(UnitSummonCard.CardSuit suit) => suit switch
    {
        UnitSummonCard.CardSuit.Hearts => "STR",
        UnitSummonCard.CardSuit.Spades => "AGI",
        UnitSummonCard.CardSuit.Diamonds => "INT",
        _ => "LCK"
    };

    private static void DrawPanel(Rect area, Color background)
    {
        Color previous = GUI.color;
        GUI.color = background;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static bool UseCompactRoster => Screen.height < 720;

    private int RosterPageStart => unitIndex / RosterPageSize * RosterPageSize;

    private static float DeploymentHudTop => Mathf.Max(112, Screen.height - 174);

    private void DrawDeploymentActions(BattleDeployment deployment)
    {
        string absorbAction = absorptionMaterial.HasValue ? "Absorb into selected [F]" : "Pick material [F]";
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && unitIndex < deployment.Units.Count;
        if (GUI.Button(new Rect(181, 98, 174, 30), absorbAction, runButton))
        {
            ReadAbsorptionSelection(deployment.Units[unitIndex]);
        }
        GUI.enabled = enabled && battleManager.CanStartBattle;
        if (GUI.Button(new Rect(355, 98, 166, 30), "Start battle [Enter]", primaryRunButton))
        {
            StartBattle();
        }
        GUI.enabled = enabled;
    }

    private void DrawDeploymentUnitStats()
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        unitStatsStyle ??= new GUIStyle(hudStyle)
        {
            richText = true,
            padding = new RectOffset(10, 10, 6, 6)
        };
        int widthDivisor = UseCompactRoster ? RosterPageSize : UnitsPerRow + 1;
        unitStatsStyle.fontSize = Mathf.Clamp(Screen.width / (UseCompactRoster ? 72 : 66), 11, 16);
        float width = Mathf.Min(256, Screen.width / (float)widthDivisor - 12);
        float bottom = DeploymentHudTop - (string.IsNullOrEmpty(battleMessage) ? 6 : 26);
        Camera camera = Camera.main;
        Color previousColor = GUI.color;
        foreach (PreparationUnitView view in unitViews)
        {
            if (view == null || !view.isActiveAndEnabled || view.StatsLabel == null)
            {
                continue;
            }

            Vector3 anchor = camera.WorldToScreenPoint(view.StatsLabel.transform.position);
            Vector3 center = camera.WorldToScreenPoint(view.transform.position);
            unitStatsContent.text = view.StatsLabel.text;
            float height = unitStatsStyle.CalcHeight(unitStatsContent, width);
            float y = Screen.height - Mathf.Lerp(center.y, anchor.y, 0.75f);
            y = Mathf.Min(y, bottom - height);
            float x = Mathf.Clamp(anchor.x - width / 2, 6, Screen.width - width - 6);
            var panel = new Rect(x, y, width, height);
            bool selected = unitIndex < battleManager.Deployment.Units.Count &&
                battleManager.Deployment.Units[unitIndex].Id == view.Unit.InstanceId.ToString();
            GUI.color = absorptionMaterial == view.Unit.InstanceId ? new Color(0.32f, 0.18f, 0.09f)
                : selected ? new Color(0.09f, 0.25f, 0.25f)
                : new Color(0.07f, 0.10f, 0.14f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Label(panel, unitStatsContent, unitStatsStyle);
        }
    }

    private void DrawDeploymentHud(BattleDeployment deployment)
    {
        float y = DeploymentHudTop;
        float width = Mathf.Min(Screen.width - 24, 620);
        float rightWidth = width * 0.53f;
        float leftWidth = width - rightWidth - 6;
        var rosterPanel = new Rect(12, y, leftWidth, 162);
        if (!cardArt.DrawPanel(rosterPanel))
        {
            DrawPanel(rosterPanel, new Color(0.035f, 0.085f, 0.09f, 0.96f));
        }
        GUI.Label(new Rect(23, y + 5, leftWidth - 20, 20),
            $"Roster  |  {deployment.DeployedUnits.Count}/{deployment.MaxUnits} deployed", hudStyle);
        int first = RosterPageStart;
        int end = Mathf.Min(first + RosterPageSize, deployment.Units.Count);
        for (int i = first; i < end; i++)
        {
            BattleUnit unit = deployment.Units[i];
            Guid id = Guid.Parse(unit.Id);
            string marker = id == absorptionMaterial ? "Material" : newlySummoned.Contains(id) ? "New" : "";
            var row = new Rect(19, y + 28 + (i - first) * 21, leftWidth - 14, 20);
            if (i == unitIndex)
            {
                DrawPanel(row, new Color(0.15f, 0.34f, 0.33f));
            }
            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                unitIndex = i;
            }
            var label = new Rect(row.x + 4, row.y, row.width - 59, row.height);
            if (cardArt.DrawUnitIcon(new Rect(label.x, row.y + 2, 18, 16), unit.Data.UnitTypeId))
            {
                label.xMin += 20;
            }
            GUI.Label(label, RosterName(unit), hudStyle);
            GUI.Label(new Rect(row.xMax - 59, row.y, 59, row.height), marker, hudStyle);
        }
        if (deployment.Units.Count > RosterPageSize)
        {
            GUI.Label(new Rect(23, y + 135, leftWidth - 82, 21),
                $"{first + 1}-{end} of {deployment.Units.Count}  |  Tab: browse", hudStyle);
            bool enabled = GUI.enabled;
            float buttonX = 12 + leftWidth - 61;
            GUI.enabled = enabled && first > 0;
            bool previousPage = GUI.Button(new Rect(buttonX, y + 134, 24, 22), "<");
            GUI.enabled = enabled && end < deployment.Units.Count;
            bool nextPage = GUI.Button(new Rect(buttonX + 29, y + 134, 24, 22), ">");
            GUI.enabled = enabled;
            if (previousPage || nextPage)
            {
                unitIndex = previousPage ? first - RosterPageSize : end;
                viewsDirty = true;
            }
        }
        DrawGrid(deployment.Grid, new Rect(18 + leftWidth, y, rightWidth, 162), "Ally slots", deployment);
        if (!string.IsNullOrEmpty(battleMessage))
        {
            GUI.Label(new Rect(23, y - 23, width, 22), battleMessage, hudStyle);
        }
    }

    private void DrawGrid(BattleGrid grid, Rect area, string title, BattleDeployment deployment = null)
    {
        GUI.Box(area, GUIContent.none, runPlate);
        GUI.Label(new Rect(area.x + 8, area.y + 4, area.width - 16, 23), title, headingStyle);
        float columnWidth = (area.width - 24) / 2;
        float rowHeight = (area.height - 57) / BattleGrid.LaneCount;
        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            float x = area.x + 8 + line * (columnWidth + 8);
            GUI.Label(new Rect(x + 4, area.y + 27, columnWidth - 8, 22), line == 0 ? "Front" : "Back", hudStyle);
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                var position = new GridPosition((GridLine)line, lane);
                BattleUnit unit = grid.GetUnit(position);
                string prefix = cursor.Line == position.Line && cursor.Lane == lane ? "> " : "";
                string label = unit == null ? "-" : $"{UnitName(unit)} {unit.CurrentHealth} HP";
                var cell = new Rect(x, area.y + 49 + lane * rowHeight, columnWidth, rowHeight - 4);
                GUI.Box(cell, GUIContent.none, runPlate);
                if (deployment != null && GUI.Button(cell, GUIContent.none, GUIStyle.none))
                {
                    cursor = position;
                    PlaceSelectedUnit(deployment);
                }
                GUI.Label(new Rect(cell.x + 4, cell.y + 2, cell.width - 8, cell.height - 4), prefix + label, hudStyle);
            }
        }
    }

    private string RosterName(BattleUnit battleUnit)
    {
        OwnedUnit owned = gameManager.State.OwnedUnits.FirstOrDefault(unit => unit.InstanceId.ToString() == battleUnit.Id);
        return owned?.SummonCard is UnitSummonCard card
            ? $"{UnitName(battleUnit)} [{FormatRank((Rank)card.Rank)}]"
            : UnitName(battleUnit);
    }

    private void DrawTableHand(IReadOnlyList<CardInstance> hand, string title, Rect area, float labelHeight, bool showAll = false)
    {
        const float gap = 6;
        int count = hand.Count;
        if (count == 0) return;
        float height = area.height - labelHeight;
        float width = Mathf.Min(height * (320f / 448f), (area.width - (count - 1) * gap) / count);
        float x = area.center.x - (count * width + (count - 1) * gap) / 2;
        centeredStyle ??= new GUIStyle(hudStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float badgeWidth = Mathf.Min(272, area.width);
        var badge = new Rect(area.center.x - badgeWidth / 2, area.y, badgeWidth, labelHeight);
        GUI.Box(badge, GUIContent.none, runPlate);
        GUI.Label(badge, title, centeredStyle);
        foreach (CardInstance card in hand)
        {
            var rect = new Rect(x, area.y + labelHeight, width, height);
            Suit suit = blackjack.GetDealtSuit(card);
            bool revealed = showAll || card.isOpened;
            float sealElapsed = -1f;
            if (revealed && suit != card.Data.Suit)
            {
                float now = Time.unscaledTime;
                if (!sealRevealTimes.TryGetValue(card, out float revealedAt))
                {
                    sealRevealTimes[card] = revealedAt = now;
                }
                sealElapsed = now - revealedAt;
            }
            cardArt.Draw(rect, suit, card.Data.Rank, revealed, sealElapsed, centeredStyle);
            x += width + gap;
        }
    }

    internal static string FormatRank(Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        _ => ((int)rank).ToString()
    };

    private static string UnitName(BattleUnit unit) => unit?.Data.DisplayName ?? "-";
}
