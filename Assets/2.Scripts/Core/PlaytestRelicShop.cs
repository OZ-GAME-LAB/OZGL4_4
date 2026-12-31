using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

internal sealed class PlaytestRelicShop
{
    private enum DeckEdit { None, Remove, Change }

    private const int OfferCount = 5;
    private const int RoundsPerRestock = 2;
    private const float MaxWidth = 1000f;
    private const float OfferGap = 8f;
    private const float CardHeight = 118f;
    private const float CardGap = 6f;
    private const float ScrollbarWidth = 16f;
    private static readonly Color plaque = new Color32(29, 23, 25, 232);
    private static readonly Color selectedPlaque = new Color32(74, 50, 32, 245);
    private static readonly Color border = new Color32(121, 94, 62, 255);
    private static readonly Color gold = new Color32(248, 204, 118, 255);
    private static readonly Color muted = new Color32(180, 184, 193, 255);
    private static readonly Color warning = new Color32(255, 173, 166, 255);

    private readonly GameManager game;
    private readonly Func<Rect> tableFeltBounds;
    private readonly RelicDataSO[] relics;
    private readonly System.Random stockRandom = new();
    private readonly List<CardInstance> selectedCards = new();
    private RelicDataSO[] offers;
    private RelicDataSO relicToConfirm;
    private bool cancelPurchaseFocused;
    private RelicDataSO pendingCardRelic;
    private DeckEdit deckEdit;
    private CardInstance[] eligibleCards = Array.Empty<CardInstance>();
    private (Suit Suit, Rank Rank)[] replacementFaces;
    private int relicIndex;
    private int cardIndex;
    private bool confirmFocused;
    private bool revealFocus;
    private Vector2 deckScroll;
    private string feedback;
    private GUIStyle heading;
    private GUIStyle nameLabel;
    private GUIStyle description;
    private GUIStyle smallLabel;
    private GUIStyle cardLabel;
    private GUIStyle offerName;
    private GUIStyle offerPrice;

    private RelicDataSO[] ShopRelics => offers ?? relics;
    private bool ChoosingCards => pendingCardRelic != null || deckEdit != DeckEdit.None;
    private int RequiredCardCount => deckEdit != DeckEdit.None ? 1 : pendingCardRelic.Effect is CardRankEffectSO
        ? CardRankRelics.RequiredCardCount : SuitSealRelic.RequiredCardCount;
    private int CardChoiceCount => replacementFaces?.Length ?? eligibleCards.Length;
    private int RoundsUntilRestock => RoundsPerRestock - (game.State.RoundNumber - 1) % RoundsPerRestock;
    private DeckEdit FocusedDeckEdit => relicIndex == ShopRelics.Length ? DeckEdit.Remove : DeckEdit.Change;
    private int RerollIndex => ShopRelics.Length + 2;

    public PlaytestRelicShop(GameManager game, Func<Rect> tableFeltBounds)
    {
        this.game = game;
        this.tableFeltBounds = tableFeltBounds;
        relics = Resources.LoadAll<RelicDataSO>("Relics")
            .Where(relic => relic.Effect is SummonStatEffectSO or SuitSealEffectSO or CardRankEffectSO or QuestRelicEffectSO
                || BlackjackRelicEffects.HasWinReward(relic.Effect))
            .OrderBy(relic => relic.ShopPrice).ThenBy(relic => relic.RelicId).ToArray();
    }

    public void Open()
    {
        if (!game.TryOpenRelicShop()) return;

        RefreshOffers();
        revealFocus = true;
    }

    private void RefreshOffers()
    {
        RunState run = game.State;
        int cycle = (run.RoundNumber - 1) / RoundsPerRestock;
        if (run.RelicStockCycle != cycle)
        {
            var stock = DrawRandomRelics(relics.Where(CanOffer).ToArray(), OfferCount);
            run.SetRelicShopStock(cycle, stock.Select(relic => relic.RelicId));
            SelectOption(0);
        }

        offers = run.RelicStockIds.Take(OfferCount).Select(id => Array.Find(relics, relic => relic.RelicId == id))
            .Where(relic => relic != null).ToArray();
        relicIndex = Mathf.Clamp(relicIndex, 0, RerollIndex);
    }

    private bool CanOffer(RelicDataSO relic) => game.State.CanOfferRelic(relic);

    private bool IsNewOffer(RelicDataSO relic) => !game.State.RelicStockIds.Contains(relic.RelicId);

