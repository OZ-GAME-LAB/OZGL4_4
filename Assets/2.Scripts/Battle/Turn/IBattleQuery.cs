public interface IBattleQuery
{
    BattleUnit CurrentUnit { get; }

    bool TryGetPosition(BattleUnit unit, out GridPosition position);

    bool CanMoveCurrentUnit(GridPosition destination);

    BattleUnit GetTeammateAt(GridPosition position);

    bool CanAttackFrom(BattleUnit unit, GridPosition position);

    bool TryGetAttackTargetFrom(GridPosition from, GridPosition targetPosition, out BattleUnit target);

    bool CanUseSkillAtFrom(int skillIndex, GridPosition from, GridPosition center);

    int CountSkillTargets(int skillIndex, GridPosition center);

    BattleUnit GetSkillTarget(int skillIndex, GridPosition center);
}
