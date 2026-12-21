using UnityEngine;

internal sealed class PlaytestMenuSkin
{
    private static readonly Color lightText = new Color(1f, 0.95f, 0.86f);
    private static readonly Color darkText = new Color(0.17f, 0.10f, 0.09f);

    internal GUIStyle LobbyPanel { get; }
    internal GUIStyle CodexPanel { get; }
    internal GUIStyle CodexEntry { get; }
    internal GUIStyle NewGameButton { get; }
    internal GUIStyle LobbyButton { get; }
    internal GUIStyle ExitButton { get; }
    internal GUIStyle CodexButton { get; }
    internal GUIStyle SelectedCodexTab { get; }

    internal PlaytestMenuSkin(Font font)
    {
        LobbyPanel = Panel("F_UI_Panel_O_1", 25);
        CodexPanel = Panel("F_UI_Panel_Q_1", 25);
        CodexEntry = Panel("F_UI_Panel_A", 9);
        CodexEntry.padding = new RectOffset(14, 14, 10, 10);

        NewGameButton = Button(font, "B", 4, 19, highlighted: true);
        LobbyButton = Button(font, "B", 1, 18);
        ExitButton = Button(font, "B", 2, 18);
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

    internal static GUIStyle Button(Font font, string series, int variant, int size, bool highlighted = false)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            font = font,
            fontSize = size,
            fontStyle = FontStyle.Bold
        };

        string path = PlaytestCardArt.PixelQuest + $"Menu Buttons And Switch/Menu Buttons/Buttons {series}/Button{series}";
        Texture2D idle = Resources.Load<Texture2D>(path + "_Idle");
        if (idle != null)
        {
            Texture2D hover = Resources.Load<Texture2D>(path + $"{variant}_Hoover") ?? idle;
            Texture2D pressed = Resources.Load<Texture2D>(path + $"{variant}_Pressed");
            // Leave the ornaments and transparent outer margins at their source width.
            style.border = new RectOffset(35, 35, 9, 9);
            style.normal.background = highlighted ? pressed ?? idle : idle;
            style.normal.textColor = highlighted && pressed != null ? darkText : lightText;
            style.hover.background = highlighted ? pressed ?? hover : hover;
            style.hover.textColor = style.normal.textColor;
            style.active.background = pressed ?? hover;
            style.active.textColor = pressed != null ? darkText : lightText;
        }
        return style;
    }
}
