using System.Collections.Generic;
using UnityEngine;

internal sealed class PlaytestCardArt
{
    internal const string PixelQuest = "TeamPaidAssets/2D Pixel Quest Vol.3 - The UI-GUI/Sprites PNG/";
    private const string CardFrames = PixelQuest + "Skill Cards- Flip Animations/";
    private const string WeaponPath = "Addons/Ver300/0_Unit/0_Sprite/8_Weapons/";
    private const string BlackjackArt = "Temp_Card/";

    private readonly Dictionary<(Suit, Rank), Sprite> blackjackFaces = new();
    private readonly Dictionary<(Suit, Rank), Texture2D> fallbackFaces = new();
    private readonly Dictionary<Suit, Texture2D> frames = new();
    private readonly Dictionary<string, Texture2D> unitIcons = new();
    private Texture2D sharedBack;
    private Sprite blackjackBack;
    private Texture2D fallbackBack;
    private Texture2D sealGlow;
    private Texture2D panel;
    private Texture2D button;
    private Texture2D buttonHover;
    private Texture2D buttonPressed;
    private GUIStyle frameLabel;
    private GUIStyle panelStyle;
    private GUIStyle buttonStyle;

    internal Texture2D HitIcon { get; private set; }
    internal Texture2D StandIcon { get; private set; }

    internal void Load(IEnumerable<CardDataSO> cards)
    {
        foreach (Sprite sprite in Resources.LoadAll<Sprite>(BlackjackArt + "Temp_Card"))
        {
            // The blackjack CardVisualizer prefab uses this slice as its back.
            if (sprite.name == "Temp_Card_41")
            {
                blackjackBack = sprite;
                break;
            }
        }
        HitIcon = Resources.Load<Texture2D>(BlackjackArt + "Button_Hit");
        StandIcon = Resources.Load<Texture2D>(BlackjackArt + "Button_Stand");
        sharedBack = Resources.Load<Texture2D>(CardFrames + "Back Face Flip/Back Face Flip A/F_U_CardA_Back_Flip01");
        fallbackBack = sharedBack == null ? Resources.Load<Texture2D>("image/CardBack") : null;
        frames[Suit.Spade] = LoadFrame("Blue");
        frames[Suit.Heart] = LoadFrame("Red");
        frames[Suit.Diamond] = LoadFrame("Purple");
        frames[Suit.Club] = LoadFrame("Green");
        sealGlow = Resources.Load<Texture2D>("TeamPaidAssets/Eric VFX Studio/Resource/Textures/Card_Sheet_01Y");
        panel = Resources.Load<Texture2D>(PixelQuest + "Panels/Panels/F_UI_Panel_P_1");

        const string buttons = PixelQuest + "Menu Buttons And Switch/Menu Buttons/Buttons A/";
        button = Resources.Load<Texture2D>(buttons + "ButtonA_Idle");
        buttonHover = Resources.Load<Texture2D>(buttons + "ButtonA1_Hoover");
        buttonPressed = Resources.Load<Texture2D>(buttons + "ButtonA1_Pressed");

        unitIcons["warrior"] = LoadWeapon("0_Sword/New_Weapon_01");
        unitIcons["archer"] = LoadWeapon("3_Bow/New_Weapon_10");
        unitIcons["rogue"] = LoadWeapon("6_Dagger/New_Weapon_05");
        unitIcons["mage"] = LoadWeapon("5_Wand/New_Weapon_03");

        foreach (CardDataSO card in cards)
        {
            if (card.CardFront != null) blackjackFaces[(card.Suit, card.Rank)] = card.CardFront;
            if (frames[card.Suit] == null)
            {
                fallbackFaces[(card.Suit, card.Rank)] = Resources.Load<Texture2D>($"image/{card.Suit}_{(int)card.Rank}");
            }
        }
    }

    private static Texture2D LoadFrame(string color) =>
        Resources.Load<Texture2D>(CardFrames + $"Skills face flip - Blank/F_U_Blank {color} Card_Flip01");

    private static Texture2D LoadWeapon(string name) =>
        Resources.Load<Texture2D>("TeamPaidAssets/SPUM/Resources/" + WeaponPath + name)
        ?? Resources.Load<Texture2D>(WeaponPath + name);

    internal GUIStyle ActionButton
    {
        get
        {
            if (button == null)
            {
                return GUI.skin.button;
            }

            return buttonStyle ??= new GUIStyle(GUI.skin.button)
            {
                border = new RectOffset(10, 10, 8, 8),
                normal = { background = button, textColor = Color.white },
                hover = { background = buttonHover ?? button, textColor = Color.white },
                active = { background = buttonPressed ?? button, textColor = Color.white }
            };
        }
    }

    internal bool DrawPanel(Rect area)
    {
        if (panel == null)
        {
            return false;
        }

        panelStyle ??= new GUIStyle
        {
            border = new RectOffset(18, 18, 18, 18),
            normal = { background = panel }
        };
        GUI.Box(area, GUIContent.none, panelStyle);
        return true;
    }

