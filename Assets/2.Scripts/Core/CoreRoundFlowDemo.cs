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
    private readonly PlaytestDeckView deckView = new PlaytestDeckView();
    private CardDataSO[] deckCards;
    private PlaytestRelicShop relicShop;
    private RunBlackjackBridge blackjack;
    private GridPosition cursor;
    private int unitIndex;
    private bool FinalStageWon => gameManager.LastBattleWon == true
        && !battleManager.HasStage(gameManager.State.RoundNumber + 1);
    private bool returnedFromDefeat;
    private Guid? absorptionMaterial;
    private bool viewsDirty;
    private float nextEnemyAction;
    private string battleMessage;
    private GUIStyle hudStyle;
    private GUIStyle headingStyle;
    private GUIStyle unitStatsStyle;
    private GUIStyle cardStyle;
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
        battleManager.BattleFinished -= OnBattleFinished;
        gameManager.PhaseChanged -= OnPhaseChanged;
        gameManager.UnitAbsorbed -= OnUnitAbsorbed;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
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
            case RoundPhase.Inactive when deckCards.Length >= 4 &&
                (PressedButton(StartRunButton) || keyboard?.spaceKey.wasPressedThisFrame == true):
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

        viewsDirty = true;
    }

    private void StartBlackjack()
    {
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
        if (blackjack.TrySummon())
        {
            if (battleManager.Deployment != null)
            {
                gameManager.State.RestoreStartingFormation(battleManager.Deployment);
            }
            cursor = new GridPosition(GridLine.Front, 0);
            unitIndex = 0;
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
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            battleMessage = deployment.Place(deployment.Units[unitIndex], cursor)
                ? null
                : "Choose an empty slot or move a deployed unit.";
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
        else if (gameManager.TryAbsorb(selectedId, absorptionMaterial.Value))
        {
            battleMessage = "Unit absorbed.";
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

        if (battleManager.IsEnemyTurn)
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
        if (!battleManager.PlayEnemyTurn(out EnemyAction action, out IReadOnlyList<AttackResult> hits))
        {
            return;
        }

        nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        if (action.Type == EnemyActionType.Pass)
        {
            battleMessage = $"{UnitName(acting)} passed.";
            return;
        }

        string targets = string.Join(", ", hits.Select(hit => $"{UnitName(hit.Target)} ({hit.Damage})"));
        battleMessage = $"{UnitName(acting)} {action.Type}: {targets}";
    }

    private void Attack(BattleFlow flow, BattleUnit acting, GridPosition target)
    {
        if (flow.AttackWithCurrentUnit(target, out AttackResult result))
        {
            battleMessage = $"{UnitName(acting)} hit {UnitName(result.Target)} for {result.Damage}.";
            nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        }
    }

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
        if (gameManager.LastBattleWon == false && gameManager.TryEndRun())
        {
            ClearRound();
            returnedFromDefeat = true;
        }
    }

    private void ContinueRun()
    {
        if (FinalStageWon)
        {
            if (gameManager.TryEndRun())
            {
                ClearRound();
            }
            return;
        }

        if (gameManager.TryStartNextRound(1))
        {
            ClearRound();
            StartBlackjack();
        }
    }

    private void StartRunFromLobby()
    {
        if (gameManager.TryStartRun(1, PlaytestStartingGold, deckCards))
        {
            returnedFromDefeat = false;
            ClearRound();
            relicShop.Reset();
            StartBlackjack();
        }
    }

    private static Rect StartRunButton => new Rect(23, 86, 148, 32);
    private static Rect DefeatButton => new Rect(12, Mathf.Max(107, Screen.height - 48), 148, 34);
    private static Rect DeckViewButton => new Rect(Screen.width - 142, 12, 130, 30);
    private static Rect TableColorToolbar
    {
        get
        {
            float width = Mathf.Min(248, Screen.width * 0.44f);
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
        absorptionMaterial = null;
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
        DrawRunHud();
        if (tableBackdrop != null)
        {
            int choice = GUI.Toolbar(TableColorToolbar, selectedTableColor, TableColors);
            if (choice != selectedTableColor)
                SetTableColor(choice);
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

        float width = Mathf.Min(Screen.width - 24, 620);
        if (gameManager.State == null)
        {
            DrawLobby(width);
            return;
        }

        bool showingDeck = gameManager.IsDeckViewOpen;
        if (GUI.Button(DeckViewButton, showingDeck ? "Close Deck (Esc)" : "View Deck"))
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
            deckView.Draw(hudStyle, headingStyle);
            return;
        }
        if (gameManager.IsRelicShopOpen)
        {
            relicShop.Draw();
            return;
        }

        RoundPhase phase = gameManager.CurrentPhase;
        string status = phase switch
        {
            RoundPhase.Preparation => "Blackjack  |  Ready",
            RoundPhase.Blackjack or RoundPhase.BlackjackResolved => "Blackjack",
            RoundPhase.Deployment => "Absorb & deploy",
            RoundPhase.Battle => $"Battle  |  Round {battleManager.Flow?.Round}",
            RoundPhase.Result when FinalStageWon => $"Run clear  |  Gold {gameManager.State.Gold}",
            RoundPhase.Result => gameManager.LastBattleWon == true ? $"Victory  |  Gold {gameManager.State.Gold}" : "Defeat",
            _ => "Core playtest"
        };
        GUI.Box(new Rect(12, 12, width, 83), GUIContent.none);
        float titleWidth = Mathf.Min(width - 22, TableColorToolbar.x - 31);
        GUI.Label(new Rect(23, 18, titleWidth, 28), $"{status}  |  Stage {gameManager.State.RoundNumber}", headingStyle);

        string instructions = phase switch
        {
            RoundPhase.Preparation => "Space: deal cards",
            RoundPhase.Blackjack or RoundPhase.BlackjackResolved => DrawBlackjackHud(),
            RoundPhase.Deployment => "Absorb: drag or F twice. Tab: unit. Arrows: slot. Space: place / swap. Backspace: remove. Enter: battle.",
            RoundPhase.Battle => "Arrows: slot. M: move to ally slot. A: attack enemy slot. Space: wait. Enemy turns run automatically.",
            RoundPhase.Result when FinalStageWon => "Space: return to lobby",
            RoundPhase.Result => "Space: next stage",
            _ => battleMessage
        };
        GUI.Label(new Rect(23, 50, width - 22, 42), instructions, hudStyle);

        if (gameManager.CanOpenRelicShop &&
            GUI.Button(new Rect(23, 98, 150, 30), $"Relic Shop   |   {gameManager.State.Gold} G"))
        {
            relicShop.Open();
        }

        if (phase == RoundPhase.Deployment && battleManager.Deployment != null)
        {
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
            GUI.Button(DefeatButton, "Force defeat");
        }
    }

    internal static Rect DrawOverlayPanel(float maxWidth, float maxHeight)
    {
        const float top = 52;
        float availableHeight = Screen.height - top - 12;
        float width = Mathf.Min(maxWidth, Screen.width - 24);
        float height = Mathf.Min(maxHeight, availableHeight);
        var panel = new Rect((Screen.width - width) / 2, top + (availableHeight - height) / 2, width, height);
        Color color = GUI.color;
        GUI.color = new Color(0.025f, 0.10f, 0.075f, 0.79f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = color;
        return panel;
    }

    private void DrawLobby(float width)
    {
        GUI.Box(new Rect(12, 12, width, 118), GUIContent.none);
        GUI.Label(new Rect(23, 18, width - 22, 28), "Lobby", headingStyle);
        bool ready = deckCards?.Length >= 4;
        string description = ready
            ? returnedFromDefeat ? "Defeat. Start a new run to reset units, gold, and relics." : "Start a new run when ready."
            : battleMessage;
        GUI.Label(new Rect(23, 50, width - 22, 29), description, hudStyle);
        if (ready)
        {
            GUI.Button(StartRunButton, "Start Run");
        }
    }

    private string DrawBlackjackHud()
    {
        if (blackjack == null)
        {
            return "";
        }

        bool finished = gameManager.CurrentPhase == RoundPhase.BlackjackResolved;
        float rowHeight = Mathf.Clamp((Screen.height - 145) / 2f, 42, 124);
        float top = Mathf.Max(134, (Screen.height - 2 * rowHeight) / 2f);
        string dealerTotal = blackjack.Dealer.Hands.All(card => card.isOpened) ? $" ({blackjack.Dealer.CurrentSum})" : "";
        DrawTableHand(blackjack.Dealer, $"Dealer{dealerTotal}", top, rowHeight);
        DrawTableHand(blackjack.Player, $"You ({blackjack.Player.CurrentSum})", top + rowHeight, rowHeight);
        return finished
            ? $"Blackjack: {gameManager.LastBlackjackResult}  |  Space: summon your cards"
            : blackjack.CanHit ? "H: hit   S: stand" : "S: stand";
    }

    private static bool UseCompactRoster => Screen.height < 720;

    private int RosterPageStart => unitIndex / RosterPageSize * RosterPageSize;

    private static float DeploymentHudTop => Mathf.Max(112, Screen.height - 174);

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
            GUI.color = new Color(0.07f, 0.10f, 0.14f);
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
        GUI.Box(new Rect(12, y, leftWidth, 162), GUIContent.none);
        GUI.Label(new Rect(23, y + 5, leftWidth - 20, 20),
            $"Roster  |  {deployment.DeployedUnits.Count}/{deployment.MaxUnits} deployed", hudStyle);
        int first = RosterPageStart;
        int end = Mathf.Min(first + RosterPageSize, deployment.Units.Count);
        for (int i = first; i < end; i++)
        {
            BattleUnit unit = deployment.Units[i];
            string marker = Guid.Parse(unit.Id) == absorptionMaterial ? "*" : " ";
            GUI.Label(new Rect(23, y + 28 + (i - first) * 21, leftWidth - 20, 21),
                $"{(i == unitIndex ? ">" : " ")}{marker} {RosterName(unit)}   ATK {unit.Data.Attack}   HP {unit.Data.MaxHealth}", hudStyle);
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
        DrawGrid(deployment.Grid, new Rect(18 + leftWidth, y, rightWidth, 162), "Ally slots");
        if (!string.IsNullOrEmpty(battleMessage))
        {
            GUI.Label(new Rect(23, y - 23, width, 22), battleMessage, hudStyle);
        }
    }

    private void DrawGrid(BattleGrid grid, Rect area, string title)
    {
        GUI.Box(area, GUIContent.none);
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
                GUI.Box(cell, GUIContent.none);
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

    private void DrawTableHand(Hand hand, string title, float y, float rowHeight)
    {
        const float gap = 6;
        int count = hand.CardCount;
        if (count == 0) return;
        float height = rowHeight - 30;
        float width = Mathf.Min(height * 0.77f, (Screen.width - 32 - (count - 1) * gap) / count);
        float x = (Screen.width - count * width - (count - 1) * gap) / 2;
        GUI.Label(new Rect(x, y, Screen.width - x, 24), title, headingStyle);
        cardStyle ??= new GUIStyle(hudStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        cardStyle.fontSize = Mathf.Clamp(Mathf.FloorToInt(width / 4), 10, 18);
        Color previousColor = GUI.color;
        foreach (CardInstance card in hand.Hands)
        {
            var rect = new Rect(x, y + 24, width, height);
            GUI.color = card.isOpened ? new Color(0.99f, 0.93f, 0.77f) : new Color(0.32f, 0.14f, 0.10f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
            Suit suit = blackjack.GetDealtSuit(card);
            cardStyle.normal.textColor = !card.isOpened ? Color.white :
                suit is Suit.Heart or Suit.Diamond ? new Color(0.58f, 0.07f, 0.06f) : Color.black;
            GUI.Label(rect, card.isOpened ? $"{FormatRank(card.Data.Rank)}\n{suit}" : "?", cardStyle);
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
