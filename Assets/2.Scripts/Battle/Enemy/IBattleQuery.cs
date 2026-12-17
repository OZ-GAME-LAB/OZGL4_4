public interface IBattleQuery
{
    BattleUnit CurrentUnit { get; }

    bool TryGetAttackTarget(GridPosition targetPosition, out BattleUnit target);

    bool TryGetPosition(BattleUnit unit, out GridPosition position);

    bool CanUseSkillAt(GridPosition center);

    int CountSkillTargets(GridPosition center);

    bool CanMoveCurrentUnit(GridPosition destination);

    BattleUnit GetTeammateAt(GridPosition position);

    bool CanAttackFrom(BattleUnit unit, GridPosition position);
}
