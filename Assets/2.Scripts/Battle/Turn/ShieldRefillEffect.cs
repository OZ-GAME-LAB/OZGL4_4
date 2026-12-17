public class ShieldRefillEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.SetShield(unit.Data.Shield);
    }
}
