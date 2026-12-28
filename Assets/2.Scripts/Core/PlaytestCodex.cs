using System.Collections.Generic;
using System.Linq;
using BlackjackRoguelike.Relics;
using UnityEngine;

internal sealed class PlaytestCodex
{
    private static readonly string[] tabs = { "아군 유닛", "적", "유물" };
    private static readonly (UnitSummonCard.CardSuit Suit, string Label)[] summonSuits =
    {
        (UnitSummonCard.CardSuit.Hearts, "하트 · 힘"),
        (UnitSummonCard.CardSuit.Spades, "스페이드 · 민첩"),
        (UnitSummonCard.CardSuit.Diamonds, "다이아몬드 · 지능"),
        (UnitSummonCard.CardSuit.Clubs, "클럽 · 행운")
    };

    private readonly struct Entry
    {
        public readonly string Title;
        public readonly string Details;
        public readonly string UnitType;
        public readonly Sprite Icon;

        public Entry(string title, string details, string unitType = null, Sprite icon = null)
        {
            Title = title;
            Details = details;
            UnitType = unitType;
            Icon = icon;
        }
    }
    private Entry[][] entries;
    private int tabIndex;
    private Vector2 scroll;
    private GUIStyle title;
    private GUIStyle name;
    private GUIStyle details;

    internal void Open()
    {
        entries ??= LoadEntries();
        tabIndex = 0;
        scroll = Vector2.zero;
    }

    internal bool Navigate(Vector2Int direction)
    {
        bool tabChanged = SelectTab(tabIndex + direction.x);
        scroll.y = Mathf.Max(0, scroll.y + direction.y * 64f);
        return tabChanged;
    }

    private bool SelectTab(int index)
    {
        index = Mathf.Clamp(index, 0, tabs.Length - 1);
        if (index == tabIndex) return false;

        tabIndex = index;
        scroll = Vector2.zero;
        return true;
    }

    internal bool Draw(Font font, PlaytestCardArt cardArt, PlaytestMenuSkin skin)
    {
        title ??= new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 25,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.82f, 0.58f) }
        };
        name ??= new GUIStyle(title) { fontSize = 18, normal = { textColor = new Color(1f, 0.95f, 0.86f) } };
        details ??= new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = 15,
            wordWrap = true,
            normal = { textColor = new Color(0.87f, 0.81f, 0.77f) }
        };

        float width = Mathf.Min(Screen.width - 24, 780);
        var panel = new Rect((Screen.width - width) / 2, 12, width, Screen.height - 24);
        GUI.Box(panel, GUIContent.none, skin.CodexPanel);
        GUI.Label(new Rect(panel.x + 31, panel.y + 23, width - 210, 37), "도감", title);
        if (GUI.Button(new Rect(panel.xMax - 164, panel.y + 24, 140, 34), "로비 [Esc]", skin.CodexButton))
        {
            return true;
        }

        float tabWidth = (width - 44) / tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = new Rect(panel.x + 22 + i * tabWidth, panel.y + 66, tabWidth, 36);
            GUIStyle style = i == tabIndex ? skin.SelectedCodexTab : skin.CodexButton;
            if (GUI.Button(tab, tabs[i], style))
            {
                SelectTab(i);
            }
            if (i == tabIndex) PlaytestMenuSkin.DrawFocus(tab);
        }

        GUI.Label(new Rect(panel.x + 30, panel.y + 105, width - 60, 24), "← / →  분류 이동    ↑ / ↓  스크롤", details);
        GUILayout.BeginArea(new Rect(panel.x + 30, panel.y + 133, width - 60, panel.height - 160));
        scroll = GUILayout.BeginScrollView(scroll);
        if (entries[tabIndex].Length == 0)
        {
            GUILayout.Label("표시할 데이터가 없습니다.", details);
        }
        foreach (Entry entry in entries[tabIndex])
        {
            GUILayout.BeginHorizontal(skin.CodexEntry);
            if (entry.UnitType != null || entry.Icon != null)
            {
                Rect icon = GUILayoutUtility.GetRect(44, 44, GUILayout.ExpandWidth(false));
                if (entry.Icon != null)
                {
                    DrawRelicIcon(icon, entry.Icon);
                }
                else
                {
                    cardArt.DrawUnitIcon(icon, entry.UnitType);
                }
            }
            GUILayout.BeginVertical();
            GUILayout.Label(entry.Title, name);
            GUILayout.Label(entry.Details, details);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        return false;
    }

    private static Entry[][] LoadEntries()
    {
        var traits = Resources.Load<UnitTraitTable>("SOs/Battle/Combat/UnitTraitTable");
        var units = new List<Entry>();
        if (traits != null)
        {
            foreach (var (suit, label) in summonSuits)
            {
                string unitType = OwnedUnit.GetUnitTypeId(suit);
                if (traits.TryGetTraits(unitType, out UnitTraits unit))
                {
                    string position = unit.CanAttackFromBack ? "전열·후열에서 기본 공격 가능" : "전열에서 기본 공격 가능";
                    string targeting = unit.IgnoresFrontUnit ? " · 적 전열을 건너뛰어 후열을 공격할 수 있음" : "";
                    units.Add(new Entry(unit.DisplayName, $"소환 카드: {label}\n{position}{targeting}{SkillText(unit.Skill)}", unitType));
                }
            }
        }

        var enemies = Resources.LoadAll<EnemyDefinition>("SOs/Battle/Enemy/Monsters")
            .Select(enemy =>
            {
                BattleSkill jobSkill = traits != null && traits.TryGetTraits(enemy.UnitTypeId, out UnitTraits job)
                    ? job.Skill : null;
                return enemy.CreateUnitData(enemy.name, jobSkill);
            })
            .OrderBy(enemy => enemy.MaxHealth)
            .Select(enemy => new Entry(enemy.DisplayName,
                $"HP {enemy.MaxHealth}   ATK {enemy.Attack}   MATK {enemy.MagicAttack}   DEF {enemy.Defense}   SPD {enemy.Speed}"
                + (enemy.Shield > 0 ? $"   보호막 {enemy.Shield}" : "") + SkillText(enemy.Skill)))
            .ToArray();

        var relics = Resources.LoadAll<RelicDataSO>("Relics")
            .OrderBy(relic => relic.Rarity).ThenBy(relic => relic.DisplayName)
            .Select(relic => new Entry(relic.DisplayName,
                $"{relic.Rarity}\n{relic.EffectDescription}", icon: relic.Icon))
            .ToArray();
        return new[] { units.ToArray(), enemies, relics };
    }

    private static string SkillText(BattleSkill skill) =>
        skill == null ? "" : $"\n스킬: {skill.name} · 재사용 대기 {skill.Cooldown} 라운드";

    internal static void DrawRelicIcon(Rect area, Sprite sprite)
    {
        if (sprite.packed || sprite.texture == null)
        {
            return;
        }
        Rect source = sprite.rect;
        Texture2D texture = sprite.texture;
        float scale = Mathf.Min(area.width / source.width, area.height / source.height);
        Vector2 size = source.size * scale;
        var uv = new Rect(source.x / texture.width, source.y / texture.height,
            source.width / texture.width, source.height / texture.height);
        GUI.DrawTextureWithTexCoords(new Rect(area.center - size / 2, size), texture, uv);
    }
}
