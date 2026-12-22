using UnityEngine;

internal sealed class PlaytestLobby
{
    private enum MenuChoice { NewGame, Codex, Exit }

    private static readonly Color gold = new Color(0.94f, 0.76f, 0.48f);
    private static readonly Color ink = new Color(0.94f, 0.93f, 0.85f);
    private readonly PlaytestCodex codex = new PlaytestCodex();
    private PlaytestMenuSkin skin;
    private GUIStyle menuStyle;
    private GUIStyle titleStyle;
    private GUIStyle cardLabel;
    private GUIStyle statusStyle;
    private MenuChoice menuChoice;

    private bool IsCodexOpen { get; set; }

    internal bool Navigate(Vector2Int direction, bool confirm, bool back, bool canStart)
    {
        if (IsCodexOpen)
        {
            if (back) IsCodexOpen = false;
            else codex.Navigate(direction);
            return false;
        }

        menuChoice = (MenuChoice)Mathf.Clamp((int)menuChoice + direction.y,
            (int)(canStart ? MenuChoice.NewGame : MenuChoice.Codex), (int)MenuChoice.Exit);
        return confirm && Activate(menuChoice, canStart);
    }

    internal bool Draw(PlaytestCardArt cards, bool canStart, string status)
    {
        BuildStyles();
        if (IsCodexOpen)
        {
            if (codex.Draw(menuStyle.font, cards, skin))
            {
                IsCodexOpen = false;
            }
            return false;
        }

        const float width = 784;
        const float height = 394;
        float scale = Mathf.Min(1.25f, Mathf.Min((Screen.width - 24f) / width, (Screen.height - 24f) / height));
        var position = new Vector3((Screen.width - width * scale) / 2, (Screen.height - height * scale) / 2);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = previous * Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1));
        try
        {
            GUI.Box(new Rect(0, 0, width, height), GUIContent.none, skin.LobbyPanel);
            Paint(new Rect(276, 28, 1, height - 56), new Color(0.47f, 0.38f, 0.22f));

            bool start = DrawMenu(canStart);
            DrawTitle(cards);
            GUI.Label(new Rect(320, 320, 422, 26), status ?? "", statusStyle);
            GUI.Label(new Rect(320, 352, 422, 26), "↑ / ↓  메뉴 이동    Enter  선택", statusStyle);
            return start;
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private bool DrawMenu(bool canStart)
    {
        GUI.Label(new Rect(28, 37, 220, 32), "로비", menuStyle);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && canStart;
        bool start = MenuButton(86, "새 게임", skin.LobbyButton, MenuChoice.NewGame)
            && Activate(MenuChoice.NewGame, canStart);
        GUI.enabled = false;
        MenuButton(140, "이어하기", skin.LobbyButton);
        MenuButton(194, "설정", skin.LobbyButton);
        GUI.enabled = enabled;
        if (MenuButton(248, "도감", skin.LobbyButton, MenuChoice.Codex))
        {
            Activate(MenuChoice.Codex, canStart);
        }

        if (MenuButton(302, "종료", skin.ExitButton, MenuChoice.Exit))
        {
            Activate(MenuChoice.Exit, canStart);
        }
        return start;
    }

    private bool Activate(MenuChoice choice, bool canStart)
    {
        menuChoice = choice;
        if (choice == MenuChoice.NewGame) return canStart;
        if (choice == MenuChoice.Codex)
        {
            codex.Open();
            IsCodexOpen = true;
        }
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        return false;
    }

    private bool MenuButton(float y, string label, GUIStyle style, MenuChoice? choice = null)
    {
        var button = new Rect(22, y, 232, 43);
        if (GUI.enabled && choice == menuChoice)
        {
            style = choice == MenuChoice.Exit ? skin.FocusedExitButton : skin.FocusedLobbyButton;
        }
        return GUI.Button(button, label, style);
    }

    private void DrawTitle(PlaytestCardArt cards)
    {
        titleStyle.normal.textColor = ink;
        GUI.Label(new Rect(306, 39, 448, 56), "BLACKJACK", titleStyle);
        titleStyle.normal.textColor = gold;
        GUI.Label(new Rect(306, 91, 448, 56), "ROGUELIKE", titleStyle);

        cards.Draw(new Rect(408, 171, 90, 133), Suit.Club, Rank.Two, false, -1f, cardLabel);
        cards.Draw(new Rect(483, 158, 94, 140), Suit.Heart, Rank.Ace, true, -1f, cardLabel);
        cards.Draw(new Rect(559, 171, 90, 133), Suit.Spade, Rank.King, true, -1f, cardLabel);
    }

    private void BuildStyles()
    {
        if (menuStyle != null)
        {
            return;
        }

        var font = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo" }, 18);
        skin = new PlaytestMenuSkin(font);
        menuStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 14, 0, 0),
            font = font,
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            normal = { textColor = ink }
        };
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 50,
            fontStyle = FontStyle.Bold
        };
        cardLabel = new GUIStyle(titleStyle) { fontSize = 18 };
        statusStyle = new GUIStyle(menuStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Normal
        };
    }

    private static void Paint(Rect area, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
