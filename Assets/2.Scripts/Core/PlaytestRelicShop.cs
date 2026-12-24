using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

internal sealed class PlaytestRelicShop
{
    private readonly GameManager game;
    private readonly RelicDataSO[] relics;
    private readonly List<CardInstance> selectedCards = new List<CardInstance>();
    private RelicDataSO pendingCardRelic;
    private CardInstance[] eligibleCards = Array.Empty<CardInstance>();
    private int relicIndex;
    private int cardIndex;
    private bool confirmFocused;
    private bool revealFocus;
    private Vector2 shopScroll;
    private Vector2 deckScroll;
    private string feedback;
    private GUIStyle heading;
    private GUIStyle nameLabel;
    private GUIStyle description;

    private int RequiredCardCount => pendingCardRelic.Effect is CardRankEffectSO
        ? CardRankRelics.RequiredCardCount
        : SuitSealRelic.RequiredCardCount;

    public PlaytestRelicShop(GameManager game)
    {
        this.game = game;
        relics = Resources.LoadAll<RelicDataSO>("Relics")
            .Where(relic => relic.Effect is SummonStatEffectSO or SuitSealEffectSO or CardRankEffectSO or QuestRelicEffectSO)
            .OrderBy(relic => relic.ShopPrice).ThenBy(relic => relic.RelicId).ToArray();
    }

    public void Open()
    {
        revealFocus |= game.TryOpenRelicShop();
    }

    public void Reset()
    {
        pendingCardRelic = null;
        selectedCards.Clear();
        eligibleCards = Array.Empty<CardInstance>();
        relicIndex = 0;
        shopScroll = Vector2.zero;
        feedback = null;
    }

    public void GoBack()
    {
        if (pendingCardRelic != null)
        {
            pendingCardRelic = null;
            selectedCards.Clear();
            eligibleCards = Array.Empty<CardInstance>();
            revealFocus = true;
            feedback = null;
            return;
        }

        game.CloseRelicShop();
    }

    internal bool Navigate(Vector2Int direction, bool confirm, bool back)
    {
        if (back)
        {
            GoBack();
            return false;
        }

        if (pendingCardRelic == null)
        {
            if (relics.Length == 0) return false;

            int next = Mathf.Clamp(relicIndex + direction.y, 0, relics.Length - 1);
            bool focusMoved = next != relicIndex;
            revealFocus |= focusMoved;
            relicIndex = next;
            if (confirm) ChooseRelic(relics[relicIndex]);
            return focusMoved && !confirm;
        }

        bool wasConfirmFocused = confirmFocused;
        int previousCardIndex = cardIndex;
        if (confirmFocused)
        {
            if (direction.y < 0 && eligibleCards.Length > 0)
            {
                confirmFocused = false;
                revealFocus = true;
            }
        }
        else if (eligibleCards.Length > 0)
        {
            int columns = CardColumns(Mathf.Min(Screen.width - 24, 720));
            int last = eligibleCards.Length - 1;
            int row = cardIndex / columns;
            if (direction.y > 0 && row == last / columns)
            {
                confirmFocused = true;
            }
            else if (direction != Vector2Int.zero)
            {
                int next = direction.x != 0
                    ? cardIndex + direction.x
                    : cardIndex + direction.y * columns;
                next = Mathf.Clamp(next, 0, last);
                revealFocus |= next != cardIndex;
                cardIndex = next;
            }
        }

        if (!confirm) return wasConfirmFocused != confirmFocused || previousCardIndex != cardIndex;
        if (confirmFocused)
        {
            if (selectedCards.Count == RequiredCardCount) Buy(pendingCardRelic);
        }
        else if (eligibleCards.Length > 0)
        {
            ToggleCard(eligibleCards[cardIndex]);
        }
        return false;
    }

