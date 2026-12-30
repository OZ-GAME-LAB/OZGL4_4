using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public sealed class CoreRoundFlowDemo : MonoBehaviour
{
    private const int RosterPageSize = 5;
    private const float EnemyTurnDelay = 0.45f;
    private const int PlaytestStartingGold = 150;
    private const int BetStepGold = 10;
    private const float CombatStatsTooltipMaxWidth = 266f;
    private const int TableMenuIndex = 0;
    private const int DeckMenuIndex = 1;
    private const int ShopMenuIndex = 2;
    private const float RunHeaderMargin = 12f;
    private const float RunHeaderHeight = 43f;
    private const float RunHeaderControlTop = 6f;
    private const float RunHeaderControlHeight = 30f;
    private const float RunHeaderGap = 8f;
    private const float CardDealDuration = 0.2f;
    private const float CardFlipDuration = 0.2f;
    private static readonly string[] TableColors = { "Green", "Burgundy", "Navy", "Black" };
    private static readonly Color[] TableSwatches =
    {
        new Color32(36, 109, 70, 255), new Color32(115, 46, 57, 255),
        new Color32(48, 68, 111, 255), new Color32(46, 43, 48, 255)
    };
    private static readonly Color BattlePanel = new Color(0.095f, 0.098f, 0.125f);
    private static readonly Color BattlePanelEdge = new Color(0.25f, 0.29f, 0.37f);
    private static readonly Color BattleAccent = new Color(1f, 0.84f, 0.31f);
    private static readonly Color RunHeaderFill = new Color32(36, 24, 26, 248);
    private static readonly Color RunRelicShelfFill = new Color32(26, 19, 22, 242);
    private static readonly Color RunHeaderEdge = new Color32(142, 103, 62, 255);
    private static readonly Color RunHeaderGold = new Color32(245, 200, 112, 255);
    private static readonly Color RunHeaderMuted = new Color32(204, 181, 159, 255);
    private static readonly Color TableSurround = new Color32(22, 14, 15, 255);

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
    [SerializeField] private BattleFieldView battleFieldView;
    [SerializeField] private BattleHud battleControlsHud;
    [SerializeField] private DeploymentFieldView deploymentFieldView;
    [SerializeField] private UnitStatHud battleUnitStatHud;
    [SerializeField] private RectTransform battleStageBanner;
    [SerializeField] private RectTransform battleTurnOrder;
    [SerializeField] private RectTransform battleTurnSlots;

    private readonly List<PreparationUnitView> unitViews = new List<PreparationUnitView>();
    private readonly List<AttackResult> attackResults = new List<AttackResult>();
    private readonly List<SpriteRenderer> hoverSprites = new();
    private readonly HashSet<Guid> newlySummoned = new HashSet<Guid>();
    private readonly Dictionary<CardInstance, float> sealRevealTimes = new();
    private readonly Dictionary<CardInstance, float> cardDealTimes = new();
    private readonly Dictionary<CardInstance, float> cardFlipTimes = new();
    private readonly HashSet<CardInstance> selectedAces = new();
    private readonly PlaytestCardArt cardArt = new PlaytestCardArt();
    private readonly PlaytestDeckView deckView = new PlaytestDeckView();
    private readonly PlaytestOwnedRelicBar ownedRelicBar = new PlaytestOwnedRelicBar();
    private readonly PlaytestLobby lobby = new PlaytestLobby();
    private readonly PlaytestRunResult runResultView = new PlaytestRunResult();
    private readonly PlaytestTutorial tutorial = new PlaytestTutorial();
    private CardDataSO[] deckCards;
    private PlaytestRelicShop relicShop;
    private RunBlackjackBridge blackjack;
    private RunCheckpointStore checkpointStore;
    private CoreProgressSave progress = new CoreProgressSave { version = CoreProgressSave.CurrentVersion };
    private RunState savedRun;
    private RunSummary activeRunResult;
    private string saveStatus;
    private CoreBattlePresentation battlePresentation;
    private CoreDeploymentBoard deploymentBoard;
    private BattleFlow battleSoundFlow;
    private CoreSoundEffects sounds;
    private BattleResult? pendingBattleResult;
    private int selectedBetGold;
    private bool blackjackRightAction;
    private int aceSelectionIndex;
    private int toolbarIndex = -1;
    private bool tableColorsOpen;
    private int tableColorFocus;
    private Vector2Int gridCursor;
    private bool deploymentSlotFocused;
    private int unitIndex;
    private bool FinalStageWon => gameManager.LastBattleWon == true
        && !battleManager.HasStage(gameManager.State.RoundNumber + 1);
    private bool RunFinished => gameManager.LastBattleWon == false || FinalStageWon;
    private bool TutorialActive => progress.tutorialStatus == FirstRunTutorialStatus.Active
        && gameManager.State is { RoundNumber: 1 };
    private bool RequiresTutorialShop => TutorialActive && gameManager.CurrentPhase == RoundPhase.BlackjackResolved
        && gameManager.CanOpenRelicShop;
    private bool HasBattleHud => battleFieldView != null && battleControlsHud != null
        && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
    private bool HasDeploymentHud => HasBattleHud && deploymentFieldView != null && deploymentBoard != null;
    private bool IsBattleBusy => HasBattleHud ? battleFieldView.IsBusy : battlePresentation?.IsBusy == true;
    private bool IsBattlefieldPhase => HasBattleHud
        && gameManager.CurrentPhase is RoundPhase.Deployment or RoundPhase.Battle or RoundPhase.Result;
    private Guid? absorptionMaterial;
    private Guid? absorptionRecipient;
    private bool viewsDirty;
    private float nextEnemyAction;
    private string battleMessage;
    private GUIStyle hudStyle;
    private GUIStyle headingStyle;
    private GUIStyle cellLabelStyle;
    private GUIStyle battleNameStyle;
    private GUIStyle battleButtonStyle;
    private GUIStyle unitStatsStyle;
    private GUIStyle combatStatsTooltipStyle;
    private GUIStyle centeredStyle;
    private GUIStyle summonStatStyle;
    private Camera tableCamera;
    private Canvas battleHudCanvas;
    private Vector3 tableCameraPosition;
    private float tableCameraSize;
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
            tableCameraPosition = tableCamera.transform.position;
            tableCameraSize = tableCamera.orthographicSize;
            tableCamera.clearFlags = CameraClearFlags.SolidColor;
            tableCamera.backgroundColor = TableSurround;
            var table = new GameObject("Playtest table");
            table.transform.SetParent(tableCamera.transform, false);
            table.transform.localPosition = Vector3.forward * (tableCamera.farClipPlane * 0.9f);
            tableBackdrop = table.AddComponent<SpriteRenderer>();
            SetTableColor(0);
            tableBackdrop.sortingOrder = short.MinValue;

            if (HasBattleHud)
            {
                battleHudCanvas = battleControlsHud.GetComponent<Canvas>();
                BattleGridView[] grids = battleFieldView.GetComponentsInChildren<BattleGridView>(true);
                BattleGridView allies = Array.Find(grids, grid => grid.Team == BattleTeam.Ally);
                BattleGridView enemies = Array.Find(grids, grid => grid.Team == BattleTeam.Enemy);
                if (allies != null && enemies != null)
                    deploymentBoard = new CoreDeploymentBoard(battleManager, allies, enemies, battleHudPrefab);
            }
        }

        deckCards = Resources.LoadAll<CardDataSO>("SOs/Cards")
            .OrderBy(card => card.Suit).ThenBy(card => card.Rank).ToArray();
        cardArt.Load(deckCards);
        relicShop = new PlaytestRelicShop(gameManager, () => TableFeltBounds);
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
            blackjackManager.DeckManager.OnHandRevealed += OnCardRevealed;
            lobby.Confirmed += PlayMenuConfirm;
            lobby.FocusChanged += PlayMenuMove;
        }
        battleManager.BattleStarted += OnBattleStarted;
        battleManager.BattleFinished += OnBattleFinished;
        gameManager.PhaseChanged += OnPhaseChanged;
        gameManager.UnitAbsorbed += OnUnitAbsorbed;
    }

    private void OnDestroy()
    {
        BindBattleSounds(null);
        deploymentBoard?.Clear();
        battlePresentation?.Dispose();
        blackjack?.Dispose();
        if (sounds != null && blackjackManager != null && blackjackManager.DeckManager != null)
        {
            blackjackManager.DeckManager.OnHandChanged -= OnCardPlaced;
            blackjackManager.DeckManager.OnHandRevealed -= OnCardRevealed;
        }
        lobby.Confirmed -= PlayMenuConfirm;
        lobby.FocusChanged -= PlayMenuMove;
        battleManager.BattleStarted -= OnBattleStarted;
        battleManager.BattleFinished -= OnBattleFinished;
        gameManager.PhaseChanged -= OnPhaseChanged;
        gameManager.UnitAbsorbed -= OnUnitAbsorbed;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (tutorial.IsPromptOpen)
        {
            if (keyboard != null)
            {
                ApplyTutorialChoice(tutorial.NavigatePrompt(ReadArrowInput(keyboard),
                    ConfirmPressed(keyboard) || keyboard.spaceKey.wasPressedThisFrame, keyboard.escapeKey.wasPressedThisFrame));
            }
            return;
        }
        if (activeRunResult != null)
        {
            if (keyboard != null)
            {
                if (ConfirmPressed(keyboard) || keyboard.spaceKey.wasPressedThisFrame) CloseRunResult();
                else runResultView.ScrollRelics(ReadArrowInput(keyboard).y);
            }
            return;
        }
        if (IsBattleBusy)
        {
            if (!HasBattleHud && gameManager.CurrentPhase == RoundPhase.Battle) ReadBattleInput(keyboard);
            return;
        }
        if (pendingBattleResult is BattleResult result)
        {
            pendingBattleResult = null;
            sounds?.Play(result == BattleResult.Victory ? CoreSound.Victory : CoreSound.Defeat);
        }
        if (gameManager.CurrentPhase == RoundPhase.Result && RunFinished)
        {
            activeRunResult = progress.lastRun;
            return;
        }
        if (ReadDeploymentBoardClick()) return;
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
                NavigateRelicShop(direction, confirm, back);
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
                        if (RequiresTutorialShop || (blackjackRightAction && gameManager.CanOpenRelicShop)) OpenRelicShop();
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

        if (!HasBattleHud && gameManager.CurrentPhase == RoundPhase.Battle && !gameManager.IsDeckViewOpen)
        {
            if (PressedButton(DefeatButton)) ForceDefeat();
            else ReadBattleInput(keyboard);
        }
    }

    private bool CanChooseTableColor => tableBackdrop != null && !IsBattlefieldPhase
        && !gameManager.IsDeckViewOpen && !gameManager.IsRelicShopOpen && !gameManager.State.HasPendingAceConversion;

    private bool ReadToolbarInput(Vector2Int direction, bool confirm, bool back)
    {
        if (tableColorsOpen)
        {
            if (back)
            {
                tableColorsOpen = false;
                toolbarIndex = TableMenuIndex;
            }
            else if (confirm)
            {
                ChooseTableColor(tableColorFocus);
            }
            else if (direction.y != 0)
            {
                int previous = tableColorFocus;
                tableColorFocus = Mathf.Clamp(previous + direction.y, 0, TableColors.Length - 1);
                if (tableColorFocus != previous) PlayMenuMove();
            }
            return true;
        }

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

        int first = CanChooseTableColor ? TableMenuIndex : DeckMenuIndex;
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
            else ToggleTableColors();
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
            UpdateBattlefield();
            PlayMenuConfirm();
        }
    }

    private void OpenRelicShop()
    {
        relicShop.Open();
        if (gameManager.IsRelicShopOpen)
        {
            UpdateBattlefield();
            PlayMenuConfirm();
        }
    }

    private void NavigateRelicShop(Vector2Int direction, bool confirm, bool back)
    {
        if (relicShop.Navigate(direction, confirm, back)) PlayMenuMove();
        FinishTutorialIfShopClosed();
    }

    private void FinishTutorialIfShopClosed()
    {
        if (!TutorialActive || gameManager.IsRelicShopOpen) return;

        progress.tutorialStatus = FirstRunTutorialStatus.Finished;
        SaveProgress(progress.checkpoint);
    }

    private void PlayMenuConfirm() => sounds?.Play(CoreSound.Confirm);

    private void PlayMenuMove() => sounds?.Play(CoreSound.Navigate);

    private void OnCardPlaced(Hand hand, CardInstance card)
    {
        if (gameManager.CurrentPhase != RoundPhase.Blackjack) return;
        cardDealTimes[card] = Time.unscaledTime;
        sounds?.Play(CoreSound.CardPlace);
    }

    private void OnCardRevealed(Hand hand, CardInstance card) => cardFlipTimes[card] = Time.unscaledTime;

    private void LateUpdate()
    {
        UpdateBattlefield();
        if (tableBackdrop != null && tableBackdrop.sprite != null)
        {
            Rect image = TableImageBounds;
            float worldPerPixel = 2f * tableCamera.orthographicSize / Mathf.Max(1, Screen.height);
            Bounds spriteBounds = tableBackdrop.sprite.bounds;
            float scale = image.height * worldPerPixel / spriteBounds.size.y;
            Transform backdrop = tableBackdrop.transform;
            Vector3 position = backdrop.localPosition;
            position.x = (image.center.x - Screen.width * 0.5f) * worldPerPixel - spriteBounds.center.x * scale;
            position.y = (Screen.height * 0.5f - image.center.y) * worldPerPixel - spriteBounds.center.y * scale;
            backdrop.localPosition = position;
            backdrop.localScale = new Vector3(scale, scale, 1f);
        }

        var screenSize = new Vector2Int(Screen.width, Screen.height);
        if (!HasDeploymentHud && gameManager.CurrentPhase == RoundPhase.Deployment && battleManager.Deployment != null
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
        tableColorsOpen = false;
        blackjackRightAction = false;
        selectedAces.Clear();
        aceSelectionIndex = 0;
        if (phase == RoundPhase.Blackjack)
        {
            cardDealTimes.Clear();
            cardFlipTimes.Clear();
            sealRevealTimes.Clear();
        }
        if (phase == RoundPhase.Deployment)
        {
            FinishTutorialIfShopClosed();
            if (gameManager.LastBlackjackResult == GameManager.BlackjackResult.Win) gameManager.State.CountBlackjackWin();
        }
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
            if (RunFinished)
            {
                gameManager.CloseDeckView();
                progress.lastRun = gameManager.State.CaptureSummary(gameManager.LastBattleWon == true);
                SaveProgress(null);
            }
            else
            {
                SaveProgress(gameManager.State.CaptureCheckpoint(true));
            }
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
            Rect card = DeploymentRosterCard(slot);
            float y = card.y - DeploymentPortraitHeight * 0.55f;
            Vector3 position = camera.ScreenToWorldPoint(new Vector3(card.center.x, Screen.height - y, depth));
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

    private void ShowPreparationModel(PreparationUnitView view, GameObject prefab, Camera camera)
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

    private bool ReadDeploymentBoardClick()
    {
        BattleDeployment deployment = battleManager.Deployment;
        Mouse mouse = Mouse.current;
        if (HasDeploymentHud || deploymentBoard == null || deployment == null || !gameManager.CanAbsorbUnits
            || mouse?.leftButton.wasPressedThisFrame != true)
        {
            return false;
        }

        Vector2 point = mouse.position.ReadValue();
        if (!DeploymentFieldArea.Contains(new Vector2(point.x, Screen.height - point.y))
            || !deploymentBoard.TryGetAllyCell(tableCamera.ScreenToWorldPoint(point), out GridPosition cell))
        {
            return false;
        }

        toolbarIndex = -1;
        gridCursor = GridCoordinates(cell, BattleTeam.Ally);
        deploymentSlotFocused = true;
        ActivateDeploymentSlot(deployment);
        return true;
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
        }
    }

    private void OnBattleStarted()
    {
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
        if (HasBattleHud)
        {
            UpdateBattlefield();
            BindBattleSounds(flow);
        }
        else if (Application.isPlaying && tableCamera != null && battleWarriorPrefab != null && battleRoguePrefab != null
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

    private void UpdateBattlefield()
    {
        if (!HasBattleHud || tableBackdrop == null || tableCamera == null) return;

        BattleDeployment deployment = battleManager.Deployment;
        bool inDeployment = deploymentBoard != null && gameManager.CurrentPhase == RoundPhase.Deployment
            && deployment != null && battleManager.Enemies != null;
        bool showDeployment = inDeployment && !gameManager.IsDeckViewOpen && !gameManager.IsRelicShopOpen;
        bool showCombat = activeRunResult == null && !gameManager.IsDeckViewOpen && battleManager.Flow != null
            && gameManager.CurrentPhase is RoundPhase.Battle or RoundPhase.Result;

        if (!showDeployment) deploymentBoard?.Clear();
        bool showField = showDeployment || showCombat;
        if (battleFieldView.gameObject.activeSelf != showField) battleFieldView.gameObject.SetActive(showField);
        bool showHud = showCombat || (showDeployment && HasDeploymentHud);
        if (battleControlsHud.gameObject.activeSelf != showHud) battleControlsHud.gameObject.SetActive(showHud);
        if (showHud) FitBattleHudBelowRelics();
        if (showDeployment && !HasDeploymentHud)
        {
            BattleUnit selected = unitIndex < deployment.Units.Count ? deployment.Units[unitIndex] : null;
            deploymentBoard.Show(deployment, selected, deploymentSlotFocused && toolbarIndex < 0 ? CursorPosition : null);
        }

        FrameBattlefield(inDeployment);
    }

    private void FitBattleHudBelowRelics()
    {
        if (battleHudCanvas == null || battleStageBanner == null || battleTurnOrder == null) return;
        float topInset = (PlaytestOwnedRelicBar.Bottom + RunHeaderGap) / battleHudCanvas.scaleFactor;
        battleStageBanner.anchoredPosition = new Vector2(battleStageBanner.anchoredPosition.x, -topInset);
        battleTurnOrder.offsetMax = new Vector2(battleTurnOrder.offsetMax.x, -topInset);
    }

    private float BattleHudContentTop(bool deployment)
    {
        if (battleHudCanvas == null || battleStageBanner == null) return 0f;
        float hudHeight = battleStageBanner.rect.height;
        if (!deployment && battleTurnSlots != null)
            hudHeight = Mathf.Max(hudHeight, battleTurnSlots.rect.height / 2f - battleTurnSlots.anchoredPosition.y);
        return PlaytestOwnedRelicBar.Bottom + RunHeaderGap + hudHeight * battleHudCanvas.scaleFactor + 6f;
    }

    private void FrameBattlefield(bool inDeployment)
    {
        if (!IsBattlefieldPhase)
        {
            tableCamera.orthographicSize = tableCameraSize;
            tableCamera.transform.position = tableCameraPosition;
            return;
        }

        Rect area = inDeployment ? DeploymentFieldArea : CombatFieldArea;
        float width = Mathf.Max(1, area.width);
        float height = Mathf.Max(1, area.height);
        Bounds bounds = deploymentBoard?.Bounds ?? new Bounds(Vector3.zero, new Vector3(8f, 5f));
        if (inDeployment && HasDeploymentHud) bounds.Encapsulate(new Vector3(-4.7f, -3.35f));
        Vector3 boardSize = bounds.size;
        float fit = Mathf.Min(width / boardSize.x, height / boardSize.y);
        // Keep the Battle scene's framing where the felt has room for it.
        float size = Mathf.Max(3.5f, Screen.height / (2f * fit));
        float worldPerPixel = 2f * size / Mathf.Max(1, Screen.height);
        Vector3 center = bounds.center;
        tableCamera.orthographicSize = size;
        tableCamera.transform.position = new Vector3(center.x + (Screen.width * 0.5f - area.center.x) * worldPerPixel,
            center.y + (area.center.y - Screen.height * 0.5f) * worldPerPixel, tableCameraPosition.z);
    }

    private void BindBattleSounds(BattleFlow flow)
    {
        if (battleSoundFlow != null)
        {
            battleSoundFlow.Attacked -= PlayBattleAttackSounds;
            battleSoundFlow.SkillUsed -= PlayBattleSkillSounds;
        }

        battleSoundFlow = flow;
        if (flow != null && sounds != null)
        {
            flow.Attacked += PlayBattleAttackSounds;
            flow.SkillUsed += PlayBattleSkillSounds;
        }
    }

    private void PlayBattleAttackSounds(BattleUnit actor, IReadOnlyList<AttackResult> results)
    {
        sounds.Play(CoreSound.Attack);
        PlayBattleImpact(results);
    }

    private void PlayBattleSkillSounds(BattleUnit actor, BattleSkill skill, IReadOnlyList<AttackResult> results)
    {
        if (PlayBattleImpact(results)) sounds.Play(CoreSound.Attack);
    }

    private bool PlayBattleImpact(IReadOnlyList<AttackResult> results)
    {
        if (!results.Any(hit => hit.Kind is AttackResultKind.Damage or AttackResultKind.Counter)) return false;

        StartCoroutine(PlayBattleImpactAfter(battleSoundFlow));
        return true;
    }

    private IEnumerator PlayBattleImpactAfter(BattleFlow flow)
    {
        yield return new WaitForSecondsRealtime(0.16f);
        if (battleSoundFlow == flow) sounds.Play(CoreSound.Impact);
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
        }
    }

    private void CloseRunResult()
    {
        if (activeRunResult == null) return;

        PlayMenuConfirm();
        ReturnToLobby();
    }

    private void ContinueRun()
    {
        if (!RunFinished && gameManager.TryStartNextRound(1))
        {
            PlayMenuConfirm();
            ClearRound();
        }
    }

    private void ReturnToLobby()
    {
        if (gameManager.TryEndRun())
        {
            ClearRound();
        }
    }

    private void StartRunFromLobby() => StartNewRun(FirstRunTutorialStatus.Finished);

    private void StartNewRun(FirstRunTutorialStatus tutorialStatus)
    {
        FirstRunTutorialStatus previous = progress.tutorialStatus;
        // Entering Preparation saves immediately, including this choice.
        progress.tutorialStatus = tutorialStatus;
        if (gameManager.TryStartRun(1, PlaytestStartingGold, deckCards))
        {
            savedRun = null;
            ClearRound();
            relicShop.Reset();
        }
        else
        {
            progress.tutorialStatus = previous;
        }
    }

    private void ApplyLobbyAction(PlaytestLobby.Action action)
    {
        if (action == PlaytestLobby.Action.StartNew)
        {
            if (progress.tutorialStatus == FirstRunTutorialStatus.NotOffered) tutorial.OpenPrompt();
            else StartRunFromLobby();
        }
        else if (action == PlaytestLobby.Action.Resume) ResumeRunFromLobby();
    }

    private void ApplyTutorialChoice(PlaytestTutorial.Choice choice)
    {
        if (choice == PlaytestTutorial.Choice.None) return;

        tutorial.ClosePrompt();
        if (choice == PlaytestTutorial.Choice.Cancel) return;

        PlayMenuConfirm();
        if (choice == PlaytestTutorial.Choice.Start) StartNewRun(FirstRunTutorialStatus.Active);
        else StartRunFromLobby();
    }

    private void ResumeRunFromLobby()
    {
        if (savedRun != null && gameManager.TryResumeRun(savedRun, progress.checkpoint.stageWon))
        {
            savedRun = null;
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

    private string LobbyStatus => saveStatus ?? battleMessage ?? (savedRun == null
        ? null
        : $"저장된 런 · {savedRun.RoundNumber}스테이지 {(progress.checkpoint.stageWon ? "승리" : "시작")}");

    private static Rect DefeatButton => new Rect(12, Mathf.Max(107, Screen.height - 48), 148, 34);
    private GUIStyle runPlate;
    private GUIStyle runButton;
    private GUIStyle focusedRunButton;
    private GUIStyle primaryRunButton;
    private GUIStyle runTitle;
    private GUIStyle runStatus;
    private GUIStyle runGoldCaption;
    private GUIStyle runGoldAmount;
    private GUIStyle runHeaderAction;
    private GUIStyle tableOptionLabel;
    private GUIStyle compactFormationLabel;
    private static bool CompactRunHeader => Screen.width < 480;
    private static Rect DeckViewButton
    {
        get
        {
            float width = CompactRunHeader ? 68f : 102f;
            return new Rect(Screen.width - RunHeaderMargin - width, RunHeaderControlTop, width, RunHeaderControlHeight);
        }
    }
    private static Rect TableColorButton
    {
        get
        {
            float width = CompactRunHeader ? 62f : 90f;
            return new Rect(DeckViewButton.x - RunHeaderGap - width, RunHeaderControlTop, width, RunHeaderControlHeight);
        }
    }
    private static Rect TableColorMenu => new Rect(TableColorButton.xMax - 148f, TableColorButton.yMax + 5f, 148f, 120f);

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
        BindBattleSounds(null);
        battlePresentation?.Dispose();
        battlePresentation = null;
        pendingBattleResult = null;
        activeRunResult = null;
        battleManager.EndBattle();
        UpdateBattlefield();
        blackjack.Clear();
        selectedBetGold = 0;
        newlySummoned.Clear();
        cardDealTimes.Clear();
        cardFlipTimes.Clear();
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
        if (tutorial.IsPromptOpen)
        {
            ApplyTutorialChoice(tutorial.DrawPrompt());
            return;
        }
        if (activeRunResult != null)
        {
            if (runResultView.Draw(activeRunResult)) CloseRunResult();
            return;
        }
        if (gameManager.State == null)
        {
            ApplyLobbyAction(lobby.Draw(cardArt, deckCards?.Length >= 4, savedRun != null,
                progress.highestStage, LobbyStatus, progress.lastRun));
            return;
        }

        PrepareRunHudStyles();
        if (tableColorsOpen) ReadTableColorMenuClick();
        Rect relicArea = DrawRunHeader();
        DrawRunHud();
        RunState run = gameManager.State;
        if (run == null) return;

        bool allowRelicHover = !tableColorsOpen || !TableColorMenu.Contains(Event.current.mousePosition);
        ownedRelicBar.Draw(run, hudStyle, relicArea, allowRelicHover);
        if (tableColorsOpen && Event.current.type == EventType.Repaint) DrawTableColorMenu();
    }

    private void ToggleTableColors()
    {
        tableColorsOpen = !tableColorsOpen;
        tableColorFocus = selectedTableColor;
        PlayMenuConfirm();
    }

    private void ChooseTableColor(int index)
    {
        tableColorsOpen = false;
        toolbarIndex = -1;
        if (index != selectedTableColor) SetTableColor(index);
    }

    private static Rect TableColorRow(Rect menu, int index) =>
        new Rect(menu.x + 6f, menu.y + 6f + index * 27f, menu.width - 12f, 26f);

    private void ReadTableColorMenuClick()
    {
        Rect menu = TableColorMenu;
        Event current = Event.current;
        Vector2 pointer = current.mousePosition;
        if (current.type == EventType.MouseDown && !menu.Contains(pointer)
            && !TableColorButton.Contains(pointer) && !DeckViewButton.Contains(pointer))
        {
            tableColorsOpen = false;
            toolbarIndex = -1;
            current.Use();
            return;
        }

        for (int i = 0; i < TableColors.Length; i++)
        {
            if (GUI.Button(TableColorRow(menu, i), GUIContent.none, GUIStyle.none))
            {
                ChooseTableColor(i);
                return;
            }
        }
        if (!menu.Contains(pointer)) return;
        if (current.type is EventType.MouseDown or EventType.MouseUp or EventType.ScrollWheel) current.Use();
    }

    private void DrawTableColorMenu()
    {
        Rect menu = TableColorMenu;
        DrawBattlePanel(menu, BattlePanel, BattlePanelEdge);
        tableOptionLabel ??= new GUIStyle(hudStyle) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
        Vector2 pointer = Event.current.mousePosition;
        for (int i = 0; i < TableColors.Length; i++)
        {
            Rect row = TableColorRow(menu, i);
            if (tableColorFocus == i || row.Contains(pointer))
                DrawBattlePanel(row, new Color32(56, 46, 47, 255), BattlePanelEdge);
            DrawBattlePanel(new Rect(row.x + 7f, row.y + 5f, 16f, 16f), TableSwatches[i], BattlePanelEdge);
            GUI.Label(new Rect(row.x + 30f, row.y, row.width - 55f, row.height), TableColors[i], tableOptionLabel);
            if (i == selectedTableColor)
                GUI.Label(new Rect(row.xMax - 20f, row.y, 15f, row.height), "✓", tableOptionLabel);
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

    private void PrepareRunHudStyles()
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
        runTitle ??= new GUIStyle(headingStyle)
        {
            alignment = TextAnchor.MiddleCenter, fontSize = 17, wordWrap = false, clipping = TextClipping.Clip
        };
        runStatus ??= new GUIStyle(runTitle)
        {
            fontSize = 12, fontStyle = FontStyle.Normal, normal = { textColor = RunHeaderMuted }
        };
        runGoldCaption ??= new GUIStyle(runStatus) { alignment = TextAnchor.MiddleLeft, fontSize = 11 };
        runGoldAmount ??= new GUIStyle(runTitle)
        {
            alignment = TextAnchor.MiddleLeft, fontSize = 19, normal = { textColor = RunHeaderGold }
        };
        runHeaderAction ??= new GUIStyle(runTitle) { alignment = TextAnchor.MiddleLeft, fontSize = 13 };
    }

    private Rect DrawRunHeader()
    {
        RunState run = gameManager.State;
        RoundPhase phase = gameManager.CurrentPhase;
        bool combatHud = IsBattlefieldPhase && phase is RoundPhase.Battle or RoundPhase.Result;
        bool tableAvailable = CanChooseTableColor;
        bool deckAvailable = !run.HasPendingAceConversion;
        bool showingDeck = gameManager.IsDeckViewOpen;
        float left = combatHud ? Mathf.Min(Screen.width * 0.24f, Screen.height * 0.18f + 8f) : 0f;
        float actionsLeft = tableAvailable ? TableColorButton.x : deckAvailable ? DeckViewButton.x : Screen.width - RunHeaderMargin;

        var summary = new Rect(left, 0f, Screen.width - left, RunHeaderHeight);
        var shelf = new Rect(left, summary.yMax, summary.width, PlaytestOwnedRelicBar.Bottom - summary.yMax);
        if (Event.current.type == EventType.Repaint)
        {
            DrawPanel(summary, RunHeaderFill);
            DrawPanel(shelf, RunRelicShelfFill);
            DrawPanel(new Rect(left, summary.yMax - 1f, summary.width, 1f), RunHeaderEdge);
            DrawPanel(new Rect(left, shelf.yMax - 1f, shelf.width, 1f), RunHeaderEdge);
        }

        float goldX = left + RunHeaderMargin + 4f;
        string gold = $"{run.Gold:N0} G";
        float goldWidth = Mathf.Max(CompactRunHeader ? 58f : 82f, runGoldAmount.CalcSize(new GUIContent(gold)).x + 2f);
        GUI.Label(new Rect(goldX, 5f, goldWidth, 13f), "GOLD", runGoldCaption);
        GUI.Label(new Rect(goldX, 16f, goldWidth, 23f), gold, runGoldAmount);
        float stageLeft = goldX + goldWidth + RunHeaderGap;
        float stageRight = Mathf.Max(stageLeft, actionsLeft - RunHeaderGap);
        float stageWidth = Mathf.Min(280f, stageRight - stageLeft);
        float stageX = Mathf.Clamp((Screen.width - stageWidth) / 2f, stageLeft, stageRight - stageWidth);
        string status = phase switch
        {
            RoundPhase.Preparation => "Place bet",
            RoundPhase.Blackjack => "Blackjack",
            RoundPhase.BlackjackResolved when blackjack.IsNaturalBlackjackWin => "Natural Blackjack",
            RoundPhase.BlackjackResolved when blackjack.IsDealerNaturalBlackjackWin => "Dealer Blackjack",
            RoundPhase.BlackjackResolved when blackjack.IsPlayerCharlieWin => "Five-card Charlie",
            RoundPhase.BlackjackResolved when blackjack.IsDealerCharlieWin => "Dealer Five-card Charlie",
            RoundPhase.BlackjackResolved => $"Blackjack · {gameManager.LastBlackjackResult}",
            RoundPhase.Deployment => "Absorb & deploy",
            RoundPhase.Battle when !combatHud => $"Battle · Round {battleManager.Flow?.Round}",
            RoundPhase.Battle => "Battle",
            RoundPhase.Result when FinalStageWon => "Run clear",
            RoundPhase.Result when gameManager.LastBattleWon == true => "Victory",
            RoundPhase.Result => "Defeat",
            _ => "Run"
        };
        if (stageWidth > 0f)
        {
            runTitle.fontSize = CompactRunHeader ? 14 : 17;
            GUI.Label(new Rect(stageX, 2f, stageWidth, 22f), $"Stage {run.RoundNumber}", runTitle);
            GUI.Label(new Rect(stageX, 22f, stageWidth, 17f), saveStatus != null ? "Save failed" : status, runStatus);
        }

        if (deckAvailable)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !IsBattleBusy;
            bool deckFocused = toolbarIndex == DeckMenuIndex || showingDeck;
            bool deckClicked = DrawRunHeaderButton(DeckViewButton, $"Deck {run.PlayerDeck.Count}", deckFocused, true);
            GUI.enabled = enabled;
            if (deckClicked)
            {
                tableColorsOpen = false;
                if (showingDeck) gameManager.CloseDeckView();
                else OpenDeckView();
            }
        }
        if (tableAvailable && DrawRunHeaderButton(TableColorButton, tableColorsOpen ? "Table ▴" : "Table ▾",
            toolbarIndex == TableMenuIndex || tableColorsOpen, false))
            ToggleTableColors();

        return shelf;
    }

    private bool DrawRunHeaderButton(Rect button, string text, bool focused, bool deck)
    {
        if (Event.current.type == EventType.Repaint)
        {
            bool highlighted = GUI.enabled && (focused || button.Contains(Event.current.mousePosition));
            Color edge = highlighted ? RunHeaderGold : RunHeaderEdge;
            Color fill = highlighted ? new Color32(74, 48, 42, 255) : RunRelicShelfFill;
            DrawBattlePanel(button, fill, edge);
            float textInset = 9f;
            if (!CompactRunHeader)
            {
                if (deck)
                    cardArt.Draw(new Rect(button.x + 9f, button.y + 4f, 17f, 22f), default, default, false, -1f, runStatus);
                else
                    DrawBattlePanel(new Rect(button.x + 10f, button.y + 9f, 12f, 12f), TableSwatches[selectedTableColor], edge);
                textInset = 31f;
            }
            GUI.Label(new Rect(button.x + textInset, button.y, button.width - textInset - 4f, button.height), text,
                runHeaderAction);
        }
        return GUI.Button(button, GUIContent.none, GUIStyle.none);
    }

    private void DrawRunHud()
    {
        if (gameManager.State.HasPendingAceConversion)
        {
            DrawAceSelection();
            return;
        }
        if (gameManager.IsDeckViewOpen)
        {
            deckView.Draw(hudStyle, headingStyle, runPlate, cardArt);
            return;
        }
        if (gameManager.IsRelicShopOpen)
        {
            float guideBottom = TutorialActive ? tutorial.DrawHint(PlaytestOwnedRelicBar.Bottom + 6f,
                "마우스를 올리거나 방향키로 유물 효과를 확인하세요. 구매는 선택이에요. Close 또는 Esc로 나갈 수 있어요.") : 0f;
            relicShop.Draw(runButton, primaryRunButton, cardArt, guideBottom);
            FinishTutorialIfShopClosed();
            return;
        }

        RoundPhase phase = gameManager.CurrentPhase;
        bool combatHud = IsBattlefieldPhase && phase is RoundPhase.Battle or RoundPhase.Result;
        if (toolbarIndex >= 0 && !tableColorsOpen)
        {
            float hintX = combatHud ? Mathf.Max(85f, Screen.width - 395f) : 23f;
            float hintY = phase == RoundPhase.Deployment ? DeploymentInstructionY : PlaytestOwnedRelicBar.Bottom + 4f;
            GUI.Label(new Rect(hintX, hintY, Mathf.Min(620, Screen.width - hintX - 12), 25),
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
            RoundPhase.Deployment when deploymentBoard != null && deploymentSlotFocused =>
                "Arrows: choose slot  ·  Space: place / swap  ·  Backspace: remove",
            RoundPhase.Deployment when HasDeploymentHud =>
                "Drag a unit to deploy. To absorb, hold over an ally and release after the ring fills.",
            RoundPhase.Deployment when deploymentBoard != null =>
                "Select a unit, then click a slot. Drag a unit onto another to absorb.",
            RoundPhase.Deployment when deploymentSlotFocused =>
                "Arrows: choose a slot  |  Space: place, move or swap  |  Esc: roster\nBackspace: remove  |  Enter: start battle",
            RoundPhase.Deployment =>
                "↑ / ↓: choose a unit  |  → or Space: choose a slot  |  Enter: start battle\nF or drag one unit onto another to absorb",
            RoundPhase.Battle when HasBattleHud => "",
            RoundPhase.Battle => "Arrows: choose a slot  |  Enter or click: move / attack  |  Space: wait",
            RoundPhase.Result => "",
            _ => battleMessage
        };
        if (toolbarIndex < 0 && !tableColorsOpen && !string.IsNullOrEmpty(instructions))
        {
            float x = phase == RoundPhase.Deployment ? TableFeltBounds.xMin : 23f;
            float y = phase == RoundPhase.Deployment ? DeploymentInstructionY : PlaytestOwnedRelicBar.Bottom + 4f;
            GUI.Label(new Rect(x, y, Mathf.Min(620f, Screen.width - 2f * x), 43f), instructions, hudStyle);
        }

        bool playingFinalAction = phase == RoundPhase.Result
            && (IsBattleBusy || pendingBattleResult.HasValue);
        if (phase == RoundPhase.Result && !playingFinalAction && !RunFinished)
        {
            Rect button = ResultActionBounds(new Vector2(Screen.width, Screen.height));
            const string label = "Next stage [Enter]";
            if (IsBattlefieldPhase ? DrawBattleButton(button, label, toolbarIndex < 0)
                : GUI.Button(button, label, primaryRunButton))
            {
                ContinueRun();
            }
            if (!IsBattlefieldPhase && toolbarIndex < 0) PlaytestMenuSkin.DrawFocus(button);
            return;
        }

        if (phase == RoundPhase.Deployment && battleManager.Deployment != null)
        {
            DrawDeployment(battleManager.Deployment);
        }
        else if (phase == RoundPhase.Battle && combatHud && battleUnitStatHud == null)
        {
            DrawLiveCombatTooltip();
        }
        else if (!HasBattleHud && (phase == RoundPhase.Battle || playingFinalAction) && battleManager.Flow != null)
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

    private void DrawLiveCombatTooltip()
    {
        if (Event.current.type != EventType.Repaint || EventSystem.current?.IsPointerOverGameObject() == true)
            return;

        Vector2 pointer = Event.current.mousePosition;
        BattleUnitView view = GetHoveredBattleUnit(new Vector2(pointer.x, Screen.height - pointer.y));
        if (view?.Model == null) return;

        float width = Mathf.Min(Screen.width - 24, CombatStatsTooltipMaxWidth);
        const float gap = 15;
        float x = pointer.x + gap + width <= Screen.width - 12 ? pointer.x + gap : pointer.x - gap - width;
        bool above = pointer.y > Screen.height * 0.5f;
        float y = pointer.y + (above ? -gap : gap);
        DrawCombatStatsTooltip(view.Model.DisplayName, FormatLiveCombatStats(view), new Vector2(x, y), above);
    }

    private BattleUnitView GetHoveredBattleUnit(Vector2 screenPoint)
    {
        if (battleManager.Flow == null || tableCamera == null || !battleFieldView.isActiveAndEnabled)
            return null;

        Vector2 worldPoint = tableCamera.ScreenToWorldPoint(screenPoint);
        return FindHoveredUnit(worldPoint, battleManager.Deployment.DeployedUnits)
            ?? FindHoveredUnit(worldPoint, battleManager.Enemies.Units);
    }

    private BattleUnitView FindHoveredUnit(Vector2 worldPoint, IReadOnlyList<BattleUnit> units)
    {
        foreach (BattleUnit unit in units)
        {
            if (unit.IsDead || !battleFieldView.TryGetView(unit, out BattleUnitView view) || !view.isActiveAndEnabled)
                continue;

            view.Character.GetComponentsInChildren(false, hoverSprites);
            foreach (SpriteRenderer sprite in hoverSprites)
            {
                if (!sprite.enabled || sprite.sprite == null) continue;

                Bounds bounds = sprite.bounds;
                if (worldPoint.x >= bounds.min.x && worldPoint.x <= bounds.max.x
                    && worldPoint.y >= bounds.min.y && worldPoint.y <= bounds.max.y)
                    return view;
            }
        }
        return null;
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

    internal static Rect DrawOverlayPanel(float maxWidth, float maxHeight, GUIStyle style, float minTop = 0f)
    {
        float top = Mathf.Max(PlaytestOwnedRelicBar.Bottom + 6f, minTop);
        float availableHeight = Screen.height - top - 12;
        float width = Mathf.Min(maxWidth, Screen.width - 24);
        float height = Mathf.Min(maxHeight, availableHeight);
        var panel = new Rect((Screen.width - width) / 2, top + (availableHeight - height) / 2, width, height);
        GUI.Box(panel, GUIContent.none, style);
        return panel;
    }

    private string RelicShopLabel => $"Relic Shop  ·  {gameManager.State.Gold} G";

    private void DrawRelicShopButton(Rect button, bool focused = false, string labelOverride = null)
    {
        if (gameManager.State.IsRelicShopBlocked)
        {
            RelicDataSO relic = gameManager.State.OwnedRelics.First(item => item.Effect is QuestRelicEffectSO { BlocksShop: true });
            var quest = (QuestRelicEffectSO)relic.Effect;
            if (IsBattlefieldPhase) DrawBattlePanel(button, BattlePanel, BattlePanelEdge);
            else GUI.Box(button, GUIContent.none, runPlate);
            GUI.Label(button, $"Shop locked · {gameManager.State.GetQuestProgress(relic)}/{quest.RequiredWins}", centeredStyle);
            return;
        }
        if (!gameManager.CanOpenRelicShop) return;

        bool selected = focused || toolbarIndex == ShopMenuIndex;
        string label = labelOverride ?? (button.width < 135f ? $"Shop · {gameManager.State.Gold} G" : RelicShopLabel);
        if (IsBattlefieldPhase ? DrawBattleButton(button, label, selected)
            : GUI.Button(button, label, selected ? focusedRunButton : runButton))
        {
            OpenRelicShop();
        }
    }

    private void DrawBettingHud()
    {
        const float padding = 12;
        const float stepButtonWidth = 75;
        float guideBottom = TutorialActive ? tutorial.DrawHint(PlaytestOwnedRelicBar.Bottom + 6f,
            "베팅은 선택이에요. 걸 골드를 정한 뒤 Deal 또는 Enter로 카드를 받으세요.") : 0f;
        Rect panel = DrawOverlayPanel(325, 164, runPlate, guideBottom);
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
            cardArt.DrawBlackjackCard(new Rect(slot.x + 5, slot.y + 5, slot.width - 10, slot.height - 10),
                blackjack.GetDealtSuit(card), blackjack.GetDealtRank(card), true, -1f, 1f, centeredStyle);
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

        float top = PlaytestOwnedRelicBar.Bottom + (toolbarIndex >= 0 ? 30f : 6f);
        if (TutorialActive) top = tutorial.DrawHint(top, BlackjackTutorialHint(finished));
        var table = new BlackjackTableLayout(new Vector2(Screen.width, Screen.height), TableFeltBounds, finished, top);
        float now = Time.unscaledTime;
        string dealerTotal = blackjack.Dealer.Hands.All(card => IsCardFaceVisible(card, now))
            ? $"  {blackjack.Dealer.CurrentSum}" : "";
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
            bool phaseFocused = toolbarIndex < 0;
            if (RequiresTutorialShop)
            {
                float width = Mathf.Min(240f, actions.width);
                DrawRelicShopButton(new Rect(actions.center.x - width / 2f, actions.y, width, actions.height),
                    phaseFocused, "Relic Shop [Enter]");
                return;
            }
            float half = Mathf.Min(206, (actions.width - 10) / 2);
            var summonButton = new Rect(actions.center.x - half - 5, actions.y, half, actions.height);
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
        bool hit = DrawBlackjackButton(hitButton, "Hit  [H]", cardArt.HitIcon, actionFocused && !standSelected);
        if (hit)
        {
            blackjackRightAction = false;
            blackjack.Hit();
        }
        GUI.enabled = enabled && isPlayerTurn;
        if (DrawBlackjackButton(standButton, "Stand  [S]", cardArt.StandIcon, actionFocused && standSelected))
        {
            blackjack.Stand();
        }
        GUI.enabled = enabled;
        if (isPlayerTurn) DrawBlackjackActionHint(controls);
    }

    private string BlackjackTutorialHint(bool finished)
    {
        if (!finished)
        {
            if (blackjack.IsPlayerTurn)
                return "Hit [H]은 카드 한 장을 더 받고, Stand [S]는 지금 합계로 멈춰요. 21을 넘기면 패배해요.";
            return blackjackManager.CurrentState == BlackjackState.Preparation
                ? "카드를 나누고 있어요. 내 차례가 되면 Hit과 Stand를 선택할 수 있어요."
                : "딜러 차례가 끝나면 승패를 확인할 수 있어요.";
        }

        string result = gameManager.LastBlackjackResult switch
        {
            GameManager.BlackjackResult.Win => "블랙잭 승리",
            GameManager.BlackjackResult.Loss => "블랙잭 패배",
            _ => "블랙잭 무승부"
        };
        return RequiresTutorialShop ? $"{result} · Relic Shop을 눌러 유물을 둘러보세요." : result;
    }

    private bool DrawBlackjackButton(Rect area, string label, Texture2D icon, bool focused)
    {
        var style = focused ? focusedRunButton : runButton;
        if (icon == null || area.width < 96f) return GUI.Button(area, label, style);

        bool pressed = GUI.Button(area, GUIContent.none, style);
        float size = Mathf.Min(24f, area.height - 4f);
        GUI.DrawTexture(new Rect(area.x + 8f, area.center.y - size / 2f, size, size), icon, ScaleMode.ScaleToFit);
        GUI.Label(Rect.MinMaxRect(area.x + 34f, area.y, area.xMax - 4f, area.yMax), label, centeredStyle);
        return pressed;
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

    private float TableArtAspect
    {
        get
        {
            if (tableBackdrop == null || tableBackdrop.sprite == null) return 1672f / 941f;
            Rect art = tableBackdrop.sprite.rect;
            return art.width / art.height;
        }
    }

    private Rect TableImageBounds => BlackjackTableLayout.ImageBounds(new Vector2(Screen.width, Screen.height),
        TableArtAspect, gameManager.State == null ? null : PlaytestOwnedRelicBar.Bottom + 4f);
    private Rect TableFeltBounds => BlackjackTableLayout.FeltBounds(TableImageBounds);

    private int RosterPageStart => unitIndex / RosterPageSize * RosterPageSize;
    private float DeploymentRosterWidth => Mathf.Min(TableFeltBounds.width, 1200f);
    private static float FullDeploymentStatsHeight =>
        Mathf.Clamp(Screen.height * 0.16f, Screen.width < 820 ? 117f : 99f, 132f);
    private static float FullDeploymentPortraitHeight => Mathf.Clamp(Screen.height * 0.071f, 27f, 57f);
    private float DeploymentStatsHeight => CompactDeploymentRoster ? 51f : FullDeploymentStatsHeight;
    private float DeploymentPortraitHeight => CompactDeploymentRoster ? 20f : FullDeploymentPortraitHeight;
    private float DeploymentRosterBottom => Mathf.Min(Screen.height - 70f, TableFeltBounds.yMax - 6f);
    private float DeploymentRosterTop => DeploymentRosterBottom - DeploymentStatsHeight - DeploymentPortraitHeight - 24f;
    private float DeploymentInstructionY => Mathf.Max(TableFeltBounds.yMin,
        HasDeploymentHud ? BattleHudContentTop(true) : PlaytestOwnedRelicBar.Bottom + 6f);
    private float DeploymentFieldTop => DeploymentInstructionY + (HasDeploymentHud || deploymentBoard == null ? 42f : 24f);
    private bool CompactDeploymentRoster =>
        DeploymentRosterBottom - DeploymentFieldTop - FullDeploymentStatsHeight - FullDeploymentPortraitHeight < 90f;
    private Rect DeploymentFieldArea
    {
        get
        {
            Rect felt = TableFeltBounds;
            float top = DeploymentFieldTop;
            float bottom = HasDeploymentHud ? DeploymentRosterBottom : DeploymentRosterTop;
            return new Rect(felt.xMin, top, felt.width, Mathf.Max(1, bottom - top - 8f));
        }
    }

    private Rect CombatFieldArea
    {
        get
        {
            Rect felt = TableFeltBounds;
            float left = Mathf.Max(felt.xMin, Mathf.Min(90, Screen.width * 0.11f));
            float top = Mathf.Max(Mathf.Max(PlaytestOwnedRelicBar.Bottom + 26f, felt.yMin + 8f), BattleHudContentTop(false));
            float bottom = Mathf.Min(Screen.height - 67, felt.yMax - 8f);
            return Rect.MinMaxRect(left, top, felt.xMax, bottom);
        }
    }

    private Rect DeploymentRosterCard(int slot)
    {
        const float gap = 7f;
        float width = (DeploymentRosterWidth - (RosterPageSize - 1) * gap) / RosterPageSize;
        float x = (Screen.width - DeploymentRosterWidth) * 0.5f + slot * (width + gap);
        return new Rect(x, DeploymentRosterBottom - DeploymentStatsHeight, width, DeploymentStatsHeight);
    }

    private void DrawDeployment(BattleDeployment deployment)
    {
        if (HasDeploymentHud)
        {
            DrawDeploymentKeyboardFocus(deployment);
            return;
        }

        if (deploymentBoard != null)
        {
            string allies = CompactDeploymentRoster ? "Allies" : $"Allies  ·  {deployment.DeployedUnits.Count}/{deployment.MaxUnits}";
            DrawFormationHeading(BattleTeam.Ally, allies);
            DrawFormationHeading(BattleTeam.Enemy, "Enemies");
        }
        else
        {
            Rect field = DeploymentFieldArea;
            float width = Mathf.Min(field.width, 330f);
            DrawGrid(deployment.Grid, new Rect(field.center.x - width / 2, field.y, width, field.height),
                BattleTeam.Ally, deployment);
        }

        DrawDeploymentRoster(deployment);
        DrawDeploymentActions(deployment);
    }

    private void DrawDeploymentKeyboardFocus(BattleDeployment deployment)
    {
        if (toolbarIndex >= 0 || deployment.Units.Count == 0) return;

        int selected = Mathf.Min(unitIndex, deployment.Units.Count - 1);
        BattleUnit unit = deployment.Units[selected];
        string selection = $"{RosterName(unit)}  {selected + 1}/{deployment.Units.Count}  ·  Tab: select  ·  F: absorb";
        Rect field = DeploymentFieldArea;
        GUI.Label(new Rect(field.x, DeploymentInstructionY + 20f, field.width, 22f), selection, hudStyle);
        if (!string.IsNullOrEmpty(battleMessage))
            GUI.Label(new Rect(field.x, field.yMax, field.width, 22f), battleMessage, hudStyle);

        if (!deploymentSlotFocused) return;
        Vector3 position = tableCamera.WorldToScreenPoint(deploymentBoard.GetAllyCellPosition(CursorPosition));
        float size = 0.66f * Screen.height / tableCamera.orthographicSize;
        PlaytestMenuSkin.DrawFocus(new Rect(position.x - size / 2f, Screen.height - position.y - size / 2f, size, size));
    }

    private void DrawFormationHeading(BattleTeam team, string label)
    {
        Vector3 point = tableCamera.WorldToScreenPoint(deploymentBoard.GetTeamLabelPosition(team));
        var rect = new Rect(point.x - 56, Screen.height - point.y - 10, 112, 20);
        compactFormationLabel ??= new GUIStyle(centeredStyle) { fontSize = 11 };
        GUI.Label(rect, label, CompactDeploymentRoster ? compactFormationLabel : centeredStyle);
    }

    private void DrawDeploymentRoster(BattleDeployment deployment)
    {
        Rect firstCard = DeploymentRosterCard(0);
        float x = firstCard.x;
        float top = DeploymentRosterTop;
        float right = x + DeploymentRosterWidth;
        bool compact = CompactDeploymentRoster;
        string heading = compact ? $"Roster · {deployment.DeployedUnits.Count}/{deployment.MaxUnits}" : "Roster";
        GUI.Label(new Rect(x + 2, top, 142, 24), heading, headingStyle);

        int first = RosterPageStart;
        int end = Mathf.Min(first + RosterPageSize, deployment.Units.Count);
        if (deployment.Units.Count > RosterPageSize)
        {
            GUI.Label(new Rect(right - 168, top, 103, 24),
                $"{first + 1}–{end} / {deployment.Units.Count}", centeredStyle);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && first > 0;
            bool previousPage = DrawBattleButton(new Rect(right - 64, top, 29, 24), "<");
            GUI.enabled = enabled && end < deployment.Units.Count;
            bool nextPage = DrawBattleButton(new Rect(right - 29, top, 29, 24), ">");
            GUI.enabled = enabled;
            if (previousPage || nextPage) SelectRosterUnit(previousPage ? first - RosterPageSize : end);
        }

        unitStatsStyle ??= new GUIStyle(hudStyle)
        {
            richText = true,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };

        BattleUnit hoveredUnit = null;
        OwnedUnit hoveredOwnedUnit = null;
        Rect hoveredCard = default;
        for (int i = first; i < end; i++)
        {
            BattleUnit unit = deployment.Units[i];
            Guid id = Guid.Parse(unit.Id);
            bool material = id == absorptionMaterial;
            bool selected = i == unitIndex;
            bool deployed = deployment.Grid.TryGetPosition(unit, out GridPosition position);
            Rect card = DeploymentRosterCard(i - first);
            Color edge = material ? new Color(0.78f, 0.50f, 0.94f) : selected ? BattleAccent : BattlePanelEdge;
            DrawBattlePanel(card, BattlePanel, edge);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none)) SelectRosterUnit(i);

            PreparationUnitView view = unitViews.Find(item => item != null && item.Unit?.InstanceId == id);
            string marker = material ? "Material" : deployed ? $"{position.Line} {position.Lane + 1}"
                : newlySummoned.Contains(id) ? "New" : "";
            if (compact)
            {
                unitStatsStyle.fontSize = 10;
                GUI.Label(new Rect(card.x + 8f, card.y + 3f, card.width - 16f, 16f), RosterName(unit), unitStatsStyle);
                GUI.Label(new Rect(card.x + 8f, card.y + 16f, card.width - 16f, 16f), $"HP {unit.Data.MaxHealth}", unitStatsStyle);
            }
            else
            {
                var content = new Rect(card.x + 8, card.y + 5, card.width - 16, card.height - 25);
                unitStatsContent.text = view?.StatsLabel != null ? view.StatsLabel.text : RosterName(unit);
                unitStatsStyle.fontSize = Mathf.Clamp(Mathf.FloorToInt(card.width / 13f), 10, 14);
                while (unitStatsStyle.fontSize > 10 && unitStatsStyle.CalcHeight(unitStatsContent, content.width) > content.height)
                    unitStatsStyle.fontSize--;
                GUI.Label(content, unitStatsContent, unitStatsStyle);
            }
            if (Event.current.type == EventType.Repaint && card.Contains(Event.current.mousePosition))
            {
                hoveredUnit = unit;
                hoveredOwnedUnit = view?.Unit;
                hoveredCard = card;
            }
            if (marker.Length > 0)
            {
                Color previous = GUI.color;
                GUI.color = edge == BattlePanelEdge ? new Color(0.71f, 0.79f, 0.9f) : edge;
                GUI.Label(new Rect(card.x + 8, card.yMax - 19, card.width - 16, 16), marker, hudStyle);
                GUI.color = previous;
            }
        }

        if (!string.IsNullOrEmpty(battleMessage))
        {
            GUI.Label(new Rect(x + 2, firstCard.yMax + 3, DeploymentRosterWidth - 4, 22), battleMessage, hudStyle);
        }
        if (hoveredUnit != null)
        {
            var anchor = new Vector2(hoveredCard.x, hoveredCard.y - DeploymentPortraitHeight - 6);
            string stats = FormatDeploymentCombatStats(hoveredUnit.Data);
            if (compact && hoveredOwnedUnit != null) stats += $"\n\n{PreparationUnitView.FormatPrimaryStats(hoveredOwnedUnit)}";
            DrawCombatStatsTooltip(RosterName(hoveredUnit), stats, anchor, true);
        }
    }

    private static string FormatDeploymentCombatStats(BattleUnitData data) =>
        FormatCombatStats(data.Stats, data.MaxHealth.ToString());

    private static string FormatLiveCombatStats(BattleUnitView view)
    {
        BattleUnitViewModel unit = view.Model;
        BattleUnit battleUnit = view.Unit;
        var stats = new CombatStats(unit.MaxHealth, unit.Attack, unit.Defense, unit.Speed, unit.CritChance,
            unit.CritDamage, unit.Shield, unit.MagicAttack, unit.SkillPower);
        int statusShield = 0;
        for (int i = 0; i < battleUnit.StatusCount; i++)
        {
            StatusInstance status = battleUnit.GetStatus(i);
            statusShield += status.Effect.GetShield(status);
        }

        return FormatCombatStats(stats, $"{unit.CurrentHealth}/{unit.MaxHealth}", battleUnit.Data.Stats, statusShield);
    }

    private static string FormatCombatStats(CombatStats stats, string health, CombatStats? baseStats = null, int statusShield = 0)
    {
        CombatStats baseline = baseStats ?? stats;
        decimal critChance = Math.Round((decimal)stats.CritChance, 2);
        decimal critChange = critChance - Math.Round((decimal)baseline.CritChance, 2);
        return $"HP {health}   Shield {stats.Shield}{FormatStatChange(statusShield)}" +
            $"\nATK {stats.Attack}{FormatStatChange(stats.Attack - baseline.Attack)}" +
            $"   MATK {stats.MagicAttack}{FormatStatChange(stats.MagicAttack - baseline.MagicAttack)}" +
            $"\nDEF {stats.Defense}{FormatStatChange(stats.Defense - baseline.Defense)}" +
            $"   SPD {stats.Speed}{FormatStatChange(stats.Speed - baseline.Speed)}" +
            $"\nCrit chance {critChance:0.##}%{FormatStatChange(critChange, " pp")}   Crit DMG {stats.CritDamage:0.##}%" +
            $"\nSkill power {stats.SkillPower:0.##}%";
    }

    private static string FormatStatChange(decimal change, string unit = "") =>
        change == 0 ? "" : $" <color={(change > 0 ? "#A8E6A2" : "#FFABAB")}>({change:+0.##;-0.##}{unit})</color>";

    private void DrawCombatStatsTooltip(string title, string stats, Vector2 anchor, bool above)
    {
        combatStatsTooltipStyle ??= new GUIStyle(hudStyle)
        {
            fontSize = 13,
            alignment = TextAnchor.UpperLeft,
            richText = true
        };
        unitStatsContent.text = $"{title}\n{stats}";
        float width = Mathf.Min(Screen.width - 24, CombatStatsTooltipMaxWidth);
        float height = combatStatsTooltipStyle.CalcHeight(unitStatsContent, width - 20) + 16;
        float x = Mathf.Clamp(anchor.x, 12, Screen.width - width - 12);
        float y = Mathf.Clamp(above ? anchor.y - height : anchor.y, 8, Screen.height - height - 8);
        var detail = new Rect(x, y, width, height);
        DrawBattlePanel(detail, BattlePanel, BattleAccent);
        GUI.Label(new Rect(x + 10, y + 8, width - 20, height - 16), unitStatsContent, combatStatsTooltipStyle);
    }

    private void DrawDeploymentActions(BattleDeployment deployment)
    {
        const float gap = 6f;
        Rect felt = TableFeltBounds;
        float y = Screen.height - 40f;
        float width = Mathf.Min(164f, (felt.width - 3f * gap) / 4f);
        Rect shop = new Rect(felt.xMin, y, width, 30);
        Rect absorb = new Rect(shop.xMax + gap, y, width, 30);
        Rect remove = new Rect(absorb.xMax + gap, y, width, 30);
        Rect start = new Rect(felt.xMax - width, y, width, 30);
        DrawRelicShopButton(shop);

        bool enabled = GUI.enabled;
        GUI.enabled = enabled && unitIndex < deployment.Units.Count;
        if (DrawBattleButton(absorb, absorptionMaterial.HasValue ? "Absorb [F]" : "Material [F]", absorptionMaterial.HasValue))
            ReadAbsorptionSelection(deployment.Units[unitIndex]);

        GUI.enabled = enabled && deployment.Grid.TryGetPosition(DeploymentRemovalTarget(deployment), out _);
        if (DrawBattleButton(remove, "Remove"))
            RemoveDeploymentUnit(deployment);

        GUI.enabled = enabled && battleManager.CanStartBattle;
        if (DrawBattleButton(start, start.width < 135f ? "Battle [Enter]" : "Start battle [Enter]", true))
            StartBattle();
        GUI.enabled = enabled;
    }

    internal static void DrawBattlePanel(Rect rect, Color fill, Color edge)
    {
        if (Event.current.type != EventType.Repaint) return;

        DrawPanel(rect, edge);
        DrawPanel(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill);
    }

    private bool DrawBattleButton(Rect rect, string label, bool highlighted = false)
    {
        battleButtonStyle ??= new GUIStyle(centeredStyle)
        {
            fontSize = 13,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        bool enabled = GUI.enabled;
        bool hovered = enabled && rect.Contains(Event.current.mousePosition);
        Color edge = highlighted && enabled ? BattleAccent : BattlePanelEdge;
        Color fill = hovered ? new Color(0.23f, 0.27f, 0.34f) : new Color(0.156f, 0.165f, 0.212f);
        DrawBattlePanel(rect, enabled ? fill : BattlePanel, edge);

        Color previous = GUI.color;
        if (!enabled) GUI.color = new Color(0.53f, 0.56f, 0.62f);
        GUI.Label(rect, label, battleButtonStyle);
        GUI.color = previous;
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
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
        float now = Time.unscaledTime;
        foreach (CardInstance card in hand)
        {
            var rect = new Rect(x, area.y + labelHeight, width, height);
            Suit suit = blackjack.GetDealtSuit(card);
            if (cardDealTimes.TryGetValue(card, out float dealtAt))
            {
                float progress = Mathf.Clamp01((now - dealtAt) / CardDealDuration);
                rect.position += new Vector2(width * 0.6f, -height * 0.15f) * Mathf.Pow(1f - progress, 2f);
            }
            bool revealed = showAll || IsCardFaceVisible(card, now);
            float scale = cardFlipTimes.TryGetValue(card, out float flippedAt)
                ? Mathf.Max(0.01f, Mathf.Abs(2f * Mathf.Clamp01((now - flippedAt) / CardFlipDuration) - 1f)) : 1f;
            float sealElapsed = -1f;
            if (revealed && suit != card.Data.Suit)
            {
                if (!sealRevealTimes.TryGetValue(card, out float revealedAt))
                {
                    sealRevealTimes[card] = revealedAt = now;
                }
                sealElapsed = now - revealedAt;
            }
            cardArt.DrawBlackjackCard(rect, suit, blackjack.GetDealtRank(card), revealed, sealElapsed, scale, centeredStyle);
            x += width + gap;
        }
    }

    private bool IsCardFaceVisible(CardInstance card, float now) => card.isOpened
        && (!cardFlipTimes.TryGetValue(card, out float flippedAt) || now - flippedAt >= CardFlipDuration / 2f);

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
