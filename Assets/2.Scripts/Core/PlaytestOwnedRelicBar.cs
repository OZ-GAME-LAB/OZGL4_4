using System;
using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

internal sealed class PlaytestOwnedRelicBar
{
    internal const float Bottom = 84f;
    private const float Inset = 16f;
    private const float LabelWidth = 62f;
    private const float Gap = 7f;
    private static readonly Color fill = new Color32(32, 24, 25, 250);
    private static readonly Color border = new Color32(121, 94, 62, 255);
    private static readonly Color gold = new Color32(248, 204, 118, 255);
    private static readonly Color tileFill = new Color32(18, 15, 20, 255);

    private readonly List<RelicDataSO> previousRelics = new();
    private (RelicDataSO Relic, int Count)[] entries = Array.Empty<(RelicDataSO, int)>();
    private GUIStyle labelStyle;
    private GUIStyle countStyle;
    private GUIStyle tooltipTitle;

    internal void Draw(RunState run, GUIStyle label, Rect shelf, bool allowHover)
    {
        if (Event.current.type != EventType.Repaint) return;

        Refresh(run.OwnedRelics);
        labelStyle ??= new GUIStyle(label)
        {
            alignment = TextAnchor.MiddleLeft, fontSize = 11, fontStyle = FontStyle.Bold,
            wordWrap = false, normal = { textColor = new Color32(204, 181, 159, 255) }
        };
        countStyle ??= new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, normal = { textColor = gold } };
        tooltipTitle ??= new GUIStyle(labelStyle) { fontSize = 15, wordWrap = true, normal = { textColor = gold } };

        float itemsLeft = shelf.x + Inset + LabelWidth;
        float right = shelf.xMax - Inset;
        float size = Mathf.Min(32f, (right - itemsLeft + Gap) / Mathf.Max(1, entries.Length) - Gap);
        if (size <= 0f) return;

        GUI.Label(new Rect(shelf.x + Inset, shelf.y, LabelWidth - 8f, shelf.height), "RELICS", labelStyle);
        if (entries.Length == 0)
            GUI.Label(new Rect(itemsLeft, shelf.y, 22f, shelf.height), "—", labelStyle);

        Vector2 pointer = Event.current.mousePosition;
        int hoveredIndex = -1;
        Rect hoveredTile = default;
        for (int i = 0; i < entries.Length; i++)
        {
            var (relic, count) = entries[i];
            var tile = new Rect(itemsLeft + i * (size + Gap), shelf.center.y - size / 2f, size, size);
            bool hovered = allowHover && tile.Contains(pointer);
            if (hovered) CoreRoundFlowDemo.DrawBattlePanel(tile, tileFill, gold);
            if (relic.Icon != null && size > 4f)
                PlaytestCodex.DrawRelicIcon(new Rect(tile.x + 2f, tile.y + 2f, size - 4f, size - 4f), relic.Icon);
            if (relic.OwnershipType == RelicOwnershipType.PermanentStackable)
                DrawCount(tile, count);

            if (!hovered) continue;
            hoveredIndex = i;
            hoveredTile = tile;
        }

        if (hoveredIndex >= 0)
        {
            var (relic, count) = entries[hoveredIndex];
            DrawTooltip(hoveredTile, relic, count, label, shelf.x + Inset, right);
        }
    }

    private void Refresh(IReadOnlyList<RelicDataSO> relics)
    {
        if (previousRelics.Count == relics.Count && previousRelics.SequenceEqual(relics)) return;

        previousRelics.Clear();
        previousRelics.AddRange(relics);
        entries = previousRelics.GroupBy(relic => relic.RelicId)
            .Select(group => (group.First(), group.Count())).ToArray();
    }

    private void DrawCount(Rect tile, int count)
    {
        string text = $"×{count}";
        countStyle.fontSize = Mathf.Clamp(Mathf.FloorToInt(tile.width * 0.42f), 8, 11);
        float width = Mathf.Min(tile.width, countStyle.CalcSize(new GUIContent(text)).x + 2f);
        float height = Mathf.Min(tile.height, 13f);
        var badge = new Rect(tile.xMax - width, tile.yMax - height, width, height);
        CoreRoundFlowDemo.DrawBattlePanel(badge, tileFill, border);
        GUI.Label(badge, text, countStyle);
    }

    private void DrawTooltip(Rect tile, RelicDataSO relic, int count, GUIStyle label, float left, float right)
    {
        const float padding = 10f;
        const float textGap = 3f;
        float width = Mathf.Min(340f, right - left);
        float textWidth = width - 2 * padding;
        string title = relic.OwnershipType == RelicOwnershipType.PermanentStackable
            ? $"{relic.DisplayName}  ×{count}" : relic.DisplayName;
        float titleHeight = tooltipTitle.CalcHeight(new GUIContent(title), textWidth);
        float effectHeight = label.CalcHeight(new GUIContent(relic.EffectDescription), textWidth);
        float x = Mathf.Clamp(tile.center.x - width / 2f, left, right - width);
        var tooltip = new Rect(x, tile.yMax + 8f, width, 2 * padding + titleHeight + textGap + effectHeight);
        CoreRoundFlowDemo.DrawBattlePanel(tooltip, fill, gold);
        GUI.Label(new Rect(x + padding, tooltip.y + padding, textWidth, titleHeight), title, tooltipTitle);
        GUI.Label(new Rect(x + padding, tooltip.y + padding + titleHeight + textGap, textWidth, effectHeight),
            relic.EffectDescription, label);
    }
}
