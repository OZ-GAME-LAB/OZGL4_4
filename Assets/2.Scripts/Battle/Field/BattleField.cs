using System.Collections.Generic;

// 전투 중인 두 판과 두 팀 유닛 목록. 쓰러진 유닛도 목록에는 남고 판에서만 빠진다.
public class BattleField
{
    private readonly BattleGrid allyGrid;
    private readonly BattleGrid enemyGrid;
    // 두 팀 모두 넘겨받은 목록을 복사해 둔다. 부른 쪽이 목록을 바꿔도 전투가 흔들리지 않게
    private readonly List<BattleUnit> allies;
    private readonly List<BattleUnit> enemies;

    public BattleField(BattleGrid allyGrid, IReadOnlyList<BattleUnit> allies, BattleGrid enemyGrid, IReadOnlyList<BattleUnit> enemies)
    {
        this.allyGrid = allyGrid;
        this.allies = new List<BattleUnit>(allies);
        this.enemyGrid = enemyGrid;
        this.enemies = new List<BattleUnit>(enemies);
    }

    public IReadOnlyList<BattleUnit> Allies { get { return allies; } }
    public IReadOnlyList<BattleUnit> Enemies { get { return enemies; } }

    public BattleGrid GetGrid(BattleTeam team)
    {
        return team == BattleTeam.Ally ? allyGrid : enemyGrid;
    }

    public BattleGrid GetOpponentGrid(BattleTeam team)
    {
        return team == BattleTeam.Ally ? enemyGrid : allyGrid;
    }

    public bool TryGetPosition(BattleUnit unit, out GridPosition position)
    {
        if (unit == null)
        {
            position = default;
            return false;
        }

        return GetGrid(unit.Team).TryGetPosition(unit, out position);
    }

    public void Remove(BattleUnit unit)
    {
        GetGrid(unit.Team).Remove(unit);
    }

    public bool AreAllDead(BattleTeam team)
    {
        IReadOnlyList<BattleUnit> units = team == BattleTeam.Ally ? allies : enemies;
        for (int i = 0; i < units.Count; i++)
        {
            if (!units[i].IsDead)
            {
                return false;
            }
        }

        return true;
    }
}
