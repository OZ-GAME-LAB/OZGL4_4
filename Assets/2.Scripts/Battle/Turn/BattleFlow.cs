using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleFlow : IBattleQuery
{
    private readonly BattleGrid allyGrid;
    private readonly BattleGrid enemyGrid;
    private readonly IReadOnlyList<BattleUnit> allies;
    private readonly List<BattleUnit> enemies; // 넘겨받은 목록을 복사해 둔다. 부른 쪽이 목록을 바꿔도 전투가 흔들리지 않게
    private readonly BattleAttack attack;
    private readonly TurnOrder turnOrder = new TurnOrder();

    private int round;
    private BattleUnit currentUnit;
    private bool hasMoved;
    private BattleResult result = BattleResult.None;

    public event Action<BattleResult> Finished;

    public BattleFlow(BattleGrid allyGrid, IReadOnlyList<BattleUnit> allies, BattleGrid enemyGrid, IReadOnlyList<BattleUnit> enemies, BattleAttack attack)
    {
        this.allyGrid = allyGrid;
        this.allies = allies;
        this.enemyGrid = enemyGrid;
        this.enemies = new List<BattleUnit>(enemies);
        this.attack = attack;

        StartNextTurn();
    }

    public int Round { get { return round; } }
    public BattleUnit CurrentUnit { get { return currentUnit; } }
    public bool HasMoved { get { return hasMoved; } }
    public IReadOnlyList<BattleUnit> Order { get { return turnOrder.Order; } }
    public BattleResult Result { get { return result; } }
    public bool IsFinished { get { return result != BattleResult.None; } }

    public bool CanMoveCurrentUnit(GridPosition destination)
    {
        if (currentUnit == null || hasMoved)
        {
            return false;
        }

        return GetGrid(currentUnit.Team).CanMove(currentUnit, destination);
    }

    public bool MoveCurrentUnit(GridPosition destination)
    {
        if (!CanMoveCurrentUnit(destination))
        {
            Debug.LogError($"이동할 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {destination}, 이미 이동함 {hasMoved}");
            return false;
        }

        GetGrid(currentUnit.Team).Move(currentUnit, destination);
        hasMoved = true;
        return true;
    }

    public bool TryGetAttackTarget(GridPosition targetPosition, out BattleUnit target)
    {
        if (currentUnit == null)
        {
            target = null;
            return false;
        }

        BattleGrid attackerGrid = GetGrid(currentUnit.Team);
        BattleGrid targetGrid = GetOpponentGrid(currentUnit.Team);
        return attack.TryGetTarget(currentUnit, attackerGrid, targetGrid, targetPosition, out target);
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

    public bool AttackWithCurrentUnit(GridPosition targetPosition, out AttackResult result)
    {
        if (!TryGetAttackTarget(targetPosition, out BattleUnit target))
        {
            Debug.LogError($"공격할 수 없음: {currentUnit?.Team} ID {currentUnit?.Id}, {targetPosition}");
            result = default;
            return false;
        }

        result = attack.Attack(currentUnit, target);

        if (target.IsDead)
        {
            RemoveUnit(target);

            if (TryFinish())
            {
                return true;
            }
        }

        EndTurn();
        return true;
    }

    public void EndTurn()
    {
        if (IsFinished)
        {
            Debug.LogError($"이미 끝난 전투의 차례를 넘기려 함: {result}");
            return;
        }

        StartNextTurn();
    }

    private void StartNextTurn()
    {
        hasMoved = false;

        if (turnOrder.TryGetNext(out currentUnit))
        {
            return;
        }

        round++;
        turnOrder.StartRound(allies, enemies);
        RefillShields(allies);
        RefillShields(enemies);

        if (!turnOrder.TryGetNext(out currentUnit))
        {
            Debug.LogError("행동할 유닛이 하나도 없음");
        }
    }

    private void RefillShields(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (!units[i].IsDead)
            {
                units[i].SetShield(units[i].Data.Shield);
            }
        }
    }

    private bool TryFinish()
    {
        if (AreAllDead(enemies))
        {
            result = BattleResult.Victory;
        }
        else if (AreAllDead(allies))
        {
            result = BattleResult.Defeat;
        }
        else
        {
            return false;
        }

        currentUnit = null;
        hasMoved = false;
        Finished?.Invoke(result);
        return true;
    }

    private bool AreAllDead(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (!units[i].IsDead)
            {
                return false;
            }
        }

        return true;
    }

    private void RemoveUnit(BattleUnit unit)
    {
        GetGrid(unit.Team).Remove(unit);
        turnOrder.Remove(unit);
    }

    private BattleGrid GetGrid(BattleTeam team)
    {
        return team == BattleTeam.Ally ? allyGrid : enemyGrid;
    }

    private BattleGrid GetOpponentGrid(BattleTeam team)
    {
        return team == BattleTeam.Ally ? enemyGrid : allyGrid;
    }
}
