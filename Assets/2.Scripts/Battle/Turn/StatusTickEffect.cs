public class StatusTickEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.TickStatuses();
    }
}
