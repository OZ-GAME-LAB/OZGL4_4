using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class UnitStatusDetailLine
{
    [SerializeField] private GameObject root;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text roundLabel;

    public void ShowStatus(UnitStatusEntry entry, string format)
    {
        StatusEffect effect = entry.Effect;
        Show(effect.Icon, string.Format(format, effect.DisplayName, effect.GetDescription(entry.Power)));
        roundLabel.SetText("{0}R", entry.Rounds);
    }

    public void ShowSkill(BattleUnit unit, int skillIndex, int cooldown, string format)
    {
        BattleSkill skill = unit.Data.GetSkill(skillIndex);
        Show(skill.Icon, string.Format(format, skill.DisplayName, ActionDescription.GetSkill(unit, skillIndex, cooldown)));
        roundLabel.SetText("");
    }

    public void Hide()
    {
        root.SetActive(false);
    }

    private void Show(Sprite sprite, string text)
    {
        icon.sprite = sprite;
        label.SetText(text);
        root.SetActive(true);
    }
}
