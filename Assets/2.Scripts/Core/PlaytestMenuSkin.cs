using UnityEngine;

internal sealed class PlaytestMenuSkin
{
    internal GUIStyle LobbyPanel { get; }
    internal GUIStyle CodexPanel { get; }
    internal GUIStyle CodexEntry { get; }
    internal PlaytestButton LobbyButton { get; }
    internal PlaytestButton FocusedLobbyButton { get; }
    internal PlaytestButton ExitButton { get; }
    internal PlaytestButton FocusedExitButton { get; }
    internal PlaytestButton CodexButton { get; }
    internal PlaytestButton SelectedCodexTab { get; }

    internal PlaytestMenuSkin(Font font)
    {
        LobbyPanel = Panel("F_UI_Panel_O_1", 25);
        CodexPanel = Panel("F_UI_Panel_Q_1", 25);
        CodexEntry = Panel("F_UI_Panel_A", 9);
        CodexEntry.padding = new RectOffset(14, 14, 10, 10);

        LobbyButton = Button(font, "B", 1, 18);
        FocusedLobbyButton = Button(font, "B", 4, 18, highlighted: true);
        ExitButton = Button(font, "B", 2, 18);
        FocusedExitButton = Button(font, "B", 2, 18, highlighted: true);
        CodexButton = Button(font, "A", 1, 15);
        SelectedCodexTab = Button(font, "A", 3, 15, highlighted: true);
    }

    internal static GUIStyle Panel(string name, int edge)
    {
        var style = new GUIStyle(GUI.skin.box);
        Texture2D texture = Resources.Load<Texture2D>(PlaytestCardArt.PixelQuest + "Panels/Panels/" + name);
        if (texture != null)
        {
            style.border = new RectOffset(edge, edge, edge, edge);
            style.normal.background = texture;
        }
        return style;
    }

    internal static PlaytestButton Button(Font font, string series, int variant, int size, bool highlighted = false) =>
        new PlaytestButton(font, series, variant, size, highlighted);

    internal static void DrawFittedLabel(Rect area, GUIContent content, GUIStyle style)
    {
        if (area.width <= 0f || area.height <= 0f) return;

        int originalSize = style.fontSize;
        Vector2 measured = style.CalcSize(content);
        float scale = Mathf.Min(area.width / Mathf.Max(1f, measured.x), area.height / Mathf.Max(1f, measured.y));
        if (scale < 1f)
        {
            style.fontSize = Mathf.Clamp(Mathf.FloorToInt(originalSize * scale), 8, originalSize);
        }
        GUI.Label(area, content, style);
        style.fontSize = originalSize;
    }

    internal static void DrawFocus(Rect area)
    {
        if (Event.current.type != EventType.Repaint) return;

        const float edge = 2f;
        Color previous = GUI.color;
        GUI.color = new Color(1f, 0.80f, 0.37f);
        GUI.DrawTexture(new Rect(area.x, area.y, area.width, edge), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(area.x, area.yMax - edge, area.width, edge), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(area.x, area.y, edge, area.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(area.xMax - edge, area.y, edge, area.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    internal static void RevealRow(Rect row, Rect viewport, ref Vector2 scroll)
    {
        if (row.height <= 0 || viewport.height <= 0) return;

        float top = Mathf.Max(0, row.yMin);
        float bottom = Mathf.Clamp(row.yMax - viewport.height, 0, top);
        scroll.y = Mathf.Clamp(scroll.y, bottom, top);
    }
}
