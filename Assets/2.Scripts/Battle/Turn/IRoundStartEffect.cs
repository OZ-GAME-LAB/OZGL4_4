// 라운드가 시작될 때 살아 있는 유닛마다 한 번씩 적용하는 효과. 유물·버프도 이 모양으로 붙인다.
public interface IRoundStartEffect
{
    void Apply(BattleUnit unit);
}
