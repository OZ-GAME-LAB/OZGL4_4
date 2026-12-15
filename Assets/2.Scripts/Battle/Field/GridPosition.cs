public enum GridLine
{
    Front = 0, // 전열
    Back = 1,  // 후열
}

/// <summary>
/// 2×3 판에서 칸 하나의 주소
/// </summary>
public readonly struct GridPosition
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

    public override string ToString()
    {
        return $"({line}, {lane})";
    }
}