    public void Draw(GUIStyle panelStyle, GUIStyle buttonStyle, GUIStyle primaryStyle)
    {
        PrepareStyles();
        Rect panel = CoreRoundFlowDemo.DrawOverlayPanel(720, 680, panelStyle);

        GUILayout.BeginArea(new Rect(panel.x + 14, panel.y + 12, panel.width - 28, panel.height - 24));
        bool choosingCards = pendingCardRelic != null;
        GUILayout.BeginHorizontal();
        GUILayout.Label(choosingCards ? "Choose cards" : "Relic Shop", heading);
        GUILayout.FlexibleSpace();
        GUILayout.Label($"{game.State.Gold} G", nameLabel);
        bool goBack = GUILayout.Button(choosingCards ? "Back (Esc)" : "Close (Esc)", buttonStyle,
            GUILayout.Width(131), GUILayout.Height(30));
        GUILayout.EndHorizontal();
        GUILayout.Space(8);

        if (choosingCards)
        {
            DrawCardSelection(panel.width, buttonStyle, primaryStyle);
        }
        else
        {
            DrawRelics(panelStyle, buttonStyle);
        }

        if (!string.IsNullOrEmpty(feedback))
        {
            GUILayout.Label(feedback, description);
        }
        GUILayout.EndArea();

        if (goBack)
        {
            GoBack();
        }
    }

