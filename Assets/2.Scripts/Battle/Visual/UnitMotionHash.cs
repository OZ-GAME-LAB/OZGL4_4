using UnityEngine;

/// <summary>
/// 애니메이터 상태 이름을 미리 해시로 바꿔 둔 값.
/// </summary>
public static class UnitMotionHash
{
    private static readonly int idle = Animator.StringToHash("Idle");
    private static readonly int move = Animator.StringToHash("Move");
    private static readonly int stance = Animator.StringToHash("Stance");
    private static readonly int victory = Animator.StringToHash("Victory");
    private static readonly int attack = Animator.StringToHash("Attack");
    private static readonly int skill = Animator.StringToHash("Skill");
    private static readonly int hit = Animator.StringToHash("Hit");
    private static readonly int death = Animator.StringToHash("Death");
    private static readonly int shout = Animator.StringToHash("Shout");
    private static readonly int appear = Animator.StringToHash("Appear");
    private static readonly int slam = Animator.StringToHash("Slam");

    public static int GetMotion(UnitMotion motion)
    {
        switch (motion)
        {
            case UnitMotion.Idle:
                return idle;
            case UnitMotion.Move:
                return move;
            case UnitMotion.Stance:
                return stance;
            case UnitMotion.Victory:
                return victory;
            case UnitMotion.Attack:
                return attack;
            case UnitMotion.Skill:
                return skill;
            case UnitMotion.Hit:
                return hit;
            case UnitMotion.Death:
                return death;
            case UnitMotion.Shout:
                return shout;
            case UnitMotion.Appear:
                return appear;
            case UnitMotion.Slam:
                return slam;
            default:
                Debug.LogError($"UnitMotionHash에 없는 동작: {motion}");
                return idle;
        }
    }
}
