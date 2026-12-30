using UnityEngine;

internal sealed class PlaytestTutorial
{
    internal enum Choice { None, Start, Skip, Cancel }

    private static readonly Color ink = new Color32(247, 235, 216, 255);
    private static readonly Color gold = new Color32(246, 204, 127, 255);
    private static readonly Color panelFill = new Color32(42, 32, 34, 255);
    private static readonly Color panelEdge = new Color32(121, 94, 70, 255);

    private Font font;
    private PlaytestMenuSkin skin;
    private GUIStyle title;
    private GUIStyle text;
    private bool skipFocused;

    internal bool IsPromptOpen { get; private set; }

    internal void OpenPrompt()
    {
        IsPromptOpen = true;
        skipFocused = false;
    }

    internal void ClosePrompt() => IsPromptOpen = false;

    internal Choice NavigatePrompt(Vector2Int direction, bool confirm, bool back)
    {
        if (back) return Choice.Cancel;
        if (direction.x != 0) skipFocused = direction.x > 0;
        return !confirm ? Choice.None : skipFocused ? Choice.Skip : Choice.Start;
    }

    internal Choice DrawPrompt()
    {
        BuildStyles();
        skin ??= new PlaytestMenuSkin(font);
        if (Event.current.type == EventType.Repaint)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color32(12, 8, 11, 224);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        const float width = 500f;
        const float height = 218f;
        float scale = Mathf.Min(1.25f, Mathf.Min(Mathf.Max(1f, Screen.width - 24f) / width,
            Mathf.Max(1f, Screen.height - 24f) / height));
        var position = new Vector3((Screen.width - width * scale) / 2f, (Screen.height - height * scale) / 2f);
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previousMatrix * Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1f));
        try
        {
            GUI.Box(new Rect(0, 0, width, height), GUIContent.none, skin.LobbyPanel);
            GUI.Label(new Rect(24, 24, 452, 40), "튜토리얼을 진행할까요?", title);
            GUI.Label(new Rect(24, 66, 452, 37), "첫 블랙잭과 유물 상점 이용을 안내해요.", text);
            var start = new Rect(28, 120, 214, 44);
            var skip = new Rect(258, 120, 214, 44);
            if (GUI.Button(start, "튜토리얼 시작", skipFocused ? skin.LobbyButton : skin.FocusedLobbyButton))
                return Choice.Start;
            if (GUI.Button(skip, "건너뛰기", skipFocused ? skin.FocusedLobbyButton : skin.LobbyButton))
                return Choice.Skip;
            GUI.Label(new Rect(24, 177, 452, 23), "← / →  선택     Enter  확인     Esc  취소", text);
            return Choice.None;
        }
        finally
        {
            GUI.matrix = previousMatrix;
        }
    }

    internal float DrawHint(float top, string message)
    {
        float width = Mathf.Min(660f, Screen.width - 24f);
        if (width <= 24f) return top;

        BuildStyles();
        var content = new GUIContent(message);
        float height = Mathf.Max(34f, text.CalcHeight(content, width - 24f) + 14f);
        var panel = new Rect((Screen.width - width) / 2f, top, width, height);
        CoreRoundFlowDemo.DrawBattlePanel(panel, panelFill, panelEdge);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, width - 24f, height - 14f), content, text);
        return panel.yMax + 6f;
    }

    private void BuildStyles()
    {
        if (text != null) return;

        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo" }, 18);
        text = new GUIStyle
        {
            font = font,
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = ink }
        };
        title = new GUIStyle(text) { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = gold } };
    }
}
