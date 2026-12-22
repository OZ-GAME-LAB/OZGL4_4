using System;
using System.Linq;
using UnityEngine;

internal sealed class PlaytestDeckView
{
    private static readonly Suit[] suits = (Suit[])Enum.GetValues(typeof(Suit));
    private (Suit Suit, CardInstance[] Cards)[] suitGroups;
    private int cardCount;
    private Vector2 scroll;
    private GUIStyle rankStyle;
    private GUIStyle changedSuitStyle;

    public void Open(RunState run)
    {
        var cardsBySuit = run.PlayerDeck.OrderBy(card => card.Data.Rank).ToLookup(run.GetEffectiveSuit);
        suitGroups = suits.Select(suit => (suit, cardsBySuit[suit].ToArray())).ToArray();
        cardCount = run.PlayerDeck.Count;
        scroll = Vector2.zero;
    }

    internal void Scroll(int direction) => scroll.y = Mathf.Max(0, scroll.y + direction * 64f);

    public void Draw(GUIStyle label, GUIStyle heading, GUIStyle panelStyle, PlaytestCardArt cardArt)
    {
        rankStyle ??= new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
        changedSuitStyle ??= new GUIStyle(label)
        {
            alignment = TextAnchor.MiddleCenter, fontSize = 11, normal = { textColor = new Color(1f, 0.83f, 0.51f) }
        };

        Rect panel = CoreRoundFlowDemo.DrawOverlayPanel(720, 650, panelStyle);
        GUILayout.BeginArea(new Rect(panel.x + 14, panel.y + 12, panel.width - 28, panel.height - 24));
        GUILayout.BeginHorizontal();
        GUILayout.Label("Run Deck", heading);
        GUILayout.FlexibleSpace();
        GUILayout.Label($"{cardCount} cards", label);
        GUILayout.EndHorizontal();
        GUILayout.Label("↑ / ↓  Scroll   ·   Esc  Back", label);
        GUILayout.Space(8);

        scroll = GUILayout.BeginScrollView(scroll);
        float gridWidth = panel.width - 52;
        int columns = Mathf.Clamp(Mathf.FloorToInt(gridWidth / 78), 1, 8);
        float cardWidth = gridWidth / columns - 5;
        foreach (var (suit, cards) in suitGroups)
        {
            DrawSuit(suit, cards, columns, cardWidth, label, cardArt);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawSuit(Suit suit, CardInstance[] cards, int columns, float width, GUIStyle label, PlaytestCardArt cardArt)
    {
        GUILayout.Label($"{suit}   ·   {cards.Length}", label);
        for (int first = 0; first < cards.Length; first += columns)
        {
            GUILayout.BeginHorizontal();
            int end = Mathf.Min(first + columns, cards.Length);
            for (int i = first; i < end; i++)
            {
                CardInstance card = cards[i];
                GUILayout.BeginVertical(GUILayout.Width(width));
                Rect face = GUILayoutUtility.GetRect(width, width * 1.36f, GUILayout.ExpandWidth(false));
                cardArt.Draw(face, suit, card.Data.Rank, true, -1f, rankStyle);
                GUILayout.Label(card.Data.Suit != suit ? $"from {card.Data.Suit}" : " ", changedSuitStyle);
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(8);
    }
}
