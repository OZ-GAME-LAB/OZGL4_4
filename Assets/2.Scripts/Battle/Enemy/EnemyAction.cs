public enum EnemyActionType
{
    Pass = 0,
    Attack = 1,
    Skill = 2,
}

public readonly struct EnemyAction
{
    private readonly EnemyActionType type;
    private readonly int skillIndex;
    private readonly GridPosition targetPosition;
    private readonly bool hasMoved;
    private readonly GridPosition moveFrom;
    private readonly GridPosition moveTo;

    private EnemyAction(EnemyActionType type, int skillIndex, GridPosition targetPosition, bool hasMoved, GridPosition moveFrom, GridPosition moveTo)
    {
        this.type = type;
        this.skillIndex = skillIndex;
        this.targetPosition = targetPosition;
        this.hasMoved = hasMoved;
        this.moveFrom = moveFrom;
        this.moveTo = moveTo;
    }

    public EnemyActionType Type { get { return type; } }
    public int SkillIndex { get { return skillIndex; } }
    public GridPosition TargetPosition { get { return targetPosition; } }
    public bool HasMoved { get { return hasMoved; } }
    public GridPosition MoveFrom { get { return moveFrom; } }
    public GridPosition MoveTo { get { return moveTo; } }

    public static EnemyAction Pass()
    {
        return new EnemyAction(EnemyActionType.Pass, 0, default, false, default, default);
    }

    public static EnemyAction Attack(GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Attack, 0, targetPosition, false, default, default);
    }

    public static EnemyAction Skill(int skillIndex, GridPosition targetPosition)
    {
        return new EnemyAction(EnemyActionType.Skill, skillIndex, targetPosition, false, default, default);
    }

    public EnemyAction WithMove(GridPosition from, GridPosition to)
    {
        return new EnemyAction(type, skillIndex, targetPosition, true, from, to);
    }

    public EnemyAction WithoutMove()
    {
        return new EnemyAction(type, skillIndex, targetPosition, false, default, default);
    }

    public override string ToString()
    {
        string act = GetActText();
        return hasMoved ? $"이동 {moveFrom}→{moveTo}, {act}" : act;
    }

    private string GetActText()
    {
        switch (type)
        {
            case EnemyActionType.Pass: return "넘김";
            case EnemyActionType.Skill: return $"{type}[{skillIndex}] {targetPosition}";
            default: return $"{type} {targetPosition}";
        }
    }
}
