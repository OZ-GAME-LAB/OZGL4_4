using System.Collections.Generic;
using UnityEngine;

public class TurnOrder
{
    private static readonly System.Comparison<BattleUnit> speedComparison = CompareSpeed;
    private readonly List<BattleUnit> order = new List<BattleUnit>();
    private int nextIndex;

    public IReadOnlyList<BattleUnit> Order { get { return order; } }

    public void StartRound(IReadOnlyList<BattleUnit> allies, IReadOnlyList<BattleUnit> enemies)
    {
        order.Clear();
        nextIndex = 0;

        AddAlive(allies);
        AddAlive(enemies);

        Shuffle();
        order.Sort(speedComparison);
    }

    public bool TryGetNext(out BattleUnit unit)
    {
        while (nextIndex < order.Count)
        {
            unit = order[nextIndex];
            nextIndex++;

            if (!unit.IsDead)
            {
                return true;
            }
        }

        unit = null;
        return false;
    }

    public void Remove(BattleUnit unit)
    {
        int index = order.IndexOf(unit);
        if (index < 0)
        {
            return;
        }

        order.RemoveAt(index);

        // 이미 차례가 지난 유닛이 빠지면 다음 차례도 한 칸 당겨진다.
        if (index < nextIndex)
        {
            nextIndex--;
        }
    }

    private void AddAlive(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] == null)
            {
                Debug.LogError($"행동 순서에 넣을 유닛이 없음(null): {i}번째");
                continue;
            }

            if (!units[i].IsDead && units[i].CanAct)
            {
                order.Add(units[i]);
            }
        }
    }

    private void Shuffle()
    {
        for (int i = order.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            BattleUnit temp = order[i];
            order[i] = order[other];
            order[other] = temp;
        }
    }

    private static int CompareSpeed(BattleUnit a, BattleUnit b)
    {
        return b.Speed.CompareTo(a.Speed);
    }
}
