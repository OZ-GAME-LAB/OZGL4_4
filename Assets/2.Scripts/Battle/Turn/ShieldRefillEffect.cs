// 기본 쉴드를 유닛 기본값으로 다시 채운다. 받은 쉴드(호령 등)는 건드리지 않는다.
public class ShieldRefillEffect : IRoundStartEffect
{
    public void Apply(BattleUnit unit)
    {
        unit.SetBaseShield(unit.Data.Shield);
    }
}
