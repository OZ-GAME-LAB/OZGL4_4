using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CoreRoundFlowDemo : MonoBehaviour
{
    private const int UnitsPerRow = 3;
    private const int RosterPageSize = 5;
    private const float EnemyTurnDelay = 0.45f;
    private const int PlaytestStartingGold = 150;
    private const int BetStepGold = 10;
    private static readonly string[] TableColors = { "Green", "Burgundy", "Navy", "Black" };

    [SerializeField] private GameManager gameManager;
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private BlackjackManager blackjackManager;
    [SerializeField] private PreparationUnitView warriorTemplate;
    [SerializeField] private PreparationUnitView rogueTemplate;
    [SerializeField] private PreparationUnitView archerTemplate;
    [SerializeField] private PreparationUnitView mageTemplate;
    [SerializeField] private TextMesh instructionLabel;
    [SerializeField] private GameObject battleWarriorPrefab;
    [SerializeField] private GameObject battleRoguePrefab;
    [SerializeField] private GameObject battleArcherPrefab;
    [SerializeField] private GameObject battleMagePrefab;
    [SerializeField] private UnitStatusView battleHudPrefab;

    private readonly List<PreparationUnitView> unitViews = new List<PreparationUnitView>();
    private readonly List<AttackResult> attackResults = new List<AttackResult>();
    private readonly HashSet<Guid> newlySummoned = new HashSet<Guid>();
    private readonly Dictionary<CardInstance, float> sealRevealTimes = new();
    private readonly HashSet<CardInstance> selectedAces = new();
    private readonly PlaytestCardArt cardArt = new PlaytestCardArt();
    private readonly PlaytestDeckView deckView = new PlaytestDeckView();
    private readonly PlaytestLobby lobby = new PlaytestLobby();
    private CardDataSO[] deckCards;
    private PlaytestRelicShop relicShop;
    private RunBlackjackBridge blackjack;
    private RunCheckpointStore checkpointStore;
    private CoreProgressSave progress = new CoreProgressSave { version = CoreProgressSave.CurrentVersion };
    private RunState savedRun;
    private string saveStatus;
    private CoreBattlePresentation battlePresentation;
    private CoreSoundEffects sounds;
    private BattleResult? pendingBattleResult;
    private int selectedBetGold;
    private bool blackjackRightAction;
    private int aceSelectionIndex;
    private int toolbarIndex = -1;
    private Vector2Int gridCursor;
    private bool deploymentSlotFocused;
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
    private GUIStyle cellLabelStyle;
    private GUIStyle battleNameStyle;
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
        if (checkpointStore == null && Application.isPlaying)
        {
            checkpointStore = new RunCheckpointStore(Path.Combine(Application.persistentDataPath, "core-progress.json"));
        }
        if (checkpointStore != null) LoadProgress();
        if (deckCards.Length < 4)
        {
            battleMessage = "Card assets are missing. Check Resources/SOs/Cards.";
            return;
        }

        if (Application.isPlaying)
        {
            sounds = new CoreSoundEffects(gameObject);
            blackjackManager.DeckManager.OnHandChanged += OnCardPlaced;
            lobby.Confirmed += PlayMenuConfirm;
            lobby.FocusChanged += PlayMenuMove;
        }
        battleManager.BattleFinished += OnBattleFinished;
        gameManager.PhaseChanged += OnPhaseChanged;
        gameManager.UnitAbsorbed += OnUnitAbsorbed;
    }

    private void OnDestroy()
    {
        battlePresentation?.Dispose();
        blackjack?.Dispose();
        if (sounds != null && blackjackManager != null && blackjackManager.DeckManager != null)
        {
            blackjackManager.DeckManager.OnHandChanged -= OnCardPlaced;
        }
        lobby.Confirmed -= PlayMenuConfirm;
        lobby.FocusChanged -= PlayMenuMove;
        battleManager.BattleFinished -= OnBattleFinished;
        gameManager.PhaseChanged -= OnPhaseChanged;
        gameManager.UnitAbsorbed -= OnUnitAbsorbed;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (battlePresentation?.IsBusy == true)
        {
            if (gameManager.CurrentPhase == RoundPhase.Battle) ReadBattleInput(keyboard);
            return;
        }
        if (pendingBattleResult is BattleResult result)
        {
            pendingBattleResult = null;
            sounds?.Play(result == BattleResult.Victory ? CoreSound.Victory : CoreSound.Defeat);
            if (result == BattleResult.Defeat)
            {
                ReturnToLobbyAfterDefeat();
                return;
            }
        }
        if (keyboard != null)
        {
            Vector2Int direction = ReadArrowInput(keyboard);
            bool confirm = ConfirmPressed(keyboard) || keyboard.spaceKey.wasPressedThisFrame;
            bool back = keyboard.escapeKey.wasPressedThisFrame;
            if (gameManager.CurrentPhase == RoundPhase.Inactive)
            {
                ApplyLobbyAction(lobby.Navigate(direction, confirm, back, deckCards?.Length >= 4, savedRun != null));
                return;
            }
            if (gameManager.State.HasPendingAceConversion)
            {
                NavigateAceSelection(direction.x, confirm);
                return;
            }
            if (gameManager.IsDeckViewOpen)
            {
                if (back)
                {
                    gameManager.CloseDeckView();
                }
                else
                {
                    deckView.Scroll(direction.y);
                }
                return;
            }
            if (gameManager.IsRelicShopOpen)
            {
                if (relicShop.Navigate(direction, confirm, back)) PlayMenuMove();
                return;
            }
            if (ReadToolbarInput(direction, confirm, back))
            {
                return;
            }

            switch (gameManager.CurrentPhase)
            {
                case RoundPhase.Preparation:
                    ChangeBet(direction.x);
                    if (confirm) StartBlackjack();
                    return;
                case RoundPhase.Blackjack:
                    ReadBlackjackInput(keyboard, direction.x, confirm);
                    return;
                case RoundPhase.BlackjackResolved:
                    SelectBlackjackAction(direction.x, !confirm && gameManager.CanOpenRelicShop);
                    if (confirm)
                    {
                        if (blackjackRightAction && gameManager.CanOpenRelicShop) OpenRelicShop();
                        else SummonBlackjackHand();
                    }
                    return;
                case RoundPhase.Deployment:
                    ReadDeploymentInput(keyboard);
                    return;
                case RoundPhase.Result:
                    if (confirm) ContinueRun();
                    return;
            }
        }

        if (gameManager.CurrentPhase == RoundPhase.Battle && !gameManager.IsDeckViewOpen)
        {
            if (PressedButton(DefeatButton)) ForceDefeat();
            else ReadBattleInput(keyboard);
        }
    }

    private int DeckMenuIndex => TableColors.Length;
    private int ShopMenuIndex => DeckMenuIndex + 1;

    private bool ReadToolbarInput(Vector2Int direction, bool confirm, bool back)
    {
        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            toolbarIndex = -1;
            return false;
        }
        if (back)
        {
            if (toolbarIndex >= 0)
            {
                toolbarIndex = -1;
                return true;
            }
            if (gameManager.CurrentPhase == RoundPhase.Deployment &&
                (deploymentSlotFocused || absorptionMaterial.HasValue))
            {
                return false;
            }
            toolbarIndex = DeckMenuIndex;
            return true;
        }
        if (toolbarIndex < 0)
        {
            return false;
        }

        int first = tableBackdrop != null ? 0 : DeckMenuIndex;
        int last = gameManager.CanOpenRelicShop ? ShopMenuIndex : DeckMenuIndex;
        int previousIndex = toolbarIndex;
        toolbarIndex = Mathf.Clamp(toolbarIndex + direction.x, first, last);
        if (direction.y > 0 && gameManager.CanOpenRelicShop) toolbarIndex = ShopMenuIndex;
        else if (direction.y < 0 && toolbarIndex == ShopMenuIndex) toolbarIndex = DeckMenuIndex;
        if (confirm)
        {
            int action = toolbarIndex;
            toolbarIndex = -1;
            if (action == DeckMenuIndex) OpenDeckView();
            else if (action == ShopMenuIndex) OpenRelicShop();
            else SetTableColor(action);
        }
        else if (direction != Vector2Int.zero && toolbarIndex != previousIndex)
        {
            PlayMenuMove();
        }
        return true;
    }

    private void OpenDeckView()
    {
        if (gameManager.TryOpenDeckView())
        {
            deckView.Open(gameManager.State);
            PlayMenuConfirm();
        }
    }

    private void OpenRelicShop()
    {
        relicShop.Open();
        if (gameManager.IsRelicShopOpen) PlayMenuConfirm();
    }

    private void PlayMenuConfirm() => sounds?.Play(CoreSound.Confirm);

    private void PlayMenuMove() => sounds?.Play(CoreSound.Navigate);

    private void OnCardPlaced(Hand hand, CardInstance card)
    {
        if (gameManager.CurrentPhase == RoundPhase.Blackjack) sounds?.Play(CoreSound.CardPlace);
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

        if (battlePresentation != null)
        {
            bool inBattle = gameManager.CurrentPhase == RoundPhase.Battle;
            BattleUnit selected = null;
            if (inBattle && toolbarIndex < 0 && battleManager.Flow?.CurrentUnit?.Team == BattleTeam.Ally)
            {
                BattleGrid grid = gridCursor.x < BattleGrid.LineCount
                    ? battleManager.Deployment.Grid : battleManager.Enemies.Grid;
                selected = grid.GetUnit(CursorPosition);
            }
            battlePresentation.Update(BattleBoardArea(BattleTeam.Ally, true), BattleBoardArea(BattleTeam.Enemy, true),
                selected, !gameManager.IsDeckViewOpen && (inBattle || battlePresentation.IsBusy));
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
        if (blackjack.TryDeal(selectedBetGold))
        {
            battleMessage = null;
            newlySummoned.Clear();
            sealRevealTimes.Clear();
        }
        else
        {
            battleMessage = "Unable to start the hand. Check the selected bet.";
        }
    }

    private void ChangeBet(int direction)
    {
        selectedBetGold = (int)Math.Clamp((long)selectedBetGold + direction * BetStepGold, 0, blackjack.MaxBetGold);
    }

    private void SelectBlackjackAction(int horizontal, bool playMoveSound)
    {
        if (horizontal == 0) return;

        bool selectRight = horizontal > 0;
        if (playMoveSound && blackjackRightAction != selectRight) PlayMenuMove();
        blackjackRightAction = selectRight;
    }

    private void ReadBlackjackInput(Keyboard keyboard, int horizontal, bool confirm)
    {
        if (!blackjack.IsPlayerTurn) return;

        bool hitPressed = keyboard.hKey.wasPressedThisFrame;
        bool standPressed = keyboard.sKey.wasPressedThisFrame;
        SelectBlackjackAction(horizontal, blackjack.CanHit && !confirm && !hitPressed && !standPressed);
        if (!blackjack.CanHit) blackjackRightAction = true;
        if (hitPressed)
        {
            blackjack.Hit();
        }
        else if (standPressed)
        {
            blackjack.Stand();
        }
        else if (confirm)
        {
            if (blackjackRightAction) blackjack.Stand();
            else blackjack.Hit();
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
            deploymentSlotFocused = false;
            gridCursor = Vector2Int.zero;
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
        toolbarIndex = -1;
        blackjackRightAction = false;
        selectedAces.Clear();
        aceSelectionIndex = 0;
        // The live grid will change as units move and die during combat.
        if (phase == RoundPhase.Battle && battleManager.Deployment != null)
        {
            gameManager.State.RememberStartingFormation(battleManager.Deployment);
        }
        if (phase == RoundPhase.Preparation)
        {
            progress.highestStage = Math.Max(progress.highestStage, gameManager.State.RoundNumber);
            SaveProgress(gameManager.State.CaptureCheckpoint(false));
        }
        else if (phase == RoundPhase.Result)
        {
            SaveProgress(gameManager.LastBattleWon == true && !FinalStageWon
                ? gameManager.State.CaptureCheckpoint(true)
                : null);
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
            int row = UseCompactRoster ? 0 : slot / UnitsPerRow;
            float y = DeploymentPreviewTop + row * DeploymentPreviewRowHeight + DeploymentPortraitHeight / 2f;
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
            ShowPreparationModel(view, GetBattlePrefab(roster[i]), camera);
            view.gameObject.SetActive(true);
            unitViews.Add(view);
        }
    }

    private static void ShowPreparationModel(PreparationUnitView view, GameObject prefab, Camera camera)
    {
        if (prefab == null) return;

        var portrait = Instantiate(prefab, view.transform, false);
        if (!portrait.GetComponentsInChildren<SpriteRenderer>(true).Any(renderer => renderer.sprite != null))
        {
            Destroy(portrait);
            return;
        }

        float scale = DeploymentPortraitHeight * 2f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight);
        portrait.transform.localScale = Vector3.one * scale;
        portrait.transform.localPosition = Vector3.down * (scale * 0.5f);
        portrait.GetComponentInChildren<UnitMotionAnimator>(true)?.LookRight();

        Transform oldModel = view.transform.Find("Model");
        if (oldModel != null) oldModel.gameObject.SetActive(false);

        var hitbox = view.gameObject.AddComponent<BoxCollider>();
        hitbox.size = new Vector3(1.05f, 1.1f, 0.4f) * scale;
    }

    private void ReadDeploymentInput(Keyboard keyboard)
    {
        BattleDeployment deployment = battleManager.Deployment;
        if (deployment == null || deployment.Units.Count == 0)
        {
            return;
        }

        unitIndex = Mathf.Min(unitIndex, deployment.Units.Count - 1);
        Vector2Int direction = ReadArrowInput(keyboard);
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            int step = keyboard.shiftKey.isPressed ? -1 : 1;
            SelectRosterUnit((unitIndex + step + deployment.Units.Count) % deployment.Units.Count);
        }
        else if (deploymentSlotFocused)
        {
            if (gridCursor.x == 0 && direction.x < 0)
            {
                deploymentSlotFocused = false;
            }
            else
            {
                MoveGridCursor(direction, BattleGrid.LineCount);
            }
        }
        else if (direction != Vector2Int.zero)
        {
            SelectRosterUnit(Mathf.Clamp(unitIndex + direction.y, 0, deployment.Units.Count - 1));
            if (direction.x > 0)
            {
                FocusDeploymentSlots(deployment);
            }
        }

        if (keyboard.fKey.wasPressedThisFrame)
        {
            ReadAbsorptionSelection(deployment.Units[unitIndex]);
        }
        else if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (absorptionMaterial.HasValue)
            {
                absorptionMaterial = null;
                battleMessage = null;
            }
            else
            {
                deploymentSlotFocused = false;
            }
        }
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            if (deploymentSlotFocused)
            {
                ActivateDeploymentSlot(deployment);
            }
            else
            {
                FocusDeploymentSlots(deployment);
            }
        }
        else if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            RemoveDeploymentUnit(deployment);
        }
        else if (ConfirmPressed(keyboard))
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

    private void SelectRosterUnit(int index)
    {
        int previousPage = RosterPageStart;
        unitIndex = index;
        viewsDirty |= previousPage != RosterPageStart;
        deploymentSlotFocused = false;
    }

    private void FocusDeploymentSlots(BattleDeployment deployment)
    {
        deploymentSlotFocused = true;
        BattleUnit selected = deployment.Units[unitIndex];
        if (deployment.Grid.TryGetPosition(selected, out GridPosition current))
        {
            gridCursor = GridCoordinates(current, BattleTeam.Ally);
            return;
        }

        for (int line = 0; line < BattleGrid.LineCount; line++)
        {
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                var position = new GridPosition((GridLine)line, lane);
                if (deployment.CanPlace(selected, position))
                {
                    gridCursor = GridCoordinates(position, BattleTeam.Ally);
                    return;
                }
            }
        }
    }

    private void ActivateDeploymentSlot(BattleDeployment deployment)
    {
        if (unitIndex >= deployment.Units.Count)
        {
            return;
        }

        BattleUnit selected = deployment.Units[unitIndex];
        BattleUnit occupant = deployment.Grid.GetUnit(CursorPosition);
        if (selected == occupant)
        {
            return;
        }

        if (deployment.Place(selected, CursorPosition))
        {
            battleMessage = occupant == null
                ? $"{RosterName(selected)} placed."
                : $"Swapped {UnitName(selected)} and {UnitName(occupant)}.";
            return;
        }

        if (occupant != null)
        {
            for (int i = 0; i < deployment.Units.Count; i++)
            {
                if (deployment.Units[i] == occupant)
                {
                    SelectRosterUnit(i);
                    deploymentSlotFocused = true;
                    battleMessage = $"Selected {RosterName(occupant)}. Choose a slot to move it.";
                    return;
                }
            }
        }

        battleMessage = deployment.IsFull ? "Formation full. Remove a deployed unit to add another."
            : "Choose an available slot.";
    }

    private BattleUnit DeploymentRemovalTarget(BattleDeployment deployment) => deploymentSlotFocused
        ? deployment.Grid.GetUnit(CursorPosition)
        : unitIndex < deployment.Units.Count ? deployment.Units[unitIndex] : null;

    private void RemoveDeploymentUnit(BattleDeployment deployment)
    {
        BattleUnit unit = DeploymentRemovalTarget(deployment);
        if (unit != null && deployment.Remove(unit))
        {
            battleMessage = $"{RosterName(unit)} returned to the roster.";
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

        BattleFlow flow = battleManager.Flow;
        if (flow.TryGetPosition(flow.CurrentUnit, out GridPosition position))
        {
            gridCursor = GridCoordinates(position, flow.CurrentUnit.Team);
        }
        if (Application.isPlaying && tableCamera != null && battleWarriorPrefab != null && battleRoguePrefab != null
            && battleArcherPrefab != null && battleMagePrefab != null && battleHudPrefab != null)
        {
            battlePresentation?.Dispose();
            float depth = tableCamera.WorldToScreenPoint(warriorTemplate.transform.position).z;
            battlePresentation = new CoreBattlePresentation(transform, tableCamera, depth,
                battleManager.Deployment, battleManager.Enemies, GetBattlePrefab, battleHudPrefab, sounds);
        }
        battleMessage = null;
        nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
    }

    private GameObject GetBattlePrefab(BattleUnit unit) => unit.Data.UnitTypeId switch
    {
        "rogue" => battleRoguePrefab,
        "archer" => battleArcherPrefab,
        "mage" => battleMagePrefab,
        _ => battleWarriorPrefab
    };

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
            if (battlePresentation?.IsBusy != true && Time.unscaledTime >= nextEnemyAction)
            {
                PlayEnemyTurn(acting);
            }
            return;
        }

        if (keyboard == null)
        {
            return;
        }

        MoveGridCursor(ReadArrowInput(keyboard), BattleGrid.LineCount * 2);
        if (battlePresentation?.IsBusy == true) return;

        if (keyboard.mKey.wasPressedThisFrame)
        {
            gridCursor = GridCoordinates(CursorPosition, BattleTeam.Ally);
            ActivateBattleSlot(flow);
        }
        else if (keyboard.aKey.wasPressedThisFrame)
        {
            gridCursor = GridCoordinates(CursorPosition, BattleTeam.Enemy);
            ActivateBattleSlot(flow);
        }
        else if (ConfirmPressed(keyboard))
        {
            ActivateBattleSlot(flow);
        }
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            flow.EndTurn();
            nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        }
    }

    private void ActivateBattleSlot(BattleFlow flow)
    {
        BattleUnit acting = flow.CurrentUnit;
        if (flow.IsFinished || acting == null || acting.Team != BattleTeam.Ally || battlePresentation?.IsBusy == true)
        {
            return;
        }

        if (gridCursor.x < BattleGrid.LineCount)
        {
            if (flow.CanMoveCurrentUnit(CursorPosition) && flow.MoveCurrentUnit(CursorPosition))
            {
                battlePresentation?.AnimateMovement();
                battleMessage = $"{UnitName(acting)} moved.";
            }
            else
            {
                battleMessage = "Choose an adjacent ally slot. Each unit can move once per turn.";
            }
        }
        else if (flow.TryGetAttackTarget(CursorPosition, out _))
        {
            Attack(flow, acting, CursorPosition);
        }
        else
        {
            battleMessage = "Choose a highlighted enemy. Warriors and rogues attack from the front row.";
        }
    }

    private void PlayEnemyTurn(BattleUnit acting)
    {
        if (!battleManager.PlayEnemyTurn(out EnemyAction action, attackResults))
        {
            return;
        }

        nextEnemyAction = Time.unscaledTime + EnemyTurnDelay;
        if (action.HasMoved) battlePresentation?.AnimateMovement();
        if (action.Type == EnemyActionType.Pass)
        {
            battleMessage = $"{UnitName(acting)} passed.";
            return;
        }

        battlePresentation?.AnimateAction(acting, action.Type == EnemyActionType.Skill ? UnitMotion.Skill : UnitMotion.Attack,
            attackResults);
        battleMessage = $"{UnitName(acting)} {action.Type}: {FormatAttackResults()}";
    }

    private void Attack(BattleFlow flow, BattleUnit acting, GridPosition target)
    {
        if (flow.AttackWithCurrentUnit(target, attackResults))
        {
            battlePresentation?.AnimateAction(acting, UnitMotion.Attack, attackResults);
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

    private static bool ConfirmPressed(Keyboard keyboard) =>
        keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;

    private static Vector2Int ReadArrowInput(Keyboard keyboard)
    {
        int horizontal = (keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0)
            - (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0);
        int vertical = (keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0)
            - (keyboard.upArrowKey.wasPressedThisFrame ? 1 : 0);
        return new Vector2Int(horizontal, vertical);
    }

    private void MoveGridCursor(Vector2Int direction, int columns)
    {
        gridCursor = new Vector2Int(Mathf.Clamp(gridCursor.x + direction.x, 0, columns - 1),
            Mathf.Clamp(gridCursor.y + direction.y, 0, BattleGrid.LaneCount - 1));
    }

    // In screen order the two front lines face each other.
    private GridPosition CursorPosition => GridPositionAt(gridCursor);

    private static GridPosition GridPositionAt(Vector2Int coordinates)
    {
        int line = coordinates.x < BattleGrid.LineCount ? BattleGrid.LineCount - 1 - coordinates.x
            : coordinates.x - BattleGrid.LineCount;
        return new GridPosition((GridLine)line, coordinates.y);
    }

    private static Vector2Int GridCoordinates(GridPosition position, BattleTeam team)
    {
        int line = (int)position.Line;
        int column = team == BattleTeam.Ally ? BattleGrid.LineCount - 1 - line : BattleGrid.LineCount + line;
        return new Vector2Int(column, position.Lane);
    }

    private void OnBattleFinished(BattleResult result) => pendingBattleResult = result;

    private void ForceDefeat()
    {
        if (gameManager.TryCompleteBattle(gameManager.CurrentRoundId, false, 0))
        {
            sounds?.Play(CoreSound.Defeat);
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
            PlayMenuConfirm();
            ReturnToLobby($"지난 런 · {gameManager.State.RoundNumber}스테이지 클리어");
            return;
        }

        if (gameManager.TryStartNextRound(1))
        {
            PlayMenuConfirm();
            ClearRound();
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
            savedRun = null;
            lastRunStatus = null;
            ClearRound();
            relicShop.Reset();
        }
    }

    private void ApplyLobbyAction(PlaytestLobby.Action action)
    {
        if (action == PlaytestLobby.Action.StartNew) StartRunFromLobby();
        else if (action == PlaytestLobby.Action.Resume) ResumeRunFromLobby();
    }

    private void ResumeRunFromLobby()
    {
        if (savedRun != null && gameManager.TryResumeRun(savedRun, progress.checkpoint.stageWon))
        {
            savedRun = null;
            lastRunStatus = null;
            ClearRound();
            relicShop.Reset();
        }
    }

    private void LoadProgress()
    {
        if (!checkpointStore.TryLoad(out CoreProgressSave loaded)
            || (loaded != null && (loaded.version != CoreProgressSave.CurrentVersion || loaded.highestStage < 0)))
        {
            saveStatus = "저장 데이터를 읽을 수 없습니다.";
            return;
        }
        if (loaded == null) return;

        progress = loaded;
        if (progress.hasCheckpoint && (!RunState.TryRestoreCheckpoint(progress.checkpoint, deckCards, out savedRun)
            || !battleManager.HasStage(savedRun.RoundNumber)))
        {
            savedRun = null;
            saveStatus = "이어하기 데이터를 불러올 수 없습니다.";
        }
    }

    private void SaveProgress(RunCheckpoint checkpoint)
    {
        progress.hasCheckpoint = checkpoint != null;
        progress.checkpoint = checkpoint;
        if (checkpointStore != null)
        {
            saveStatus = checkpointStore.TrySave(progress) ? null : "진행 상황을 저장하지 못했습니다.";
        }
    }

    private string LobbyStatus => saveStatus ?? battleMessage ?? lastRunStatus ?? (savedRun == null
        ? null
        : $"저장된 런 · {savedRun.RoundNumber}스테이지 {(progress.checkpoint.stageWon ? "승리" : "시작")}");

    private static Rect DefeatButton => new Rect(12, Mathf.Max(107, Screen.height - 48), 148, 34);
    private GUIStyle runPlate;
    private GUIStyle runButton;
    private GUIStyle focusedRunButton;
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
        battlePresentation?.Dispose();
        battlePresentation = null;
        pendingBattleResult = null;
        battleManager.EndBattle();
        blackjack.Clear();
        selectedBetGold = 0;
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
            ApplyLobbyAction(lobby.Draw(cardArt, deckCards?.Length >= 4, savedRun != null, progress.highestStage, LobbyStatus));
            return;
        }

        DrawRunHud();
        if (tableBackdrop != null && !gameManager.State.HasPendingAceConversion
            && !gameManager.IsDeckViewOpen && !gameManager.IsRelicShopOpen)
        {
            DrawFeltButtons();
        }
    }

    private void DrawFeltButtons()
    {
        feltButton ??= new GUIStyle(runPlate) { alignment = TextAnchor.MiddleCenter, fontSize = 12, normal = { textColor = Color.white } };
        selectedFeltButton ??= new GUIStyle(feltButton)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.82f, 0.50f) }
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
            if (toolbarIndex == i)
            {
                DrawPanel(new Rect(button.x + 8, button.yMax - 5, button.width - 16, 2), new Color(1f, 0.8f, 0.37f));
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
        PlayMenuConfirm();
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
        centeredStyle ??= new GUIStyle(hudStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        runPlate ??= PlaytestMenuSkin.Panel("F_UI_Panel_A", 9);
        runButton ??= PlaytestMenuSkin.Button(null, "A", 1, 14);
        focusedRunButton ??= PlaytestMenuSkin.Button(null, "A", 3, 14, highlighted: true);
        primaryRunButton ??= PlaytestMenuSkin.Button(null, "B", 4, 14, highlighted: true);

        if (gameManager.State.HasPendingAceConversion)
        {
            DrawAceSelection();
            return;
        }

        bool showingDeck = gameManager.IsDeckViewOpen;
        bool guiEnabled = GUI.enabled;
        GUI.enabled = guiEnabled && battlePresentation?.IsBusy != true;
        bool deckClicked = GUI.Button(DeckViewButton, showingDeck ? "Deck [Esc]" : "Deck  ·  Esc menu",
            toolbarIndex == DeckMenuIndex ? focusedRunButton : runButton);
        GUI.enabled = guiEnabled;
        if (deckClicked)
        {
            if (showingDeck)
            {
                gameManager.CloseDeckView();
            }
            else
            {
                OpenDeckView();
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
            RoundPhase.BlackjackResolved when blackjack.IsDealerNaturalBlackjackWin => "Dealer Blackjack",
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
        string saveWarning = saveStatus == null ? "" : "  |  Save failed";
        GUI.Label(new Rect(title.x + 11, title.y + 5, title.width - 22, 26),
            $"{status}  |  Stage {gameManager.State.RoundNumber}{saveWarning}", runTitle);
        if (toolbarIndex >= 0)
        {
            GUI.Label(new Rect(23, 48, Mathf.Min(620, Screen.width - 46), 25),
                gameManager.CanOpenRelicShop ? "← / →: menu  |  ↓: relic shop  |  Enter: open  |  Esc: back"
                    : "← / →: menu  |  Enter: open  |  Esc: back", hudStyle);
        }

        if (phase == RoundPhase.Preparation)
        {
            DrawBettingHud();
            return;
        }

        if (phase is RoundPhase.Blackjack or RoundPhase.BlackjackResolved)
        {
            DrawBlackjackHud(phase == RoundPhase.BlackjackResolved);
            return;
        }

        string instructions = phase switch
        {
            RoundPhase.Deployment when deploymentSlotFocused =>
                "Arrows: choose a slot  |  Space: place, move or swap  |  Esc: roster\nBackspace: remove  |  Enter: start battle",
            RoundPhase.Deployment =>
                "↑ / ↓: choose a unit  |  → or Space: choose a slot  |  Enter: start battle\nF or drag one unit onto another to absorb",
            RoundPhase.Battle => "Arrows: choose a slot  |  Enter or click: move / attack  |  Space: wait",
            RoundPhase.Result => "",
            _ => battleMessage
        };
        if (toolbarIndex < 0)
        {
            GUI.Label(new Rect(23, 51, Mathf.Min(620, Screen.width - 46), 43), instructions, hudStyle);
        }

        bool playingFinalAction = phase == RoundPhase.Result
            && (battlePresentation?.IsBusy == true || pendingBattleResult.HasValue);
        if (phase == RoundPhase.Result && !playingFinalAction)
        {
            Rect button = ResultActionBounds(new Vector2(Screen.width, Screen.height));
            if (GUI.Button(button, FinalStageWon ? "Lobby [Enter]" : "Next stage [Enter]", primaryRunButton))
            {
                ContinueRun();
            }
            if (toolbarIndex < 0) PlaytestMenuSkin.DrawFocus(button);
            return;
        }

        if (phase == RoundPhase.Deployment && battleManager.Deployment != null)
        {
            DrawDeploymentActions(battleManager.Deployment);
            DrawDeploymentUnitStats();
            DrawDeploymentHud(battleManager.Deployment);
        }
        else if ((phase == RoundPhase.Battle || playingFinalAction) && battleManager.Flow != null)
        {
            var flow = battleManager.Flow;
            bool expanded = battlePresentation != null;
            Rect allyArea = BattleBoardArea(BattleTeam.Ally, expanded);
            Rect enemyArea = BattleBoardArea(BattleTeam.Enemy, expanded);
            float boardWidth = enemyArea.xMax - allyArea.x;
            GUI.Label(new Rect(allyArea.x, allyArea.y - 28, boardWidth, 25),
                $"Turn  ·  {UnitName(flow.CurrentUnit)} ({flow.CurrentUnit?.Team})", headingStyle);
            DrawGrid(battleManager.Deployment.Grid, allyArea, BattleTeam.Ally);
            DrawGrid(battleManager.Enemies.Grid, enemyArea, BattleTeam.Enemy);
            if (!string.IsNullOrEmpty(battleMessage))
            {
                GUI.Label(new Rect(allyArea.x, allyArea.yMax + 6, boardWidth, 36), battleMessage, hudStyle);
            }
            if (phase == RoundPhase.Battle) GUI.Button(DefeatButton, "Force defeat", runButton);
        }
    }

    private static Rect ResultActionBounds(Vector2 viewport)
    {
        const float height = 40f;
        float width = Mathf.Min(224f, viewport.x - 32f);
        return new Rect((viewport.x - width) / 2f, viewport.y * 0.78f - height / 2f, width, height);
    }

    private static Rect BattleBoardArea(BattleTeam team, bool expanded)
    {
        float boardWidth = Mathf.Min(expanded ? 1040f : 900f, Screen.width - 32f);
        float height = expanded ? Mathf.Clamp(Screen.height - 222f, 144f, 510f) : 222f;
        float x = (Screen.width - boardWidth) / 2f;
        if (team == BattleTeam.Enemy) x += boardWidth / 2f + 4f;
        float y = Mathf.Max(expanded ? 110f : 140f, (Screen.height - height) / 2f);
        return new Rect(x, y, boardWidth / 2f - 4f, height);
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

    private void DrawRelicShopButton(Rect button, bool focused = false)
    {
        if (gameManager.State.IsRelicShopBlocked)
        {
            RelicDataSO relic = gameManager.State.OwnedRelics.First(item => item.Effect is QuestRelicEffectSO { BlocksShop: true });
            var quest = (QuestRelicEffectSO)relic.Effect;
            GUI.Box(button, GUIContent.none, runPlate);
            GUI.Label(button, $"Shop locked · {gameManager.State.GetQuestProgress(relic)}/{quest.RequiredWins}", centeredStyle);
            return;
        }
        if (!gameManager.CanOpenRelicShop) return;

        bool selected = focused || toolbarIndex == ShopMenuIndex;
        if (GUI.Button(button, RelicShopLabel, selected ? focusedRunButton : runButton))
        {
            OpenRelicShop();
        }
    }

    private void DrawBettingHud()
    {
        const float padding = 12;
        const float stepButtonWidth = 75;
        Rect panel = DrawOverlayPanel(325, 164, runPlate);
        GUI.Label(new Rect(panel.x, panel.y + 9, panel.width, 25),
            $"Gold  ·  {gameManager.State.Gold} G", centeredStyle);

        int maxBetGold = blackjack.MaxBetGold;
        var decrease = new Rect(panel.x + padding, panel.y + 39, stepButtonWidth, 32);
        var increase = new Rect(panel.xMax - padding - stepButtonWidth, decrease.y, stepButtonWidth, decrease.height);
        int decrement = Mathf.Min(BetStepGold, selectedBetGold);
        int increment = Mathf.Min(BetStepGold, maxBetGold - selectedBetGold);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && decrement > 0;
        if (GUI.Button(decrease, $"−{(decrement > 0 ? decrement : BetStepGold)} G", runButton))
        {
            ChangeBet(-1);
        }
        GUI.enabled = enabled && increment > 0;
        if (GUI.Button(increase, $"+{(increment > 0 ? increment : BetStepGold)} G", runButton))
        {
            ChangeBet(1);
        }
        GUI.enabled = enabled;

        GUI.Label(new Rect(decrease.xMax, decrease.y, increase.x - decrease.xMax, decrease.height),
            $"Bet  ·  {selectedBetGold} G", centeredStyle);
        var deal = new Rect(panel.x + padding, panel.y + 81, panel.width - 2 * padding, 35);
        if (GUI.Button(deal, "Deal  [Enter]", primaryRunButton))
        {
            StartBlackjack();
        }

        if (toolbarIndex < 0) PlaytestMenuSkin.DrawFocus(deal);
        GUI.Label(new Rect(panel.x + padding, panel.y + 119, panel.width - 2 * padding, 35),
            battleMessage ?? "← / →  Adjust bet", centeredStyle);
    }

    private void NavigateAceSelection(int horizontal, bool confirm)
    {
        IReadOnlyList<CardInstance> candidates = blackjack.AceCandidates;
        aceSelectionIndex = Mathf.Clamp(aceSelectionIndex + horizontal, 0, candidates.Count);
        if (!confirm) return;

        if (aceSelectionIndex == candidates.Count) blackjack.TryConvertAces(selectedAces.ToArray());
        else ToggleAceSelection(candidates[aceSelectionIndex]);
    }

    private void ToggleAceSelection(CardInstance card)
    {
        if (selectedAces.Remove(card) || selectedAces.Count >= blackjack.AceSelectionCount) return;
        selectedAces.Add(card);
        if (selectedAces.Count == blackjack.AceSelectionCount) aceSelectionIndex = blackjack.AceCandidates.Count;
    }

    private void DrawAceSelection()
    {
        IReadOnlyList<CardInstance> candidates = blackjack.AceCandidates;
        int required = blackjack.AceSelectionCount;
        Rect panel = DrawOverlayPanel(580, 306, runPlate);
        GUI.Label(new Rect(panel.x + 8, panel.y + 12, panel.width - 16, 31),
            $"Turn {required} cards in your hand into Aces", centeredStyle);
        GUI.Label(new Rect(panel.x + 8, panel.y + 43, panel.width - 16, 24),
            "← / →  Choose card   ·   Enter  Select or confirm", centeredStyle);

        float cardHeight = Mathf.Max(1, panel.height - 125);
        float cardWidth = Mathf.Min(cardHeight * 320 / 448, (panel.width - 28) / Mathf.Max(1, candidates.Count));
        float x = panel.center.x - cardWidth * candidates.Count / 2;
        for (int i = 0; i < candidates.Count; i++)
        {
            CardInstance card = candidates[i];
            var slot = new Rect(x + i * cardWidth + 2, panel.y + 68, cardWidth - 4, cardHeight);
            bool selected = selectedAces.Contains(card);
            if (GUI.Button(slot, GUIContent.none, selected ? primaryRunButton : runButton))
            {
                aceSelectionIndex = i;
                ToggleAceSelection(card);
            }
            cardArt.Draw(new Rect(slot.x + 5, slot.y + 5, slot.width - 10, slot.height - 10),
                blackjack.GetDealtSuit(card), blackjack.GetDealtRank(card), true, -1, centeredStyle);
            if (selected) GUI.Label(new Rect(slot.x, slot.yMax - 25, slot.width, 23), "Selected", centeredStyle);
            if (aceSelectionIndex == i) PlaytestMenuSkin.DrawFocus(slot);
        }

        var confirm = new Rect(panel.center.x - 108, panel.yMax - 48, 216, 36);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && selectedAces.Count == required;
        bool clicked = GUI.Button(confirm, $"Convert cards  ·  {selectedAces.Count}/{required}", primaryRunButton);
        GUI.enabled = enabled;
        if (aceSelectionIndex == candidates.Count) PlaytestMenuSkin.DrawFocus(confirm);
        if (clicked) blackjack.TryConvertAces(selectedAces.ToArray());
    }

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
            var summonButton = new Rect(actions.center.x - half - 5, actions.y, half, actions.height);
            bool phaseFocused = toolbarIndex < 0;
            if (GUI.Button(summonButton, $"Summon {cards.Count}",
                phaseFocused && !blackjackRightAction ? focusedRunButton : runButton))
            {
                SummonBlackjackHand();
                return;
            }
            DrawRelicShopButton(new Rect(actions.center.x + 5, actions.y, half, actions.height),
                phaseFocused && blackjackRightAction);
            DrawBlackjackActionHint(actions);
            return;
        }

        bool enabled = GUI.enabled;
        bool isPlayerTurn = blackjack.IsPlayerTurn;
        bool standSelected = blackjackRightAction || !blackjack.CanHit;
        bool actionFocused = isPlayerTurn && toolbarIndex < 0;
        GUI.enabled = enabled && blackjack.CanHit;
        Rect controls = table.Actions;
        float buttonWidth = Mathf.Min(148, (controls.width - 10) / 2);
        var hitButton = new Rect(controls.center.x - buttonWidth - 5, controls.y, buttonWidth, controls.height);
        var standButton = new Rect(controls.center.x + 5, controls.y, buttonWidth, controls.height);
        bool hit = GUI.Button(hitButton, "Hit  [H]", actionFocused && !standSelected ? focusedRunButton : runButton);
        if (hit)
        {
            blackjackRightAction = false;
            blackjack.Hit();
        }
        GUI.enabled = enabled && isPlayerTurn;
        if (GUI.Button(standButton, "Stand  [S]", actionFocused && standSelected ? focusedRunButton : runButton))
        {
            blackjack.Stand();
        }
        GUI.enabled = enabled;
        if (isPlayerTurn) DrawBlackjackActionHint(controls);
    }

    private void DrawBlackjackActionHint(Rect controls)
    {
        GUI.Label(new Rect(controls.x, controls.yMax + 3, controls.width, 22),
            "← / →  Choose  ·  Enter  Confirm", centeredStyle);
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
    private const float DeploymentPreviewTop = 143f;
    private static float DeploymentPreviewRowHeight => Mathf.Max(80f, DeploymentHudTop - DeploymentPreviewTop - 20f)
        / (UseCompactRoster ? 1 : 2);
    private static float DeploymentPortraitHeight => Mathf.Clamp(DeploymentPreviewRowHeight * 0.4f, 28f, 74f);

    private void DrawDeploymentActions(BattleDeployment deployment)
    {
        const float gap = 7f;
        float width = Mathf.Min(Screen.width - 24f, 660f);
        bool showRemove = width >= 560f;
        float buttonWidth = (width - (showRemove ? 3 : 2) * gap) / (showRemove ? 4 : 3);
        var shop = new Rect(12, 98, buttonWidth + 18f, 30);
        var absorb = new Rect(shop.xMax + gap, 98, buttonWidth, 30);
        var start = new Rect(absorb.xMax + gap, 98, buttonWidth - (showRemove ? 8f : 18f), 30);
        DrawRelicShopButton(shop);

        string absorbAction = absorptionMaterial.HasValue ? "Absorb [F]" : "Material [F]";
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && unitIndex < deployment.Units.Count;
        if (GUI.Button(absorb, absorbAction, runButton))
        {
            ReadAbsorptionSelection(deployment.Units[unitIndex]);
        }
        GUI.enabled = enabled && battleManager.CanStartBattle;
        if (GUI.Button(start, "Start battle", runButton))
        {
            StartBattle();
        }
        if (showRemove)
        {
            GUI.enabled = enabled && deployment.Grid.TryGetPosition(DeploymentRemovalTarget(deployment), out _);
            if (GUI.Button(new Rect(start.xMax + gap, 98, buttonWidth - 10f, 30), "Remove", runButton))
            {
                RemoveDeploymentUnit(deployment);
            }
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
            padding = new RectOffset(12, 8, 6, 6)
        };
        int widthDivisor = UseCompactRoster ? RosterPageSize : UnitsPerRow + 1;
        unitStatsStyle.fontSize = Mathf.Clamp(Screen.width / (UseCompactRoster ? 76 : 69), 10, 15);
        float width = Mathf.Min(224, Screen.width / (float)widthDivisor - 12);
        float bottom = DeploymentHudTop - (string.IsNullOrEmpty(battleMessage) ? 6 : 26);
        Camera camera = Camera.main;
        foreach (PreparationUnitView view in unitViews)
        {
            if (view == null || !view.isActiveAndEnabled || view.StatsLabel == null)
            {
                continue;
            }

            Vector3 center = camera.WorldToScreenPoint(view.transform.position);
            unitStatsContent.text = view.StatsLabel.text;
            float height = unitStatsStyle.CalcHeight(unitStatsContent, width);
            float y = Screen.height - center.y + DeploymentPortraitHeight / 2f + 4f;
            y = Mathf.Min(y, bottom - height);
            float x = Mathf.Clamp(center.x - width / 2, 6, Screen.width - width - 6);
            var panel = new Rect(x, y, width, height);
            bool selected = unitIndex < battleManager.Deployment.Units.Count &&
                battleManager.Deployment.Units[unitIndex].Id == view.Unit.InstanceId.ToString();
            bool material = absorptionMaterial == view.Unit.InstanceId;
            GUI.Box(panel, GUIContent.none, runPlate);
            if (selected || material)
            {
                Color accent = material ? new Color(0.78f, 0.5f, 0.94f) : new Color(0.96f, 0.75f, 0.37f);
                DrawPanel(new Rect(panel.x + 6, panel.y + 7, 2, panel.height - 14), accent);
            }
            GUI.Label(panel, unitStatsContent, unitStatsStyle);
        }
    }

    private void DrawDeploymentHud(BattleDeployment deployment)
    {
        float y = DeploymentHudTop;
        float width = Mathf.Min(Screen.width - 24, 780);
        float rightWidth = width * 0.53f;
        float leftWidth = width - rightWidth - 6;
        float x = (Screen.width - width) / 2f;
        var rosterPanel = new Rect(x, y, leftWidth, 162);
        GUI.Box(rosterPanel, GUIContent.none, runPlate);
        GUI.Label(new Rect(x + 9, y + 4, leftWidth - 18, 23),
            $"Roster  ·  {deployment.DeployedUnits.Count}/{deployment.MaxUnits} deployed", hudStyle);
        int first = RosterPageStart;
        int end = Mathf.Min(first + RosterPageSize, deployment.Units.Count);
        for (int i = first; i < end; i++)
        {
            BattleUnit unit = deployment.Units[i];
            Guid id = Guid.Parse(unit.Id);
            string marker = id == absorptionMaterial ? "Material"
                : deployment.Grid.TryGetPosition(unit, out GridPosition position) ? $"{position.Line} {position.Lane + 1}"
                : newlySummoned.Contains(id) ? "New" : "";
            var row = new Rect(x + 7, y + 28 + (i - first) * 21, leftWidth - 14, 20);
            if (i == unitIndex)
            {
                DrawPanel(row, deploymentSlotFocused ? new Color(0.16f, 0.23f, 0.22f) : new Color(0.34f, 0.26f, 0.15f));
            }
            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                SelectRosterUnit(i);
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
            GUI.Label(new Rect(x + 11, y + 135, leftWidth - 82, 21),
                $"{first + 1}-{end} of {deployment.Units.Count}", hudStyle);
            bool enabled = GUI.enabled;
            float buttonX = x + leftWidth - 61;
            GUI.enabled = enabled && first > 0;
            bool previousPage = GUI.Button(new Rect(buttonX, y + 134, 24, 22), "<");
            GUI.enabled = enabled && end < deployment.Units.Count;
            bool nextPage = GUI.Button(new Rect(buttonX + 29, y + 134, 24, 22), ">");
            GUI.enabled = enabled;
            if (previousPage || nextPage)
            {
                SelectRosterUnit(previousPage ? first - RosterPageSize : end);
            }
        }
        DrawGrid(deployment.Grid, new Rect(x + leftWidth + 6, y, rightWidth, 162), BattleTeam.Ally, deployment);
        if (!string.IsNullOrEmpty(battleMessage))
        {
            GUI.Label(new Rect(x + 9, y - 23, width, 22), battleMessage, hudStyle);
        }
    }

    private void DrawGrid(BattleGrid grid, Rect area, BattleTeam team, BattleDeployment deployment = null)
    {
        cellLabelStyle ??= new GUIStyle(hudStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        BattleFlow flow = battleManager.Flow;
        BattleUnit selected = deployment == null ? flow?.CurrentUnit
            : unitIndex < deployment.Units.Count ? deployment.Units[unitIndex] : null;
        bool playerTurn = flow?.CurrentUnit?.Team == BattleTeam.Ally && !flow.IsFinished;
        bool worldUnits = deployment == null && battlePresentation != null;
        string title = deployment != null ? "Formation" : team == BattleTeam.Ally ? "Allies" : "Enemies";
        if (!worldUnits) GUI.Box(area, GUIContent.none, runPlate);
        GUI.Label(new Rect(area.x + 8, area.y + 4, area.width - 16, 23), title, headingStyle);
        int firstColumn = team == BattleTeam.Ally ? 0 : BattleGrid.LineCount;
        for (int column = 0; column < BattleGrid.LineCount; column++)
        {
            Rect firstCell = CoreBattlePresentation.CellBounds(area, column, 0);
            int screenColumn = firstColumn + column;
            GridLine line = GridPositionAt(new Vector2Int(screenColumn, 0)).Line;
            GUI.Label(new Rect(firstCell.x + 4, area.y + 27, firstCell.width - 8, 22), line.ToString(), hudStyle);
            for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
            {
                var coordinates = new Vector2Int(screenColumn, lane);
                var position = new GridPosition(line, lane);
                BattleUnit unit = grid.GetUnit(position);
                bool focused = toolbarIndex < 0 && gridCursor == coordinates
                    && (deployment != null ? deploymentSlotFocused : playerTurn);
                bool marked = unit != null && unit == selected;
                bool available = deployment != null ? selected != null && !marked && deployment.CanPlace(selected, position)
                    : playerTurn && (team == BattleTeam.Ally ? flow.CanMoveCurrentUnit(position) : flow.TryGetAttackTarget(position, out _));
                Rect cell = CoreBattlePresentation.CellBounds(area, column, lane);
                DrawGridCell(cell, team, unit, focused, marked, available, worldUnits);
                if ((deployment != null || playerTurn) && GUI.Button(cell, GUIContent.none, GUIStyle.none))
                {
                    gridCursor = coordinates;
                    if (deployment != null)
                    {
                        deploymentSlotFocused = true;
                        ActivateDeploymentSlot(deployment);
                    }
                    else
                    {
                        ActivateBattleSlot(flow);
                    }
                }
            }
        }
    }

    private void DrawGridCell(Rect cell, BattleTeam team, BattleUnit unit, bool focused, bool marked, bool available,
        bool worldUnits)
    {
        Color frame = focused ? new Color(1f, 0.80f, 0.37f)
            : marked ? new Color(0.48f, 0.81f, 0.73f)
            : new Color(0.42f, 0.35f, 0.28f);
        Color fill = available
            ? team == BattleTeam.Ally ? new Color(0.13f, 0.31f, 0.28f) : new Color(0.39f, 0.19f, 0.19f)
            : new Color(0.15f, 0.12f, 0.17f);
        float border = focused ? 2f : 1f;
        if (worldUnits)
        {
            fill.a = available ? 0.26f : 0.14f;
            DrawPanel(cell, fill);
            DrawPanel(new Rect(cell.x, cell.y, cell.width, border), frame);
            DrawPanel(new Rect(cell.x, cell.yMax - border, cell.width, border), frame);
            DrawPanel(new Rect(cell.x, cell.y, border, cell.height), frame);
            DrawPanel(new Rect(cell.xMax - border, cell.y, border, cell.height), frame);
            if (unit != null || focused)
            {
                battleNameStyle ??= new GUIStyle(cellLabelStyle) { alignment = TextAnchor.MiddleCenter };
                var name = new Rect(cell.x + border, cell.yMax - 20f, cell.width - 2f * border, 20f - border);
                DrawPanel(name, new Color(0.09f, 0.07f, 0.10f, 0.84f));
                GUI.Label(name, unit == null ? "Empty" : UnitName(unit), battleNameStyle);
            }
            return;
        }

        if (focused)
        {
            fill = new Color(0.36f, 0.27f, 0.15f);
            frame = new Color(0.80f, 0.62f, 0.36f);
        }
        else if (available)
        {
            fill = new Color(0.10f, 0.22f, 0.20f);
        }
        DrawPanel(cell, frame);
        DrawPanel(new Rect(cell.x + border, cell.y + border, cell.width - 2 * border, cell.height - 2 * border), fill);

        string label = unit == null ? "Empty" : $"{UnitName(unit)}  {unit.CurrentHealth} HP";
        if (focused)
        {
            label = "› " + label;
        }
        GUI.Label(new Rect(cell.x + 7, cell.y, cell.width - 14, cell.height), label, cellLabelStyle);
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
            cardArt.Draw(rect, suit, blackjack.GetDealtRank(card), revealed, sealElapsed, centeredStyle);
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