    private RelicDataSO[] DrawRandomRelics(RelicDataSO[] available, int limit)
    {
        int count = Math.Min(limit, available.Length);
        for (int i = 0; i < count; i++)
        {
            int selected = stockRandom.Next(i, available.Length);
            (available[i], available[selected]) = (available[selected], available[i]);
        }
        return available.Take(count).ToArray();
    }

    private string RerollBlock()
    {
        if (!relics.Any(relic => CanOffer(relic) && IsNewOffer(relic))) return "No new relics available";

        long shortage = game.State.RelicRerollPrice - game.State.Gold;
        return shortage > 0 ? $"Need {shortage} more G" : null;
    }

    private void RerollOffers()
    {
        if (ChoosingCards || !game.IsRelicShopOpen || !game.CanOpenRelicShop || game.IsDeckViewOpen) return;

        feedback = RerollBlock();
        if (feedback != null) return;

        RelicDataSO[] available = relics.Where(CanOffer).ToArray();
        RelicDataSO[] fresh = DrawRandomRelics(available.Where(IsNewOffer).ToArray(), OfferCount);
        RelicDataSO[] stock = fresh.Concat(
            DrawRandomRelics(available.Where(relic => !IsNewOffer(relic)).ToArray(), OfferCount - fresh.Length)).ToArray();
        long price = game.State.RelicRerollPrice;
        if (!game.State.TryRerollRelicShop(stock.Select(relic => relic.RelicId)))
        {
            feedback = "Reroll unavailable";
            return;
        }

        offers = stock;
        SelectOption(0);
        feedback = $"Relics rerolled for {price} G.";
    }

    public void Reset()
    {
        ClearCardSelection();
        offers = null;
        relicToConfirm = null;
        relicIndex = 0;
        feedback = null;
    }

    private void ClearCardSelection()
    {
        pendingCardRelic = null;
        deckEdit = DeckEdit.None;
        replacementFaces = null;
        selectedCards.Clear();
        eligibleCards = Array.Empty<CardInstance>();
    }

    public void GoBack()
    {
        if (relicToConfirm != null)
        {
            relicToConfirm = null;
        }
        else if (replacementFaces != null)
        {
            replacementFaces = null;
            FocusCards();
            cardIndex = Mathf.Max(0, Array.IndexOf(eligibleCards, selectedCards[0]));
        }
        else if (ChoosingCards)
        {
            ClearCardSelection();
            revealFocus = true;
        }
        else
        {
            game.CloseRelicShop();
        }
        feedback = null;
    }

    internal bool Navigate(Vector2Int direction, bool confirm, bool back)
    {
        if (back)
        {
            GoBack();
            return false;
        }

        if (relicToConfirm != null)
        {
            bool wasCancelFocused = cancelPurchaseFocused;
            if (direction.x != 0) cancelPurchaseFocused = direction.x > 0;
            if (confirm)
            {
                if (cancelPurchaseFocused) GoBack();
                else ConfirmRelicPurchase();
            }
            return !confirm && wasCancelFocused != cancelPurchaseFocused;
        }

        if (!ChoosingCards)
        {
            int step = direction.x != 0 ? direction.x : direction.y;
            int next = Mathf.Clamp(relicIndex + step, 0, RerollIndex);
            bool moved = next != relicIndex;
            if (moved) SelectOption(next);
            if (confirm) ChooseFocusedOption();
            return moved && !confirm;
        }

        bool wasConfirmFocused = confirmFocused;
        int previousCardIndex = cardIndex;
        if (confirmFocused)
        {
            if (direction.y < 0 && CardChoiceCount > 0)
            {
                confirmFocused = false;
                revealFocus = true;
            }
        }
        else if (CardChoiceCount > 0)
        {
            int columns = CardColumns(TableArea(tableFeltBounds()).width);
            int last = CardChoiceCount - 1;
            if (direction.y > 0 && cardIndex / columns == last / columns)
                confirmFocused = true;
            else if (direction != Vector2Int.zero)
                cardIndex = Mathf.Clamp(cardIndex + (direction.x != 0 ? direction.x : direction.y * columns), 0, last);
        }
        bool focusMoved = wasConfirmFocused != confirmFocused || previousCardIndex != cardIndex;
        revealFocus |= focusMoved;
        if (!confirm) return focusMoved;

        if (confirmFocused) ConfirmCards();
        else if (CardChoiceCount > 0) ChooseCard(cardIndex);
        return false;
    }

    private void SelectOption(int index)
    {
        relicIndex = index;
        revealFocus = true;
        feedback = null;
    }

