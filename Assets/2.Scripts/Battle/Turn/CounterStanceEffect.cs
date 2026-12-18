// 반격 자세의 남은 라운드를 1 줄이고, 다 되면 푼다.
public class CounterStanceEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.TickCounterStance();
    }
}
