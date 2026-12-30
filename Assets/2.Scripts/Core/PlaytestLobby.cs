using UnityEngine;

internal sealed class PlaytestLobby
{
    internal enum Action { None, StartNew, Resume }

    internal event System.Action Confirmed;
    internal event System.Action FocusChanged;

    private enum MenuChoice { NewGame, Resume, Codex, Exit }

    private static readonly Color gold = new Color(0.94f, 0.76f, 0.48f);
    private static readonly Color ink = new Color(0.94f, 0.93f, 0.85f);
    private readonly PlaytestCodex codex = new PlaytestCodex();
    private PlaytestMenuSkin skin;
    private GUIStyle menuStyle;
    private GUIStyle titleStyle;
    private GUIStyle cardLabel;
    private GUIStyle statusStyle;
    private GUIStyle summaryHeading;
    private GUIStyle summaryText;
    private RunSummary displayedSummary;
    private GUIContent summaryRelics;
    private Vector2 summaryScroll;
    private MenuChoice menuChoice;
    private bool confirmingNewGame;
    private bool replaceFocused;

    private bool IsCodexOpen { get; set; }

    internal Action Navigate(Vector2Int direction, bool confirm, bool back, bool canStart, bool canContinue)
    {
        if (IsCodexOpen)
        {
            if (back) IsCodexOpen = false;
            else if (codex.Navigate(direction)) FocusChanged?.Invoke();
            return Action.None;
        }
        if (confirmingNewGame)
        {
            if (back) confirmingNewGame = false;
            else
            {
                bool wasReplaceFocused = replaceFocused;
                if (direction.y != 0) replaceFocused = direction.y > 0;
                if (confirm) return FinishNewGamePrompt(replaceFocused);
                if (wasReplaceFocused != replaceFocused) FocusChanged?.Invoke();
            }
            return Action.None;
        }

        if (!CanSelect(menuChoice, canStart, canContinue))
        {
            menuChoice = canStart ? MenuChoice.NewGame : canContinue ? MenuChoice.Resume : MenuChoice.Codex;
        }
        MenuChoice previousChoice = menuChoice;
        if (direction.y != 0)
        {
            int next = (int)menuChoice + direction.y;
            while (next >= (int)MenuChoice.NewGame && next <= (int)MenuChoice.Exit)
            {
                if (CanSelect((MenuChoice)next, canStart, canContinue))
                {
                    menuChoice = (MenuChoice)next;
                    break;
                }
                next += direction.y;
            }
        }
        if (confirm) return Activate(menuChoice, canContinue);
        if (menuChoice != previousChoice) FocusChanged?.Invoke();
        return Action.None;
    }

    private static bool CanSelect(MenuChoice choice, bool canStart, bool canContinue) => choice switch
    {
        MenuChoice.NewGame => canStart,
        MenuChoice.Resume => canContinue,
        _ => true
    };

