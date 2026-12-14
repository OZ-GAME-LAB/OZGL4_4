using UnityEngine;

public class BattleGrid
{
    public const int LineCount = 2;
    public const int LaneCount = 3;

    private readonly BattleTeam team;
    private readonly BattleUnit[,] cells = new BattleUnit[LineCount, LaneCount];

    public BattleGrid(BattleTeam team)
    {
        this.team = team;
    }

    public bool Place(BattleUnit unit, GridPosition position)
    {
        if (unit == null)
        {
            Debug.LogError($"놓을 유닛이 없음(null): {team} 판");
            return false;
        }

        if (!IsInside(position))
        {
            Debug.LogError($"판 밖에는 놓을 수 없음: {position}");
            return false;
        }

        if (unit.Team != team)
        {
            Debug.LogError($"{team} 판에 {unit.Team} 유닛은 놓을 수 없음: ID {unit.Id}");
            return false;
        }

        if (GetCell(position) != null)
        {
            Debug.LogError($"이미 유닛이 있는 칸: {team} {position}");
            return false;
        }

        if (TryGetPosition(unit, out GridPosition current))
        {
            Debug.LogError($"이미 판에 있는 유닛: {team} ID {unit.Id}, {current}");
            return false;
        }

        SetCell(position, unit);
        return true;
    }

    public bool Remove(BattleUnit unit)
    {
        if (unit == null)
        {
            Debug.LogError($"뺄 유닛이 없음(null): {team} 판");
            return false;
        }

        if (!TryGetPosition(unit, out GridPosition position))
        {
            Debug.LogError($"판에 없는 유닛: {team} 판, ID {unit.Id}");
            return false;
        }

        SetCell(position, null);
        return true;
    }

    public BattleUnit GetUnit(GridPosition position)
    {
        if (!IsInside(position))
        {
            Debug.LogError($"판 밖의 칸: {position}");
            return null;
        }

        return GetCell(position);
    }

    public bool TryGetPosition(BattleUnit unit, out GridPosition position)
    {
        if (unit == null)
        {
            position = default;
            return false;
        }

        for (int line = 0; line < LineCount; line++)
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (cells[line, lane] == unit)
                {
                    position = new GridPosition((GridLine)line, lane);
                    return true;
                }
            }
        }

        position = default;
        return false;
    }

    public static bool IsInside(GridPosition position)
    {
        int line = (int)position.Line;
        bool isLineInside = line >= 0 && line < LineCount;
        bool isLaneInside = position.Lane >= 0 && position.Lane < LaneCount;
        return isLineInside && isLaneInside;
    }

    public bool CanMove(BattleUnit unit, GridPosition destination)
    {
        if (!IsInside(destination) || !TryGetPosition(unit, out GridPosition current))
        {
            return false;
        }

        return IsAdjacent(current, destination);
    }

    public bool Move(BattleUnit unit, GridPosition destination)
    {
        if (!CanMove(unit, destination))
        {
            Debug.LogError($"이동할 수 없음: {team} ID {unit?.Id}, {destination}");
            return false;
        }

        TryGetPosition(unit, out GridPosition current);
        SwapCells(current, destination);
        return true;
    }

    public bool Reposition(BattleUnit unit, GridPosition destination)
    {
        if (!IsInside(destination) || !TryGetPosition(unit, out GridPosition current))
        {
            Debug.LogError($"옮길 수 없음: {team} ID {unit?.Id}, {destination}");
            return false;
        }

        SwapCells(current, destination);
        return true;
    }

    private void SwapCells(GridPosition a, GridPosition b)
    {
        BattleUnit unit = GetCell(a);
        SetCell(a, GetCell(b));
        SetCell(b, unit);
    }

    private BattleUnit GetCell(GridPosition position)
    {
        return cells[(int)position.Line, position.Lane];
    }

    private void SetCell(GridPosition position, BattleUnit unit)
    {
        cells[(int)position.Line, position.Lane] = unit;
    }

    private static bool IsAdjacent(GridPosition a, GridPosition b)
    {
        int lineDistance = Mathf.Abs((int)a.Line - (int)b.Line);
        int laneDistance = Mathf.Abs(a.Lane - b.Lane);
        return lineDistance + laneDistance == 1;
    }
}
