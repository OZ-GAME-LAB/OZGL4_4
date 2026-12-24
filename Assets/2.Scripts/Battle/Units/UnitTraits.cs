using System;
using UnityEngine;

[Serializable]
public struct UnitTraits
{
    [Tooltip("코어가 쓰는 직업 ID와 똑같이 적는다. (예: warrior)")]
    [SerializeField] private string unitTypeId;
    [Tooltip("화면에 보일 직업 이름 (예: 전사)")]
    [SerializeField] private string displayName;
    [Tooltip("후열에서도 공격할 수 있다.")]
    [SerializeField] private bool canAttackFromBack;
    [Tooltip("앞의 적이 대신 맞는 규칙을 무시하고 후열을 직접 때린다.")]
    [SerializeField] private bool ignoresFrontUnit;
    [Tooltip("이 직업이 처음부터 가진 스킬. 비우면 스킬 없음")]
    [SerializeField] private BattleSkill skill;
    [Tooltip("몸 프리팹 (Units/Allies)")]
    [SerializeField] private UnitMotionAnimator body;

    public readonly string UnitTypeId { get { return unitTypeId; } }
    public readonly string DisplayName { get { return displayName; } }
    public readonly bool CanAttackFromBack { get { return canAttackFromBack; } }
    public readonly bool IgnoresFrontUnit { get { return ignoresFrontUnit; } }
    public readonly BattleSkill Skill { get { return skill; } }
    public readonly UnitMotionAnimator Body { get { return body; } }

    public readonly bool CanAttackFrom(GridLine line)
    {
        return line == GridLine.Front || canAttackFromBack;
    }
}
