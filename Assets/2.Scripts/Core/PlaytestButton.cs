using UnityEngine;

internal sealed class PlaytestButton
{
    // The sliced button art has 23 px of ornament space on each side of the plaque.
    private const float ArtworkInset = 30f;
    private const float CompactInset = 6f;
    private const float IconGap = 5f;
    private static readonly Color lightText = new Color(1f, 0.95f, 0.86f);
    private static readonly Color darkText = new Color(0.17f, 0.10f, 0.09f);
    private static readonly Color border = new Color32(121, 94, 70, 255);
    private static readonly Color highlight = new Color32(246, 204, 127, 255);
    private readonly GUIStyle frame;
    private readonly GUIStyle label;
    private readonly GUIContent content = new GUIContent();
    private readonly int fontSize;
    private readonly bool highlighted;
    private readonly bool hasArtwork;

    internal PlaytestButton(Font font, string series, int variant, int size, bool highlighted)
    {
        fontSize = size;
        this.highlighted = highlighted;
        label = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            font = font,
            fontSize = size,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Clip
        };

        string path = PlaytestCardArt.PixelQuest + $"Menu Buttons And Switch/Menu Buttons/Buttons {series}/Button{series}";
        Texture2D idle = Resources.Load<Texture2D>(path + "_Idle");
        hasArtwork = idle != null;
        if (!hasArtwork) return;

        Texture2D pressed = Resources.Load<Texture2D>(path + $"{variant}_Pressed");
        Texture2D hover = Resources.Load<Texture2D>(path + $"{variant}_Hoover") ?? idle;
        Color normalText = highlighted && pressed != null ? darkText : lightText;
        frame = new GUIStyle
        {
            border = new RectOffset(35, 35, 9, 9),
            normal = { background = highlighted ? pressed ?? idle : idle, textColor = normalText },
            hover = { background = highlighted ? pressed ?? hover : hover, textColor = normalText },
            active = { background = pressed ?? hover, textColor = pressed != null ? darkText : lightText }
        };
    }

    internal bool FitsArtwork(Rect area, string caption, Texture2D icon = null)
    {
        if (!hasArtwork) return false;

        content.text = caption;
        label.fontSize = fontSize;
        Vector2 size = label.CalcSize(content);
        float iconSpace = icon != null ? IconSize(area) + IconGap : 0f;
        return size.x + iconSpace <= area.width - 2f * ArtworkInset && size.y <= area.height - 4f;
    }

    internal bool Draw(Rect area, string caption = "", Texture2D icon = null, bool compact = false)
    {
        if (Event.current.type != EventType.Repaint) return GUI.Button(area, GUIContent.none, GUIStyle.none);

        bool useArtwork = !compact && FitsArtwork(area, caption, icon);
        bool hovered = GUI.enabled && area.Contains(Event.current.mousePosition);
        bool pressed = hovered && GUIUtility.hotControl != 0;
        GUI.Button(area, GUIContent.none, useArtwork ? frame : GUIStyle.none);
        if (!useArtwork)
        {
            var fill = hovered ? new Color32(81, 55, 43, 255) : new Color32(45, 33, 35, 255);
            CoreRoundFlowDemo.DrawBattlePanel(area, fill, GUI.enabled && (highlighted || hovered) ? highlight : border);
        }

        if (string.IsNullOrEmpty(caption)) return false;

        float inset = useArtwork ? ArtworkInset : CompactInset;
        var inner = new Rect(area.x + inset, area.y + 2f, area.width - 2f * inset, area.height - 4f);
        if (inner.width <= 0f || inner.height <= 0f) return false;

        content.text = caption;
        label.fontSize = fontSize;
        label.normal.textColor = useArtwork ? pressed ? frame.active.textColor : frame.normal.textColor : lightText;
        float iconSize = icon != null ? IconSize(area) : 0f;
        Vector2 naturalSize = label.CalcSize(content);
        if (naturalSize.x + iconSize + IconGap > inner.width) iconSize = 0f;

        if (iconSize > 0f)
        {
            float start = inner.center.x - (iconSize + IconGap + naturalSize.x) / 2f;
            GUI.DrawTexture(new Rect(start, inner.center.y - iconSize / 2f, iconSize, iconSize), icon, ScaleMode.ScaleToFit);
            inner.xMin = start + iconSize + IconGap;
            inner.width = naturalSize.x;
        }

        PlaytestMenuSkin.DrawFittedLabel(inner, content, label);
        return false;
    }

    private static float IconSize(Rect area) => Mathf.Clamp(area.height - 10f, 0f, 22f);
}