    internal void Draw(Rect area, Suit suit, Rank rank, bool faceUp, float sealElapsed, GUIStyle fallbackStyle)
    {
        if (faceUp && frames.TryGetValue(suit, out Texture2D frame) && frame != null)
        {
            DrawSharedFace(Fit(area, frame), frame, suit, rank, sealElapsed, fallbackStyle);
            return;
        }

        Texture2D texture = sharedBack ?? fallbackBack;
        if (faceUp)
        {
            fallbackFaces.TryGetValue((suit, rank), out texture);
            DrawSealGlow(area, sealElapsed);
        }

        if (texture != null)
        {
            GUI.DrawTexture(area, texture, ScaleMode.ScaleToFit);
            return;
        }

        GUI.Box(area, GUIContent.none);
        GUI.Label(area, faceUp ? $"{CoreRoundFlowDemo.FormatRank(rank)}\n{suit}" : "?", fallbackStyle);
    }

    internal void DrawBlackjackCard(Rect area, Suit suit, Rank rank, bool faceUp, float sealElapsed,
        float horizontalScale, GUIStyle fallbackStyle)
    {
        Sprite sprite = blackjackBack;
        if (faceUp) blackjackFaces.TryGetValue((suit, rank), out sprite);
        Rect source = sprite != null ? sprite.rect : new Rect(0, 0, 320, 448);
        float width = Mathf.Min(area.width, area.height * source.width / source.height) * horizontalScale;
        float height = Mathf.Min(area.height, area.width * source.height / source.width);
        var card = new Rect(area.center.x - width / 2f, area.center.y - height / 2f, width, height);
        if (sprite == null)
        {
            Draw(card, suit, rank, faceUp, sealElapsed, fallbackStyle);
            return;
        }

        DrawSealGlow(card, sealElapsed);
        Texture2D texture = sprite.texture;
        var uv = new Rect(source.x / texture.width, source.y / texture.height,
            source.width / texture.width, source.height / texture.height);
        GUI.DrawTextureWithTexCoords(card, texture, uv);
    }

    private void DrawSharedFace(Rect area, Texture2D frame, Suit suit, Rank rank, float sealElapsed, GUIStyle style)
    {
        DrawSealGlow(area, sealElapsed);
        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 0.94f, 0.82f);
        GUI.DrawTexture(Within(area, 0.24f, 0.17f, 0.52f, 0.48f), Texture2D.whiteTexture);
        GUI.color = oldColor;
        GUI.DrawTexture(area, frame);

        frameLabel ??= new GUIStyle(style) { wordWrap = false, clipping = TextClipping.Clip };
        frameLabel.fontSize = Mathf.Clamp(Mathf.RoundToInt(area.width * 0.31f), 8, 34);
        frameLabel.normal.textColor = suit is Suit.Heart or Suit.Diamond ? new Color(0.52f, 0.13f, 0.22f) : new Color(0.10f, 0.16f, 0.20f);
        GUI.Label(Within(area, 0.23f, 0.20f, 0.54f, 0.38f), CoreRoundFlowDemo.FormatRank(rank), frameLabel);
        frameLabel.fontSize = Mathf.Clamp(Mathf.RoundToInt(area.width * 0.18f), 7, 16);
        frameLabel.normal.textColor = new Color(1f, 0.94f, 0.82f);
        GUI.Label(Within(area, 0.15f, 0.69f, 0.70f, 0.20f), suit.ToString(), frameLabel);
    }

    private void DrawSealGlow(Rect area, float elapsed)
    {
        const float duration = 0.9f;
        if (sealGlow == null || elapsed < 0f || elapsed >= duration)
        {
            return;
        }

        // The shared sheet is arranged in four rows of four frames.
        float progress = elapsed / duration;
        int index = Mathf.Min(15, Mathf.FloorToInt(progress * 16f));
        var uv = new Rect(index % 4 * 0.25f, (3 - index / 4) * 0.25f, 0.25f, 0.25f);
        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 1f - progress);
        GUI.DrawTextureWithTexCoords(Within(area, -0.12f, -0.08f, 1.24f, 1.16f), sealGlow, uv);
        GUI.color = oldColor;
    }

    internal bool DrawUnitIcon(Rect area, string unitType)
    {
        if (!unitIcons.TryGetValue(unitType, out Texture2D icon) || icon == null)
        {
            return false;
        }

        GUI.DrawTexture(area, icon, ScaleMode.ScaleToFit);
        return true;
    }

    private static Rect Fit(Rect area, Texture2D texture)
    {
        float scale = Mathf.Min(area.width / texture.width, area.height / texture.height);
        var size = new Vector2(texture.width * scale, texture.height * scale);
        return new Rect(area.center - size / 2f, size);
    }

    private static Rect Within(Rect area, float x, float y, float width, float height) =>
        new Rect(area.x + area.width * x, area.y + area.height * y, area.width * width, area.height * height);
}
