using System;

public enum GridLine
{
    Front = 0, // 전열
    Back = 1,  // 후열
}

/// <summary>
/// 2×3 판에서 칸 하나의 주소
/// </summary>
public readonly struct GridPosition : IEquatable<GridPosition>
{
    private readonly GridLine line;
    private readonly int lane;

    public GridPosition(GridLine line, int lane)
    {
        this.line = line;
        this.lane = lane;
    }

    public GridLine Line { get { return line; } }
    public int Lane { get { return lane; } } // 0 위, 1 중간, 2 아래

    public bool Equals(GridPosition other)
    {
        return line == other.line && lane == other.lane;
    }

    public override bool Equals(object obj)
    {
        return obj is GridPosition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (int)line * BattleGrid.LaneCount + lane;
    }

    public static bool operator ==(GridPosition a, GridPosition b)
    {
        return a.Equals(b);
    }

    public static bool operator !=(GridPosition a, GridPosition b)
    {
        return !a.Equals(b);
    }

    public override string ToString()
    {
        return $"({line}, {lane})";
    }
}