    private void ChooseFocusedOption()
    {
        if (relicIndex < ShopRelics.Length)
        {
            if (offers == null) ChooseRelic(ShopRelics[relicIndex]);
            else RequestRelicPurchase(ShopRelics[relicIndex]);
        }
        else if (relicIndex == RerollIndex) RerollOffers();
        else BeginDeckEdit(FocusedDeckEdit);
    }

    private static Rect TableArea(Rect felt, float minTop = 0f)
    {
        float width = Mathf.Min(MaxWidth, felt.width - 12f);
        float top = Mathf.Max(felt.y + 7f, Mathf.Max(PlaytestOwnedRelicBar.Bottom + 6f, minTop));
        return new Rect(felt.center.x - width / 2f, top, width, felt.yMax - top - 8f);
    }

    private void RequestRelicPurchase(RelicDataSO relic)
    {
        feedback = RelicBuyBlock(relic);
        if (feedback != null) return;

        relicToConfirm = relic;
        cancelPurchaseFocused = false;
    }

    private void ConfirmRelicPurchase()
    {
        RelicDataSO relic = relicToConfirm;
        relicToConfirm = null;
        ChooseRelic(relic);
    }

    private static Rect PurchasePromptBounds(Rect body)
    {
        float width = Mathf.Min(360f, body.width);
        const float height = 113f;
        return new Rect(body.center.x - width / 2f, body.center.y - height / 2f, width, height);
    }

    private void DrawPurchasePrompt(Rect body, PlaytestButton buttonStyle, PlaytestButton primaryStyle)
    {
        Rect prompt = PurchasePromptBounds(body);
        CoreRoundFlowDemo.DrawBattlePanel(prompt, plaque, gold);
        GUI.Label(new Rect(prompt.x + 9, prompt.y + 7, prompt.width - 18, 22), "Buy this relic?", offerName);
        PlaytestMenuSkin.DrawFittedLabel(new Rect(prompt.x + 9, prompt.y + 31, prompt.width - 18, 29),
            new GUIContent(relicToConfirm.DisplayName), offerName);
        float width = (prompt.width - 24f) / 2f;
        var buy = new Rect(prompt.x + 9, prompt.yMax - 42, width, 32);
        var cancel = new Rect(buy.xMax + 6, buy.y, width, buy.height);
        if (DrawActionButton(buy, $"Buy · {relicToConfirm.ShopPrice} G", RelicBuyBlock(relicToConfirm) == null,
            cancelPurchaseFocused ? buttonStyle : primaryStyle))
            ConfirmRelicPurchase();
        if ((cancelPurchaseFocused ? primaryStyle : buttonStyle).Draw(cancel, "Cancel"))
            GoBack();
    }

    public void Draw(PlaytestButton buttonStyle, PlaytestButton primaryStyle, PlaytestCardArt cardArt, float tutorialGuideBottom = 0f)
    {
        if (offers == null) RefreshOffers();
        PrepareStyles();
        Rect table = TableArea(tableFeltBounds(), tutorialGuideBottom);
        var header = new Rect(table.x, table.y, table.width, 32);
        var title = new Rect(header.x, header.y, Mathf.Min(205, header.width - 202), header.height);
        CoreRoundFlowDemo.DrawBattlePanel(title, plaque, border);
        GUI.Label(new Rect(title.x + 9, title.y, title.width - 18, title.height),
            ChoosingCards ? "Choose cards" : "Relic Shop", heading);
        var back = new Rect(header.xMax - 103, header.y, 103, 32);
        var purse = new Rect(back.x - 86, header.y + 2, 80, 28);
        CoreRoundFlowDemo.DrawBattlePanel(purse, plaque, border);
        DrawColoredLabel(purse, $"{game.State.Gold} G", offerPrice, gold);
        if (buttonStyle.Draw(back, ChoosingCards || relicToConfirm != null ? "Back [Esc]" : "Close [Esc]"))
        {
            GoBack();
            return;
        }

        Rect body = Rect.MinMaxRect(table.x, header.yMax + 6, table.xMax, table.yMax - 22);
        if (ChoosingCards) DrawCardSelection(body, primaryStyle, cardArt);
        else
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && relicToConfirm == null;
            DrawOffers(body, buttonStyle, primaryStyle, tutorialGuideBottom > 0f);
            GUI.enabled = enabled;
            if (relicToConfirm != null)
            {
                DrawPurchasePrompt(body, buttonStyle, primaryStyle);
                return;
            }
        }

