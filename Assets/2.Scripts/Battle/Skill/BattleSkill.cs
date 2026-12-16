using System.Collections.Generic;
using UnityEngine;

// 여러 유닛이 같이 쓰는 에셋이므로 전투 중 상태(남은 쿨타임 등)는 유닛에 둔다.
public abstract class BattleSkill : ScriptableObject
{
    public const int MaxAreaSize = BattleGrid.LineCount * BattleGrid.LaneCount; // GetArea에 넘길 배열은 이 크기 이상

    [Tooltip("쓴 뒤 다시 쓸 수 있을 때까지의 라운드 수. 3이면 쓴 뒤 2라운드를 쉬고, 그다음 라운드에 다시 쓴다.")]
    [Min(1)]
    [SerializeField] private int cooldown = 1;

    private readonly GridPosition[] areaBuffer = new GridPosition[MaxAreaSize]; // 한 번 부를 때만 쓰는 임시 칸. 호출 사이에 값을 남기지 않는다

    public int Cooldown { get { return cooldown; } }

    protected GridPosition[] AreaBuffer { get { return areaBuffer; } }

    // 가운데를 이 칸으로 겨눴을 때 맞는 칸들을 cells에 채우고 개수를 돌려준다. 판 밖이면 0.
    // 화면의 범위 미리 보기도 이 함수를 쓴다.
    public abstract int GetArea(GridPosition center, GridPosition[] cells);

    // 시전자 쪽 조건(쿨타임·자리)은 BattleSkillCaster가 본다. 여기서는 겨눈 칸만 본다.
    public abstract bool CanTarget(BattleGrid targetGrid, GridPosition center);

    // 맞은 유닛을 results에 더하기만 한다. 목록은 BattleSkillCaster가 미리 비워 둔다.
    public abstract void Cast(BattleUnit caster, BattleGrid targetGrid, GridPosition center, DamageSettings damageSettings, List<AttackResult> results);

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
