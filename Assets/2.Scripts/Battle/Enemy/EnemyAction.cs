public enum EnemyActionType
{
    Pass = 0,
    Attack = 1,
    Skill = 2,
}

public readonly struct EnemyAction
{
    private readonly EnemyActionType type;
    private readonly GridPosition targetPosition;
    private readonly bool hasMoved;
    private readonly GridPosition moveFrom;
    private readonly GridPosition moveTo;

    private EnemyAction(EnemyActionType type, GridPosition targetPosition, bool hasMoved, GridPosition moveFrom, GridPosition moveTo)
    {
        this.type = type;
        this.targetPosition = targetPosition;
        this.hasMoved = hasMoved;
        this.moveFrom = moveFrom;
        this.moveTo = moveTo;
    }

    public EnemyActionType Type { get { return type; } }
    public GridPosition TargetPosition { get { return targetPosition; } }
    public bool HasMoved { get { return hasMoved; } }
    public GridPosition MoveFrom { get { return moveFrom; } }
    public GridPosition MoveTo { get { return moveTo; } }

    public static EnemyAction Pass()
    {
        return new EnemyAction(EnemyActionType.Pass, default, false, default, default);
    }

    public static EnemyAction Attack(GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Attack, targetPosition, false, default, default);
    }

    public static EnemyAction Skill(GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Skill, targetPosition, false, default, default);
    }

    public EnemyAction WithMove(GridPosition from, GridPosition to)
    {
        return new EnemyAction(type, targetPosition, true, from, to);
    }

    public EnemyAction WithoutMove()
    {
        return new EnemyAction(type, targetPosition, false, default, default);
    }

    public override string ToString()
    {
        string act = type == EnemyActionType.Pass ? "넘김" : $"{type} {targetPosition}";
        return hasMoved ? $"이동 {moveFrom}→{moveTo}, {act}" : act;
    }
}
