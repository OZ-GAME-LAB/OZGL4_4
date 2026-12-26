public class SkillCooldownEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.TickSkillCooldowns();
    }
}
