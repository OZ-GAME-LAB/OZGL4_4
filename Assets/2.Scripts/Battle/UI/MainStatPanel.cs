using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainStatPanel : MonoBehaviour
{
    private const string Amount = " <color=#FFD650>+{0:0}</color>";
    private const string Percent = " <color=#FFD650>+{0:0}%</color>";

    [SerializeField] private RawImage portrait;
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private MainStatRow strengthRow;
    [SerializeField] private MainStatRow agilityRow;
    [SerializeField] private MainStatRow intelligenceRow;
    [SerializeField] private MainStatRow luckRow;

    public void Show(string unitName, OwnedUnit unit, CombatStatParts parts, bool usesMagicAttack, Texture face)
    {
        portrait.texture = face;
        nameLabel.SetText(unitName);

        RoundedStatParts attack = parts.Attack.GetRoundedParts();
        RoundedStatParts speed = parts.Speed.GetRoundedParts();
        RoundedStatParts shield = parts.Shield.GetRoundedParts();

        strengthRow.SetValue(unit.Strength);
        strengthRow.AddEffect("HP" + Amount, parts.MaxHealth.GetRoundedParts().Strength);
        strengthRow.AddEffect("ATK" + Amount, attack.Strength);
        strengthRow.AddEffect("DEF" + Amount, parts.Defense.GetRoundedParts().Strength);
        strengthRow.AddEffect("SHLD" + Amount, shield.Strength);

        agilityRow.SetValue(unit.Agility);
        agilityRow.AddEffect("ATK" + Amount, attack.Agility);
        agilityRow.AddEffect("SPD" + Amount, speed.Agility);
        agilityRow.AddEffect("CRIT" + Percent, parts.CritChance);
        agilityRow.AddEffect("SHLD" + Amount, shield.Agility);

        intelligenceRow.SetValue(unit.Intelligence);
        if (usesMagicAttack)
        {
            intelligenceRow.AddEffect("MAGIC" + Amount, parts.MagicAttack.GetRoundedParts().Intelligence);
        }

        intelligenceRow.AddEffect("SPD" + Amount, speed.Intelligence);
        if (usesMagicAttack)
        {
            intelligenceRow.AddEffect("SKILL" + Percent, parts.SkillPower);
        }

        luckRow.SetValue(unit.Luck);
        luckRow.AddEffect("ATK" + Amount, attack.Luck);
        luckRow.AddEffect("SPD" + Amount, speed.Luck);
        luckRow.AddEffect("CRIT DMG" + Percent, parts.CritDamageBonus);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
