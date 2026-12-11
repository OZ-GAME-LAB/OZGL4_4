/// <summary>
/// 전투에 나와 있는 유닛 한 기. 아군과 적이 함께 사용
/// </summary>
public class BattleUnit
{
    private readonly BattleUnitData data;
    private readonly BattleTeam team;

    public BattleUnit(BattleUnitData data, BattleTeam team)
    {
        this.data = data;
        this.team = team;
    }

    public int Id { get { return data.Id; } }
    public BattleTeam Team { get { return team; } }
    public BattleUnitData Data { get { return data; } }
}
