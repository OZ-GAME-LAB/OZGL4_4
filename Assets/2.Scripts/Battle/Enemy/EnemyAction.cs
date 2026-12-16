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

    private EnemyAction(EnemyActionType type, GridPosition targetPosition)
    {
        this.type = type;
        this.targetPosition = targetPosition;
    }

    public EnemyActionType Type { get { return type; } }
    public GridPosition TargetPosition { get { return targetPosition; } }

    public static EnemyAction Pass()
    {
        return new EnemyAction(EnemyActionType.Pass, default);
    }

    public static EnemyAction Attack(GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Attack, targetPosition);
    }

    public static EnemyAction Skill(GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Skill, targetPosition);
    }

    public override string ToString()
    {
        return type == EnemyActionType.Pass ? "넘김" : $"{type} {targetPosition}";
    }
}
