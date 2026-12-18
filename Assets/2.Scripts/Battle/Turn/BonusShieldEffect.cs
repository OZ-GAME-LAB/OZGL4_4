// 받은 쉴드(호령 등)의 남은 라운드를 1 줄이고, 다 되면 없앤다.
public class BonusShieldEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.TickBonusShield();
    }
}
