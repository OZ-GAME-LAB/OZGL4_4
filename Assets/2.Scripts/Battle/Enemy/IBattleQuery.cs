public interface IBattleQuery
{
    BattleUnit CurrentUnit { get; }

    bool TryGetAttackTarget(GridPosition targetPosition, out BattleUnit target);

    bool TryGetPosition(BattleUnit unit, out GridPosition position);
}