    internal Action Draw(PlaytestCardArt cards, bool canStart, bool canContinue, int highestStage, string status,
        RunSummary lastRun)
    {
        BuildStyles();
        if (IsCodexOpen)
        {
            if (codex.Draw(menuStyle.font, cards, skin))
            {
                IsCodexOpen = false;
            }
            return Action.None;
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

            Action action = confirmingNewGame ? DrawNewGamePrompt() : DrawMenu(canStart, canContinue);
            DrawTitle();
            if (lastRun is { stage: > 0 }) DrawRunSummary(lastRun);
            else DrawCards(cards);
            if (highestStage > 0)
            {
                GUI.Label(new Rect(320, 302, 422, 24), $"최고 도달 · {highestStage}스테이지", statusStyle);
            }
            GUI.Label(new Rect(320, 326, 422, 24), status ?? "", statusStyle);
            GUI.Label(new Rect(320, 352, 422, 26),
                confirmingNewGame ? "↑ / ↓  이동    Enter  선택    Esc  취소" : "↑ / ↓  메뉴 이동    Enter  선택", statusStyle);
            return action;
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private Action DrawMenu(bool canStart, bool canContinue)
    {
        GUI.Label(new Rect(28, 37, 220, 32), "로비", menuStyle);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && canStart;
        bool start = MenuButton(86, "새 게임", skin.LobbyButton, MenuChoice.NewGame);
        GUI.enabled = enabled && canContinue;
        bool resume = MenuButton(140, "이어하기", skin.LobbyButton, MenuChoice.Resume);
        GUI.enabled = false;
        MenuButton(194, "설정", skin.LobbyButton);
        GUI.enabled = enabled;
        bool openCodex = MenuButton(248, "도감", skin.LobbyButton, MenuChoice.Codex);
        bool exit = MenuButton(302, "종료", skin.ExitButton, MenuChoice.Exit);

        if (start) return Activate(MenuChoice.NewGame, canContinue);
        if (resume) return Activate(MenuChoice.Resume, canContinue);
        if (openCodex) return Activate(MenuChoice.Codex, canContinue);
        return exit ? Activate(MenuChoice.Exit, canContinue) : Action.None;
    }

    private Action DrawNewGamePrompt()
    {
        GUI.Label(new Rect(28, 37, 220, 32), "새 게임", menuStyle);
        GUI.Label(new Rect(22, 90, 232, 56), "새 게임을 시작하면\n저장된 런을 덮어씁니다.", statusStyle);
        bool cancel = MenuButton(177, "취소", replaceFocused ? skin.LobbyButton : skin.FocusedLobbyButton);
        bool replace = MenuButton(231, "새 게임 시작", replaceFocused ? skin.FocusedLobbyButton : skin.LobbyButton);
        return cancel || replace ? FinishNewGamePrompt(replace) : Action.None;
    }

    private Action FinishNewGamePrompt(bool replace)
    {
        Confirmed?.Invoke();
        confirmingNewGame = false;
        return replace ? Action.StartNew : Action.None;
    }

    private Action Activate(MenuChoice choice, bool canContinue)
    {
        menuChoice = choice;
        if (choice != MenuChoice.Exit) Confirmed?.Invoke();
        if (choice == MenuChoice.Resume) return Action.Resume;
        if (choice == MenuChoice.NewGame)
        {
            if (!canContinue) return Action.StartNew;
            confirmingNewGame = true;
            replaceFocused = false;
            return Action.None;
        }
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
        return Action.None;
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

    private void DrawTitle()
    {
        titleStyle.normal.textColor = ink;
        GUI.Label(new Rect(306, 39, 448, 56), "BLACKJACK", titleStyle);
        titleStyle.normal.textColor = gold;
        GUI.Label(new Rect(306, 91, 448, 56), "ROGUELIKE", titleStyle);
    }

    private void DrawCards(PlaytestCardArt cards)
    {
        cards.Draw(new Rect(408, 171, 90, 133), Suit.Club, Rank.Two, false, -1f, cardLabel);
        cards.Draw(new Rect(483, 158, 94, 140), Suit.Heart, Rank.Ace, true, -1f, cardLabel);
        cards.Draw(new Rect(559, 171, 90, 133), Suit.Spade, Rank.King, true, -1f, cardLabel);
    }

    private void DrawRunSummary(RunSummary summary)
    {
        if (displayedSummary != summary)
        {
            displayedSummary = summary;
            summaryScroll = Vector2.zero;
            summaryRelics = new GUIContent(summary.relicNames is { Length: > 0 }
                ? string.Join("  ·  ", summary.relicNames) : "없음");
        }

        GUI.Box(new Rect(320, 154, 422, 144), GUIContent.none, skin.CodexEntry);
        string result = summary.cleared ? "클리어" : "패배";
        GUI.Label(new Rect(336, 165, 390, 25), $"지난 런 · {summary.stage}스테이지 {result}", summaryHeading);
        GUI.Label(new Rect(336, 193, 390, 23), $"블랙잭 승리 {summary.blackjackWins}회 · 그중 찰리 {summary.charlieWins}회",
            summaryText);
        GUI.Label(new Rect(336, 220, 390, 21), "보유 유물", summaryHeading);

        var viewport = new Rect(336, 243, 390, 45);
        const float textWidth = 370;
        float textHeight = summaryText.CalcHeight(summaryRelics, textWidth);
        var relicArea = new Rect(0, 0, textWidth, textHeight);
        summaryScroll = GUI.BeginScrollView(viewport, summaryScroll, relicArea);
        GUI.Label(relicArea, summaryRelics, summaryText);
        GUI.EndScrollView();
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
        summaryText = new GUIStyle(statusStyle)
        {
            alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(),
            wordWrap = true
        };
        summaryHeading = new GUIStyle(summaryText)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            normal = { textColor = gold }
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
