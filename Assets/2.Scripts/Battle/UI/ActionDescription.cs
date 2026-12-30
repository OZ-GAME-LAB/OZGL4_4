// 글꼴에 한글이 없어 영어로 적는다.
public static class ActionDescription
{
    public const string Move = "Move to the next tile, once per turn.\nIf an ally is there, swap places.";
    public const string UndoMove = "Go back to the previous tile.\nYou can move again.";
    public const string SkillList = "Choose a skill to use.";
    public const string NoSkill = "This unit has no skill.";

    public static string GetAttack(BattleUnit unit, UnitTraits traits)
    {
        string damage = $"Deal {DamageCalculator.PreviewAttack(unit)} damage to one enemy.";
        string target = traits.IgnoresFrontUnit ? "Can hit back enemies." : "Front enemies are hit first.";
        string position = traits.CanAttackFromBack ? "" : "\nOnly from the front row.";
        return $"{damage}\n{target}{position}";
    }

    public static string GetSkill(BattleUnit unit, int skillIndex, int cooldown)
    {
        string text = unit.Data.GetSkill(skillIndex).GetDescription(unit);
        return cooldown > 0 ? $"{text}\nCooldown: {cooldown}" : text;
    }
}