    private void DrawRelics(GUIStyle panelStyle, GUIStyle buttonStyle)
    {
        string timing = game.CurrentPhase == RoundPhase.BlackjackResolved
            ? "Stat bonuses apply from this summon."
            : "Stat bonuses apply from the next summon.";
        GUILayout.Label("↑ / ↓  Choose relic   ·   Enter  Buy or choose cards", description);
        GUILayout.Label($"Owned {game.State.OwnedRelics.Count}/{relics.Length}  |  {timing} Suit and rank changes take effect next deal.", description);
        shopScroll = GUILayout.BeginScrollView(shopScroll);
        int chosenIndex = -1;
        Rect focusedRow = default;
        for (int i = 0; i < relics.Length; i++)
        {
            RelicDataSO relic = relics[i];
            RunState run = game.State;
            bool owned = run.OwnsRelic(relic);
            bool completed = run.IsQuestCompleted(relic);
            bool canAfford = game.State.Gold >= relic.ShopPrice;
            GUILayout.BeginVertical(panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(relic.DisplayName, nameLabel);
            GUILayout.FlexibleSpace();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !owned && !completed && canAfford;
            string action = completed ? "Completed"
                : owned ? "Owned" : canAfford ? $"Buy {relic.ShopPrice} G" : $"Need {relic.ShopPrice} G";
            if (GUILayout.Button(action, buttonStyle, GUILayout.Width(131), GUILayout.Height(30)))
            {
                chosenIndex = i;
            }
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            GUILayout.Label(relic.EffectDescription, description);
            if (relic.Effect is QuestRelicEffectSO quest && (owned || completed))
            {
                string progress = completed ? $"Reward: {quest.RewardRelic.DisplayName}"
                    : $"Quest progress: {run.GetQuestProgress(relic)}/{quest.RequiredWins}";
                GUILayout.Label(progress, description);
            }
            GUILayout.EndVertical();
            if (i == relicIndex && Event.current.type == EventType.Repaint)
            {
                focusedRow = GUILayoutUtility.GetLastRect();
                PlaytestMenuSkin.DrawFocus(focusedRow);
            }
        }
        if (relics.Length == 0)
        {
            GUILayout.Label("No relic assets were found.", description);
        }
        GUILayout.EndScrollView();
        RevealSelection(focusedRow, ref shopScroll);

        if (chosenIndex >= 0)
        {
            relicIndex = chosenIndex;
            ChooseRelic(relics[chosenIndex]);
        }
    }

    private void ChooseRelic(RelicDataSO relic)
    {
        RunState run = game.State;
        if (run.OwnsRelic(relic) || run.IsQuestCompleted(relic) || run.Gold < relic.ShopPrice) return;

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
        cardIndex = 0;
        confirmFocused = eligibleCards.Length == 0;
        revealFocus = false;
        deckScroll = Vector2.zero;
        feedback = eligibleCards.Length < RequiredCardCount ? "There are too few eligible cards." : null;
    }

    private int CardColumns(float width)
    {
        int cardWidth = pendingCardRelic.Effect is CardRankEffectSO ? 150 : 120;
        return Mathf.Clamp(Mathf.FloorToInt((width - 64) / cardWidth), 1, 5);
    }

    private void DrawCardSelection(float width, GUIStyle buttonStyle, GUIStyle primaryStyle)
    {
        RunState run = game.State;
        int requiredCards = RequiredCardCount;
        string instruction = pendingCardRelic.Effect is SuitSealEffectSO seal
            ? $"Select {requiredCards} cards to change to {seal.TargetSuit} from the next deal."
            : $"Select {requiredCards} cards. New ranks apply from the next deal.";
        GUILayout.Label(pendingCardRelic.DisplayName, nameLabel);
        GUILayout.Label(instruction, description);
        GUILayout.Label("Arrows  Choose card   ·   Enter  Toggle   ·   ↓ from last row  Confirm", description);
        deckScroll = GUILayout.BeginScrollView(deckScroll);
        int columns = CardColumns(width);
        Rect focusedRow = default;
        for (int first = 0; first < eligibleCards.Length; first += columns)
        {
            GUILayout.BeginHorizontal();
            int end = Mathf.Min(first + columns, eligibleCards.Length);
            for (int i = first; i < end; i++)
            {
                CardInstance card = eligibleCards[i];
                bool selected = selectedCards.Contains(card);
                string rank = CoreRoundFlowDemo.FormatRank(run.GetEffectiveRank(card));
                if (pendingCardRelic.Effect is CardRankEffectSO effect && run.TryPreviewRankChange(card, effect, out Rank changed))
                {
                    rank = $"{rank} → {CoreRoundFlowDemo.FormatRank(changed)}";
                }
                string label = $"{(selected ? "+ " : "")}{rank} {run.GetEffectiveSuit(card)}";
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && (selected || selectedCards.Count < requiredCards);
                if (GUILayout.Button(label, selected ? primaryStyle : buttonStyle,
                    GUILayout.Width((width - 64) / columns - 5), GUILayout.Height(29)))
                {
                    cardIndex = i;
                    confirmFocused = false;
                    ToggleCard(card);
                }
                GUI.enabled = enabled;
                if (!confirmFocused && i == cardIndex && Event.current.type == EventType.Repaint)
                {
                    focusedRow = GUILayoutUtility.GetLastRect();
                    PlaytestMenuSkin.DrawFocus(focusedRow);
                }
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        RevealSelection(focusedRow, ref deckScroll);

        GUILayout.BeginHorizontal();
        GUILayout.Label($"{selectedCards.Count}/{requiredCards} selected", description);
        GUILayout.FlexibleSpace();
        bool canConfirm = GUI.enabled;
        GUI.enabled = canConfirm && selectedCards.Count == requiredCards;
        bool confirm = GUILayout.Button($"Confirm {pendingCardRelic.ShopPrice} G", primaryStyle,
            GUILayout.Width(160), GUILayout.Height(32));
        GUI.enabled = canConfirm;
        if (confirmFocused && Event.current.type == EventType.Repaint)
        {
            PlaytestMenuSkin.DrawFocus(GUILayoutUtility.GetLastRect());
        }
        GUILayout.EndHorizontal();
        if (confirm)
        {
            Buy(pendingCardRelic);
        }
    }

    private void ToggleCard(CardInstance card)
    {
        if (!selectedCards.Remove(card) && selectedCards.Count < RequiredCardCount)
        {
            selectedCards.Add(card);
        }
    }

    private void RevealSelection(Rect row, ref Vector2 scroll)
    {
        if (!revealFocus || Event.current.type != EventType.Repaint) return;

        PlaytestMenuSkin.RevealRow(row, GUILayoutUtility.GetLastRect(), ref scroll);
        revealFocus = false;
    }

    private void Buy(RelicDataSO relic)
    {
        if (game.TryBuyRelic(relic, selectedCards))
        {
            pendingCardRelic = null;
            selectedCards.Clear();
            eligibleCards = Array.Empty<CardInstance>();
            feedback = $"Purchased {relic.DisplayName}";
        }
        else
        {
            feedback = "Purchase failed. Check your gold and card selection.";
        }
    }

    private void PrepareStyles()
    {
        if (description != null)
        {
            return;
        }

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
        nameLabel = new GUIStyle(description) { fontStyle = FontStyle.Bold };
        heading = new GUIStyle(nameLabel) { fontSize = 20 };
    }
}
