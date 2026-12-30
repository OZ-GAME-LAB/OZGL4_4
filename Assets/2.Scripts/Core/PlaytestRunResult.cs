using UnityEngine;

internal sealed class PlaytestRunResult
{
    private static readonly Color ink = new Color32(247, 235, 216, 255);
    private static readonly Color muted = new Color32(208, 187, 171, 255);
    private static readonly Color gold = new Color32(246, 204, 127, 255);
    private static readonly Color defeat = new Color32(246, 161, 150, 255);
    private static readonly Color cardFill = new Color32(42, 32, 34, 255);
    private static readonly Color cardEdge = new Color32(121, 94, 70, 255);

    private PlaytestMenuSkin skin;
    private GUIStyle title;
    private GUIStyle label;
    private GUIStyle value;
    private GUIStyle relicHeading;
    private GUIStyle relicText;
    private RunSummary displayedSummary;
    private GUIContent relicNames;
    private Vector2 relicScroll;

    internal void ScrollRelics(int direction) => relicScroll.y += direction * 44f;

    internal bool Draw(RunSummary summary)
    {
        BuildStyles();
        if (displayedSummary != summary)
        {
            displayedSummary = summary;
            relicScroll = Vector2.zero;
            relicNames = new GUIContent(summary.relicNames is { Length: > 0 }
                ? string.Join("  ·  ", summary.relicNames) : "없음");
        }

        const float width = 690f;
        const float height = 432f;
        float scale = Mathf.Min(1.25f, Mathf.Min(Mathf.Max(1f, Screen.width - 24f) / width,
            Mathf.Max(1f, Screen.height - 24f) / height));
        var position = new Vector3((Screen.width - width * scale) / 2f, (Screen.height - height * scale) / 2f);
        if (Event.current.type == EventType.Repaint)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color32(12, 8, 11, 235);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previousMatrix * Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1f));
        try
        {
            GUI.Box(new Rect(0, 0, width, height), GUIContent.none, skin.LobbyPanel);
            title.normal.textColor = summary.cleared ? gold : defeat;
            GUI.Label(new Rect(32, 24, 626, 56), summary.cleared ? "런 클리어" : "런 패배", title);
            GUI.Label(new Rect(32, 81, 626, 25), $"도달한 스테이지 · {summary.stage}", label);

            DrawStat(32, "클리어한 스테이지", summary.ClearedStages.ToString());
            DrawStat(245, "블랙잭 승리", $"{summary.blackjackWins}회", $"그중 찰리 {summary.charlieWins}회");
            DrawStat(458, "종료 골드", $"{summary.finalGold:N0} G");

            GUI.Label(new Rect(44, 249, 602, 25), "보유 유물", relicHeading);
            DrawRelics();
            return GUI.Button(new Rect(210, 373, 270, 43), "로비로 돌아가기 [Enter]", skin.FocusedLobbyButton);
        }
        finally
        {
            GUI.matrix = previousMatrix;
        }
    }

    private void DrawStat(float x, string caption, string amount, string detail = null)
    {
        CoreRoundFlowDemo.DrawBattlePanel(new Rect(x, 124, 200, 112), cardFill, cardEdge);
        GUI.Label(new Rect(x + 8, 136, 184, 24), caption, label);
        GUI.Label(new Rect(x + 8, 163, 184, 40), amount, value);
        if (detail != null)
        {
            GUI.Label(new Rect(x + 8, 203, 184, 24), detail, label);
        }
    }

    private void DrawRelics()
    {
        var viewport = new Rect(44, 281, 602, 72);
        const float textWidth = 582f;
        float textHeight = relicText.CalcHeight(relicNames, textWidth);
        relicScroll.y = Mathf.Clamp(relicScroll.y, 0f, Mathf.Max(0f, textHeight - viewport.height));
        var textArea = new Rect(0, 0, textWidth, textHeight);
        relicScroll = GUI.BeginScrollView(viewport, relicScroll, textArea);
        GUI.Label(textArea, relicNames, relicText);
        GUI.EndScrollView();
    }

    private void BuildStyles()
    {
        if (skin != null) return;

        var font = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo" }, 18);
        skin = new PlaytestMenuSkin(font);
        label = new GUIStyle
        {
            font = font,
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = muted }
        };
        value = new GUIStyle(label) { fontSize = 30, fontStyle = FontStyle.Bold, normal = { textColor = ink } };
        title = new GUIStyle(value) { fontSize = 40 };
        relicHeading = new GUIStyle(label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            normal = { textColor = gold }
        };
        relicText = new GUIStyle(relicHeading)
        {
            alignment = TextAnchor.UpperLeft,
            fontStyle = FontStyle.Normal,
            wordWrap = true,
            normal = { textColor = ink }
        };
    }
}
