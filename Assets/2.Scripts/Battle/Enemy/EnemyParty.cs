using System.Collections.Generic;
using UnityEngine;

public class EnemyParty
{
    private readonly BattleGrid grid = new BattleGrid(BattleTeam.Enemy);
    private readonly List<BattleUnit> units = new List<BattleUnit>();
    private readonly Dictionary<BattleUnit, EnemyDefinition> definitions = new Dictionary<BattleUnit, EnemyDefinition>();

    private EnemyParty()
    {
    }

    public BattleGrid Grid { get { return grid; } }
    public IReadOnlyList<BattleUnit> Units { get { return units; } }

    public static bool TryCreate(EnemyStage stage, UnitTraitTable traitTable, out EnemyParty party)
    {
        party = null;
        if (traitTable == null)
        {
            Debug.LogError("특성 설정표가 없어서 적을 만들 수 없음");
            return false;
        }

        IReadOnlyList<EnemySlot> slots = stage.Slots;
        if (slots == null || slots.Count == 0)
        {
            Debug.LogError("스테이지에 적이 한 마리도 없음");
            return false;
        }

        EnemyParty created = new EnemyParty();
        bool isValid = true;
        for (int i = 0; i < slots.Count; i++)
        {
            if (!created.TryAdd(slots[i], i, traitTable))
            {
                isValid = false;
            }
        }

        if (!isValid)
        {
            return false;
        }

        party = created;
        return true;
    }

    public bool TryGetBehaviour(BattleUnit unit, out EnemyBehaviour behaviour)
    {
        if (unit == null || !definitions.TryGetValue(unit, out EnemyDefinition definition))
        {
            Debug.LogError($"이 무리에 없는 유닛의 AI를 찾음: {unit?.Team} ID {unit?.Id}");
            behaviour = null;
            return false;
        }

        behaviour = definition.Behaviour;
        return true;
    }

    private bool TryAdd(EnemySlot slot, int index, UnitTraitTable traitTable)
    {
        EnemyDefinition enemy = slot.Enemy;
        if (enemy == null)
        {
            Debug.LogError($"계획 {index}번째에 몬스터가 비어 있음");
            return false;
        }

        if (!IsValidEnemy(enemy, traitTable, out UnitTraits traits))
        {
            return false;
        }

        BattleUnit unit = new BattleUnit(enemy.CreateUnitData($"enemy-{index + 1}", traits.Skill), BattleTeam.Enemy);
        if (!grid.Place(unit, slot.Position))
        {
            Debug.LogError($"계획 {index}번째 {enemy.name}을(를) 놓지 못함: {slot.Position}", enemy);
            return false;
        }

        units.Add(unit);
        definitions.Add(unit, enemy);
        return true;
    }

    private static bool IsValidEnemy(EnemyDefinition enemy, UnitTraitTable traitTable, out UnitTraits traits)
    {
        bool isValid = true;
        if (enemy.Behaviour == null)
        {
            Debug.LogError($"AI가 연결되지 않은 몬스터: {enemy.name}", enemy);
            isValid = false;
        }

        if (enemy.MaxHealth <= 0)
        {
            Debug.LogError($"최대 체력이 0 이하인 몬스터: {enemy.name}, 체력 {enemy.MaxHealth}", enemy);
            isValid = false;
        }

        if (!traitTable.TryGetTraits(enemy.UnitTypeId, out traits))
        {
            isValid = false;
        }

        return isValid;
    }
}
