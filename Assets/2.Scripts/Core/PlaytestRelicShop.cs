using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

internal sealed class PlaytestRelicShop
{
    private readonly GameManager game;
    private readonly RelicDataSO[] relics;
    private readonly List<CardInstance> selectedCards = new List<CardInstance>();
    private RelicDataSO pendingSeal;
    private Vector2 shopScroll;
    private Vector2 deckScroll;
    private string feedback;
    private GUIStyle heading;
    private GUIStyle nameLabel;
    private GUIStyle description;

    public PlaytestRelicShop(GameManager game)
    {
        this.game = game;
        relics = Resources.LoadAll<RelicDataSO>("Relics")
            .Where(relic => relic.Effect is SummonStatEffectSO or SuitSealEffectSO)
            .OrderBy(relic => relic.ShopPrice).ThenBy(relic => relic.RelicId).ToArray();
    }

    public void Open()
    {
        game.TryOpenRelicShop();
    }

    public void Reset()
    {
        pendingSeal = null;
        selectedCards.Clear();
        shopScroll = Vector2.zero;
        feedback = null;
    }

    public void GoBack()
    {
        if (pendingSeal != null)
        {
            pendingSeal = null;
            selectedCards.Clear();
            feedback = null;
            return;
        }

        game.CloseRelicShop();
    }

    public void Draw(GUIStyle panelStyle, GUIStyle buttonStyle, GUIStyle primaryStyle)
    {
        PrepareStyles();
        Rect panel = CoreRoundFlowDemo.DrawOverlayPanel(720, 680, panelStyle);

        GUILayout.BeginArea(new Rect(panel.x + 14, panel.y + 12, panel.width - 28, panel.height - 24));
        bool choosingCards = pendingSeal != null;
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
            DrawCardSelection((SuitSealEffectSO)pendingSeal.Effect, panel.width, buttonStyle, primaryStyle);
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
        GUILayout.Label($"Owned {game.State.OwnedRelics.Count}/{relics.Length}  |  {timing} Suit changes take effect next deal.", description);
        shopScroll = GUILayout.BeginScrollView(shopScroll);
        RelicDataSO chosenRelic = null;
        foreach (RelicDataSO relic in relics)
        {
            bool owned = game.State.OwnsRelic(relic);
            bool canAfford = game.State.Gold >= relic.ShopPrice;
            GUILayout.BeginVertical(panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(relic.DisplayName, nameLabel);
            GUILayout.FlexibleSpace();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !owned && canAfford;
            string action = owned ? "Owned" : canAfford ? $"Buy {relic.ShopPrice} G" : $"Need {relic.ShopPrice} G";
            if (GUILayout.Button(action, buttonStyle, GUILayout.Width(131), GUILayout.Height(30)))
            {
                chosenRelic = relic;
            }
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            GUILayout.Label(relic.EffectDescription, description);
            GUILayout.EndVertical();
        }
        if (relics.Length == 0)
        {
            GUILayout.Label("No relic assets were found.", description);
        }
        GUILayout.EndScrollView();

        if (chosenRelic != null)
        {
            if (chosenRelic.Effect is SuitSealEffectSO)
            {
                pendingSeal = chosenRelic;
                deckScroll = Vector2.zero;
                feedback = null;
            }
            else
            {
                Buy(chosenRelic);
            }
        }
    }

    private void DrawCardSelection(SuitSealEffectSO seal, float width, GUIStyle buttonStyle, GUIStyle primaryStyle)
    {
        int requiredCards = SuitSealRelic.RequiredCardCount;
        GUILayout.Label(pendingSeal.DisplayName, nameLabel);
        GUILayout.Label($"Select {requiredCards} cards to change to {seal.TargetSuit} from the next deal.", description);
        deckScroll = GUILayout.BeginScrollView(deckScroll);
        int columns = Mathf.Clamp(Mathf.FloorToInt((width - 64) / 120), 1, 5);
        CardInstance[] eligibleCards = game.State.PlayerDeck
            .Where(card => game.State.GetEffectiveSuit(card) != seal.TargetSuit).ToArray();
        for (int first = 0; first < eligibleCards.Length; first += columns)
        {
            GUILayout.BeginHorizontal();
            int end = Mathf.Min(first + columns, eligibleCards.Length);
            for (int i = first; i < end; i++)
            {
                CardInstance card = eligibleCards[i];
                bool selected = selectedCards.Contains(card);
                string label = $"{(selected ? "+ " : "")}{CoreRoundFlowDemo.FormatRank(card.Data.Rank)} {game.State.GetEffectiveSuit(card)}";
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && (selected || selectedCards.Count < requiredCards);
                if (GUILayout.Button(label, selected ? primaryStyle : buttonStyle,
                    GUILayout.Width((width - 64) / columns - 5), GUILayout.Height(29)))
                {
                    if (selected)
                    {
                        selectedCards.Remove(card);
                    }
                    else
                    {
                        selectedCards.Add(card);
                    }
                }
                GUI.enabled = enabled;
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"{selectedCards.Count}/{requiredCards} selected", description);
        GUILayout.FlexibleSpace();
        bool canConfirm = GUI.enabled;
        GUI.enabled = canConfirm && selectedCards.Count == requiredCards;
        bool confirm = GUILayout.Button($"Confirm {pendingSeal.ShopPrice} G", primaryStyle,
            GUILayout.Width(160), GUILayout.Height(32));
        GUI.enabled = canConfirm;
        GUILayout.EndHorizontal();
        if (confirm)
        {
            Buy(pendingSeal);
        }
    }

    private void Buy(RelicDataSO relic)
    {
        if (game.TryBuyRelic(relic, selectedCards))
        {
            pendingSeal = null;
            selectedCards.Clear();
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
