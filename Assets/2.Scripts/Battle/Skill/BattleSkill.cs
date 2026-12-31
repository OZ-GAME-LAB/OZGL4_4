using System.Collections.Generic;
using UnityEngine;

// 여러 유닛이 같이 쓰는 에셋이므로 전투 중 상태(남은 쿨타임 등)는 유닛에 둔다.
public abstract class BattleSkill : ScriptableObject
{
    public const int MaxAreaSize = BattleGrid.LineCount * BattleGrid.LaneCount; // GetArea에 넘길 배열은 이 크기 이상

    [Tooltip("다시 쓸 때까지의 라운드 수. 3이면 2라운드 쉼")]
    [Min(1)]
    [SerializeField] private int cooldown = 1;
    [Tooltip("비우면 효과 없이 바로 맞음")]
    [SerializeField] private ActionFx fx;

    [Header("버튼·상태창 설명")]
    [SerializeField] private Sprite icon;
    [SerializeField] private string displayName;
    [Tooltip("{0}, {1} 자리에 들어갈 값은 각 스킬의 GetDescription이 정한다")]
    [TextArea]
    [SerializeField] private string description;

    private readonly GridPosition[] areaBuffer = new GridPosition[MaxAreaSize]; // 한 번 부를 때만 쓰는 임시 칸. 호출 사이에 값을 남기지 않는다

    public int Cooldown { get { return cooldown; } }
    public ActionFx Fx { get { return fx; } }
    public Sprite Icon { get { return icon; } }
    public string DisplayName { get { return displayName; } }
    protected string Description { get { return description; } }

    // 우리 편 스킬은 가운데 칸이 늘 시전자 자신의 칸이고, 공격 자리 규칙(전열만 등)을 보지 않는다.
    public virtual SkillTargetSide TargetSide { get { return SkillTargetSide.Opponent; } }

    // 피해를 마법 공격력으로 계산하는 스킬이면 true. 화면이 마법 공격력을 보여 줄지 정할 때 본다.
    public virtual bool UsesMagicAttack { get { return false; } }

    // 설명 글에 이 스킬의 값을 끼워 넣는다.
    public abstract string GetDescription(BattleUnit caster);

    // 이 유닛을 맞히면 효과가 더 큰지. 적 AI가 대상을 고를 때 본다.
    public virtual bool HasBonusAgainst(BattleUnit target)
    {
        return false;
    }

    // 맞힐 때와 겨눌 때 미리 보여 줄 때 같이 쓴다. 피해가 없는 스킬은 0
    public virtual int GetDamage(BattleUnit caster, BattleUnit target, DamageSettings damageSettings)
    {
        return 0;
    }

    protected GridPosition[] AreaBuffer { get { return areaBuffer; } }

    // 가운데를 이 칸으로 겨눴을 때 맞는 칸들을 cells에 채우고 개수를 돌려준다. 판 밖이면 0.
    // 화면의 범위 미리 보기도 이 함수를 쓴다.
    public abstract int GetArea(GridPosition center, GridPosition[] cells);

    // 시전자 쪽 조건(쿨타임·자리)은 BattleSkillCaster가 본다. 여기서는 겨눈 칸만 본다.
    public abstract bool CanTarget(BattleGrid targetGrid, GridPosition center);

    // 시전자가 from 칸에 있을 때 그 칸을 겨눌 수 있는지. 자리에 따라 겨눌 칸이 달라지는 스킬만 덮어쓴다.
    public virtual bool CanAimFrom(GridPosition from, GridPosition center)
    {
        return true;
    }

    // targetGrid: TargetSide에 맞는 판 (상대 편이면 상대 판, 우리 편이면 우리 판)
    // 유닛마다 일어난 일(피해·쉴드·자세)을 results에 더하기만 한다. 목록은 BattleSkillCaster가 미리 비워 둔다.
    public abstract void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results);

    protected static int GetSingleCell(GridPosition center, GridPosition[] cells)
    {
        if (!BattleGrid.IsInside(center))
        {
            return 0;
        }

        cells[0] = center;
        return 1;
    }

    public int CountTargets(BattleGrid targetGrid, GridPosition center)
    {
        int areaCount = GetArea(center, areaBuffer);
        int count = 0;
        for (int i = 0; i < areaCount; i++)
        {
            if (targetGrid.GetUnit(areaBuffer[i]) != null)
            {
                count++;
            }
        }

        return count;
    }
}