        string footer = feedback ?? (ChoosingCards ? "Arrows · Browse    Enter · Select    ↓ from last row · Confirm"
            : "← / → · Browse    Enter · Select");
        GUI.Label(new Rect(body.x, body.yMax + 2, body.width, 20), footer, smallLabel);
    }

    private void DrawOffers(Rect body, PlaytestButton buttonStyle, PlaytestButton primaryStyle, bool showFocusedTooltip)
    {
        RelicDataSO[] stock = ShopRelics;
        const float gap = 6f;
        float actionWidth = Mathf.Min(685f, body.width);
        float restockWidth = Mathf.Min(138f, actionWidth * 0.23f);
        float buttonWidth = (actionWidth - restockWidth - 3f * gap) / 3f;
        var remove = new Rect(body.center.x - actionWidth / 2f, body.yMax - 32, buttonWidth, 32);
        var change = new Rect(remove.xMax + gap, remove.y, buttonWidth, remove.height);
        var reroll = new Rect(change.xMax + gap, remove.y, buttonWidth, remove.height);
        var restock = new Rect(reroll.xMax + gap, reroll.y, restockWidth, reroll.height);
        Rect display = Rect.MinMaxRect(body.x, body.y, body.xMax, remove.y - 12);

        Vector2 mouse = Event.current.mousePosition;
        RelicDataSO hovered = null;
        Rect hoveredTile = default;
        for (int i = 0; i < stock.Length; i++)
        {
            Rect tile = OfferTile(display, i, stock.Length);
            DrawRelicOffer(tile, stock[i], i);
            if (tile.Contains(mouse))
            {
                hovered = stock[i];
                hoveredTile = tile;
            }
        }
        if (stock.Length == 0) GUI.Label(display, "No relics available.", offerName);

        DrawDeckServiceButton(remove, DeckEdit.Remove, stock.Length, buttonStyle, primaryStyle);
        DrawDeckServiceButton(change, DeckEdit.Change, stock.Length + 1, buttonStyle, primaryStyle);

        string rerollBlock = RerollBlock();
        if (DrawActionButton(reroll, $"Reroll · {game.State.RelicRerollPrice} G", rerollBlock == null,
            relicIndex == RerollIndex ? primaryStyle : buttonStyle))
            RerollOffers();
        if (relicIndex == RerollIndex) PlaytestMenuSkin.DrawFocus(reroll);
        int rounds = RoundsUntilRestock;
        CoreRoundFlowDemo.DrawBattlePanel(restock, plaque, border);
        DrawColoredLabel(restock, $"Free restock\nin {rounds} {(rounds == 1 ? "round" : "rounds")}",
            offerPrice, rounds == 1 ? gold : muted);

        if (Event.current.type != EventType.Repaint || relicToConfirm != null) return;
        Rect tooltipArea = Rect.MinMaxRect(body.x, body.y, body.xMax, remove.y - 4f);
        if (hovered != null)
        {
            string status = RelicBuyBlock(hovered);
            DrawHoverTooltip(tooltipArea, hoveredTile, hovered.EffectDescription, RelicNote(hovered, status));
        }
        else if (remove.Contains(mouse))
        {
            string note = DeckEditBlock(DeckEdit.Remove) ?? DeckEditNote(DeckEdit.Remove);
            DrawHoverTooltip(body, remove, "Remove one card from your run deck.", note);
        }
        else if (change.Contains(mouse))
        {
            string note = DeckEditBlock(DeckEdit.Change) ?? DeckEditNote(DeckEdit.Change);
            DrawHoverTooltip(body, change, "Change the suit or rank of one card.", note);
        }
        else if (reroll.Contains(mouse))
        {
            string note = rerollBlock ?? $"Each reroll adds {RunState.RelicRerollPriceStep} G until the automatic restock.";
            DrawHoverTooltip(body, reroll, "Draw new relic offers.", note);
        }
        else if (showFocusedTooltip && relicIndex < stock.Length)
        {
            RelicDataSO selected = stock[relicIndex];
            DrawHoverTooltip(tooltipArea, OfferTile(display, relicIndex, stock.Length), selected.EffectDescription,
                RelicNote(selected, RelicBuyBlock(selected)));
        }
    }

    private static Rect OfferTile(Rect display, int index, int count)
    {
        float rowWidth = Mathf.Min(850f, display.width);
        float width = (rowWidth - (OfferCount - 1) * OfferGap) / OfferCount;
        float height = Mathf.Min(154f, display.height * 0.60f);
        float offset = Mathf.Clamp((display.height - height) * 0.23f, 0f, Mathf.Max(0, display.height - height - 96f));
        float x = display.center.x - (count * (width + OfferGap) - OfferGap) / 2f;
        return new Rect(x + index * (width + OfferGap), display.y + offset, width, height);
    }

    private void DrawRelicOffer(Rect tile, RelicDataSO relic, int index)
    {
        if (GUI.Button(tile, GUIContent.none, GUIStyle.none))
        {
            SelectOption(index);
            RequestRelicPurchase(relic);
        }

        bool selected = index == relicIndex;
        bool unavailable = !CanOffer(relic) || game.State.IsRelicOfferSold(relic);
        var label = new Rect(tile.x, tile.yMax - 47, tile.width, 47);
        if (relic.Icon != null && Event.current.type == EventType.Repaint)
        {
            float size = Mathf.Min(tile.width * 0.65f, Mathf.Min(78f, tile.height - label.height - 9f));
            if (size > 0)
            {
                var icon = new Rect(tile.center.x - size / 2f, label.y - size - 6, size, size);
                Color previous = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.39f);
                PlaytestCodex.DrawRelicIcon(new Rect(icon.x + 3, icon.y + 5, icon.width, icon.height), relic.Icon);
                GUI.color = unavailable ? new Color(0.78f, 0.78f, 0.78f, 0.68f) : previous;
                PlaytestCodex.DrawRelicIcon(icon, relic.Icon);
                GUI.color = previous;
            }
        }

        CoreRoundFlowDemo.DrawBattlePanel(label, selected ? selectedPlaque : plaque, selected ? gold : border);
        offerName.fontSize = tile.width < 103 ? 12 : 14;
        PlaytestMenuSkin.DrawFittedLabel(new Rect(label.x + 4, label.y + 2, label.width - 8, 28),
            new GUIContent(relic.DisplayName), offerName);
        Color priceColor = unavailable ? muted : game.State.Gold >= relic.ShopPrice ? gold : warning;
        DrawColoredLabel(new Rect(label.x + 4, label.yMax - 18, label.width - 8, 17),
            $"{relic.ShopPrice} G", offerPrice, priceColor);
    }

    private string RelicBuyBlock(RelicDataSO relic)
    {
        if (game.State.IsQuestCompleted(relic)) return "Completed";
        if (!CanOffer(relic)) return "Owned";
        if (game.State.IsRelicOfferSold(relic)) return "Sold";
        int shortage = relic.ShopPrice - game.State.Gold;
        return shortage > 0 ? $"Need {shortage} more G" : null;
    }

    private string RelicNote(RelicDataSO relic, string status)
    {
        if (relic.Effect is QuestRelicEffectSO quest)
        {
            if (game.State.IsQuestCompleted(relic)) return $"Reward · {quest.RewardRelic?.DisplayName}";
            if (game.State.OwnsRelic(relic))
                return $"Quest progress · {game.State.GetQuestProgress(relic)}/{quest.RequiredWins}";
        }
        if (status != null) return status;

        string ownership = relic.OwnershipType switch
        {
            RelicOwnershipType.OneTime => "Single use",
            RelicOwnershipType.PermanentStackable => "Stackable",
            _ => ""
        };
        string timing = relic.Effect switch
        {
            SummonStatEffectSO when game.CurrentPhase == RoundPhase.BlackjackResolved => "Applies to this summon.",
            SummonStatEffectSO => "Applies from the next summon.",
            SuitSealEffectSO or CardRankEffectSO => "Card changes apply from the next deal.",
            _ => ""
        };
        return ownership.Length > 0 && timing.Length > 0 ? $"{ownership} · {timing}" : ownership + timing;
    }

    private string DeckEditNote(DeckEdit edit) =>
        $"{RemainingEdits(edit)}/{RunState.DeckEditLimit} remaining this round · Applies from the next deal.";

    private void DrawDeckServiceButton(Rect rect, DeckEdit edit, int index, PlaytestButton buttonStyle, PlaytestButton primaryStyle)
    {
        string name = edit == DeckEdit.Remove ? "Remove" : "Change";
        string label = RemainingEdits(edit) == 0 ? $"{name} · Limit" : $"{name} · {DeckEditPrice(edit)} G";
        if (DrawActionButton(rect, label, DeckEditBlock(edit) == null,
            relicIndex == index ? primaryStyle : buttonStyle))
        {
            SelectOption(index);
            BeginDeckEdit(edit);
        }
        if (relicIndex == index) PlaytestMenuSkin.DrawFocus(rect);
    }

    private static bool DrawActionButton(Rect rect, string label, bool available, PlaytestButton style)
    {
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && available;
        bool clicked = style.Draw(rect, label);
        GUI.enabled = enabled;
        return clicked;
    }

    private void DrawHoverTooltip(Rect bounds, Rect anchor, string effect, string note)
    {
        const float padding = 9f;
        float width = Mathf.Min(350f, bounds.width);
        float textWidth = width - 2f * padding;
        float effectHeight = description.CalcHeight(new GUIContent(effect), textWidth);
        float noteHeight = string.IsNullOrEmpty(note) ? 0 : smallLabel.CalcHeight(new GUIContent(note), textWidth) + 4;
        float height = effectHeight + noteHeight + 2f * padding;
        Rect tooltip = HoverTooltipRect(bounds, anchor, width, height);
        CoreRoundFlowDemo.DrawBattlePanel(tooltip, plaque, gold);
        GUI.Label(new Rect(tooltip.x + padding, tooltip.y + padding, textWidth, effectHeight), effect, description);
        if (noteHeight > 0)
            GUI.Label(new Rect(tooltip.x + padding, tooltip.y + padding + effectHeight + 4, textWidth, noteHeight - 4),
                note, smallLabel);
    }

    private static Rect HoverTooltipRect(Rect bounds, Rect anchor, float width, float height)
    {
        const float gap = 7f;
        float x = Mathf.Clamp(anchor.center.x - width / 2f, bounds.xMin, bounds.xMax - width);
        if (anchor.yMax + gap + height <= bounds.yMax)
            return new Rect(x, anchor.yMax + gap, width, height);
        if (anchor.yMin - gap - height >= bounds.yMin)
            return new Rect(x, anchor.yMin - gap - height, width, height);

        float y = Mathf.Clamp(anchor.center.y - height / 2f, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - height));
        if (anchor.xMax + gap + width <= bounds.xMax) return new Rect(anchor.xMax + gap, y, width, height);
        if (anchor.xMin - gap - width >= bounds.xMin) return new Rect(anchor.xMin - gap - width, y, width, height);
        return new Rect(x, Mathf.Max(bounds.yMin, bounds.yMax - height), width, height);
    }

    private void ChooseRelic(RelicDataSO relic)
    {
        if (RelicBuyBlock(relic) != null) return;

        RunState run = game.State;
        var candidates = relic.Effect switch
        {
            SuitSealEffectSO seal => run.PlayerDeck.Where(card => run.GetEffectiveSuit(card) != seal.TargetSuit),
            CardRankEffectSO rank => run.PlayerDeck.Where(card => run.TryPreviewRankChange(card, rank, out _)),
            _ => null
        };
        if (candidates == null)
        {
            Buy(relic);
            return;
        }

        pendingCardRelic = relic;
        eligibleCards = candidates.ToArray();
        FocusCards();
        feedback = eligibleCards.Length < RequiredCardCount ? "There are too few eligible cards." : null;
    }

    private void BeginDeckEdit(DeckEdit edit)
    {
        feedback = DeckEditBlock(edit);
        if (feedback != null) return;

        deckEdit = edit;
        eligibleCards = game.State.PlayerDeck.ToArray();
        FocusCards();
    }

    private void FocusCards()
    {
        cardIndex = 0;
        confirmFocused = CardChoiceCount == 0;
        revealFocus = true;
        deckScroll = Vector2.zero;
    }

    private int RemainingEdits(DeckEdit edit) => RunState.DeckEditLimit -
        (edit == DeckEdit.Remove ? game.State.CardRemovals : game.State.CardChanges);

    private int DeckEditPrice(DeckEdit edit) => edit == DeckEdit.Remove ? game.State.CardRemovalPrice : game.State.CardChangePrice;

    private string DeckEditBlock(DeckEdit edit)
    {
        if (RemainingEdits(edit) <= 0) return "Round limit reached";
        if (edit == DeckEdit.Remove && game.State.PlayerDeck.Count <= RunState.MinimumDeckSize)
            return $"Keep at least {RunState.MinimumDeckSize} cards";
        int shortage = DeckEditPrice(edit) - game.State.Gold;
        return shortage > 0 ? $"Need {shortage} more G" : null;
    }

    private static int CardColumns(float width) => Mathf.Clamp(Mathf.FloorToInt((width - ScrollbarWidth) / 101f), 1, 7);

    private void DrawCardSelection(Rect area, PlaytestButton primaryStyle, PlaytestCardArt cardArt)
    {
        string title = pendingCardRelic != null ? pendingCardRelic.DisplayName
            : deckEdit == DeckEdit.Remove ? "Remove card" : "Change card";
        string guidance = replacementFaces != null ? "Choose a new suit or rank for the selected card."
            : pendingCardRelic != null ? $"Choose {RequiredCardCount} cards. Changes apply next deal."
            : $"Choose one card. {RemainingEdits(deckEdit)} purchases left this round.";
        var hint = new Rect(area.x, area.y, Mathf.Min(area.width, 500f), 45);
        CoreRoundFlowDemo.DrawBattlePanel(hint, plaque, border);
        GUI.Label(new Rect(hint.x + 8, hint.y, hint.width - 16, 23), title, nameLabel);
        GUI.Label(new Rect(hint.x + 8, hint.y + 23, hint.width - 16, 19), guidance, smallLabel);

        var confirm = new Rect(area.xMax - 175, area.yMax - 33, 175, 33);
        Rect viewport = Rect.MinMaxRect(area.x, area.y + 49, area.xMax, confirm.y - 6);
        int columns = CardColumns(viewport.width);
        float gridWidth = viewport.width - ScrollbarWidth;
        float width = (gridWidth - CardGap * (columns - 1)) / columns;
        int rows = (CardChoiceCount + columns - 1) / columns;
        if (revealFocus && Event.current.type == EventType.Repaint)
        {
            if (!confirmFocused && CardChoiceCount > 0)
                PlaytestMenuSkin.RevealRow(CardTile(cardIndex, columns, width), viewport, ref deckScroll);
            revealFocus = false;
        }

        deckScroll = GUI.BeginScrollView(viewport, deckScroll, new Rect(0, 0, gridWidth, rows * (CardHeight + CardGap)), false, false);
        for (int i = 0; i < CardChoiceCount; i++)
        {
            Rect tile = CardTile(i, columns, width);
            bool selected = IsSelectedCard(i);
            bool focused = !confirmFocused && cardIndex == i;
            if (selected || focused) CoreRoundFlowDemo.DrawBattlePanel(tile, selected ? selectedPlaque : plaque, gold);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && (deckEdit != DeckEdit.None || selected || selectedCards.Count < RequiredCardCount);
            if (GUI.Button(tile, GUIContent.none, GUIStyle.none))
            {
                confirmFocused = false;
                ChooseCard(i);
            }
            GUI.enabled = enabled;
            DrawCardFace(cardArt, tile, i);
        }
        GUI.EndScrollView();

        string count = replacementFaces == null ? $"{selectedCards.Count}/{RequiredCardCount} selected"
            : cardIndex >= 0 && CardChoiceCount > 0 ? PreviewReplacement(cardIndex) : "No replacement available";
        GUI.Label(new Rect(area.x + 3, confirm.y + 7, area.width - confirm.width - 12, confirm.height - 7), count, smallLabel);
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && CanConfirmCards();
        string action = deckEdit switch
        {
            DeckEdit.Remove => $"Remove · {DeckEditPrice(deckEdit)} G",
            DeckEdit.Change when replacementFaces == null => "Choose new face",
            DeckEdit.Change => $"Change · {DeckEditPrice(deckEdit)} G",
            _ => $"Apply · {pendingCardRelic.ShopPrice} G"
        };
        bool confirmed = primaryStyle.Draw(confirm, action);
        GUI.enabled = wasEnabled;
        if (confirmFocused) PlaytestMenuSkin.DrawFocus(confirm);
        if (confirmed) ConfirmCards();
    }

    private static Rect CardTile(int index, int columns, float width) =>
        new Rect(index % columns * (width + CardGap), index / columns * (CardHeight + CardGap), width, CardHeight);

    private bool IsSelectedCard(int index) => replacementFaces != null ? index == cardIndex : selectedCards.Contains(eligibleCards[index]);

    private void DrawCardFace(PlaytestCardArt art, Rect tile, int index)
    {
        RunState run = game.State;
        Suit suit;
        Rank rank;
        string preview = "";
        if (replacementFaces != null)
        {
            (suit, rank) = replacementFaces[index];
            preview = $"{CoreRoundFlowDemo.FormatRank(rank)} {suit}";
        }
        else
        {
            CardInstance card = eligibleCards[index];
            suit = run.GetEffectiveSuit(card);
            rank = run.GetEffectiveRank(card);
            if (pendingCardRelic?.Effect is SuitSealEffectSO seal) preview = $"→ {seal.TargetSuit}";
            else if (pendingCardRelic?.Effect is CardRankEffectSO effect && run.TryPreviewRankChange(card, effect, out Rank changed))
                preview = $"{CoreRoundFlowDemo.FormatRank(rank)} → {CoreRoundFlowDemo.FormatRank(changed)}";
            else if (IsSelectedCard(index)) preview = "Selected";
        }

        art.Draw(new Rect(tile.x + 5, tile.y + 4, tile.width - 10, tile.height - 28), suit, rank, true, -1f, cardLabel);
        if (preview.Length > 0)
        {
            var caption = new Rect(tile.x + 4, tile.yMax - 24, tile.width - 8, 21);
            CoreRoundFlowDemo.DrawBattlePanel(caption, plaque, border);
            GUI.Label(caption, preview, cardLabel);
        }
    }

    private void ChooseCard(int index)
    {
        cardIndex = index;
        if (replacementFaces != null) return;

        CardInstance card = eligibleCards[index];
        if (deckEdit != DeckEdit.None && !selectedCards.Contains(card)) selectedCards.Clear();
        if (!selectedCards.Remove(card) && selectedCards.Count < RequiredCardCount) selectedCards.Add(card);
    }

    private string PreviewReplacement(int index)
    {
        CardInstance card = selectedCards[0];
        var (suit, rank) = replacementFaces[index];
        return $"{CoreRoundFlowDemo.FormatRank(game.State.GetEffectiveRank(card))} {game.State.GetEffectiveSuit(card)} → " +
            $"{CoreRoundFlowDemo.FormatRank(rank)} {suit}";
    }

    private bool CanConfirmCards() => replacementFaces != null ? replacementFaces.Length > 0 : selectedCards.Count == RequiredCardCount;

    private void ConfirmCards()
    {
        if (!CanConfirmCards()) return;
        if (pendingCardRelic != null)
        {
            Buy(pendingCardRelic);
            return;
        }

        RunState run = game.State;
        CardInstance card = selectedCards[0];
        if (!game.IsRelicShopOpen || !game.CanOpenRelicShop || game.IsDeckViewOpen || DeckEditBlock(deckEdit) != null)
        {
            feedback = "This purchase is unavailable.";
            return;
        }

        if (deckEdit == DeckEdit.Change && replacementFaces == null)
        {
            replacementFaces = (from Suit suit in Enum.GetValues(typeof(Suit)) from Rank rank in Enum.GetValues(typeof(Rank))
                where run.CanChangeCard(card, suit, rank) select (suit, rank)).ToArray();
            FocusCards();
            feedback = replacementFaces.Length == 0 ? "No replacement available." : null;
            return;
        }

        string result = deckEdit == DeckEdit.Remove ? "Card removed from the run deck."
            : $"Card changed · {PreviewReplacement(cardIndex)}";
        bool purchased = deckEdit == DeckEdit.Remove ? run.TryRemoveShopCard(card)
            : run.TryChangeShopCard(card, replacementFaces[cardIndex].Suit, replacementFaces[cardIndex].Rank);
        if (purchased) ClearCardSelection();
        feedback = purchased ? result : "Purchase failed. Check your gold and card selection.";
    }

    private void Buy(RelicDataSO relic)
    {
        if (game.TryBuyRelic(relic, selectedCards))
        {
            ClearCardSelection();
            feedback = $"Purchased {relic.DisplayName}";
        }
        else
        {
            feedback = "Purchase failed. Check your gold and card selection.";
        }
    }

    private static void DrawColoredLabel(Rect rect, string text, GUIStyle style, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.Label(rect, text, style);
        GUI.color = previous;
    }

    private void PrepareStyles()
    {
        if (description != null) return;

        string[] installedFonts = Font.GetOSInstalledFontNames();
        string fontName = new[] { "Malgun Gothic", "맑은 고딕", "Noto Sans CJK KR", "Apple SD Gothic Neo" }
            .FirstOrDefault(installedFonts.Contains);
        Font font = fontName == null ? GUI.skin.font : Font.CreateDynamicFontFromOSFont(fontName, 14);
        description = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 14,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
        nameLabel = new GUIStyle(description) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        smallLabel = new GUIStyle(description) { fontSize = 12, normal = { textColor = muted } };
        cardLabel = new GUIStyle(smallLabel)
        {
            alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white }, wordWrap = false
        };
        offerName = new GUIStyle(nameLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        offerPrice = new GUIStyle(cardLabel) { fontStyle = FontStyle.Bold };
        heading = new GUIStyle(nameLabel) { fontSize = 21 };
    }
}
