using System.Collections.Generic;
using UnityEngine;

// 버프·디버프 한 종류. 새 상태는 이 클래스를 이어받아 필요한 함수만 덮어쓴다.
// 여러 유닛이 같은 에셋을 쓰므로 여기에는 값을 저장하지 않는다(세기·라운드는 StatusInstance).
public abstract class StatusEffect : ScriptableObject
{
    [Tooltip("머리 위 버프 칸에 보일 아이콘")]
    [SerializeField] private Sprite icon;
    [Tooltip("걸려 있는 동안 틀어 둘 반복 동작. 없으면 Idle")]
    [SerializeField] private UnitMotion loopMotion = UnitMotion.Idle;

    public Sprite Icon { get { return icon; } }
    public UnitMotion LoopMotion { get { return loopMotion; } }

    public virtual bool IsDebuff { get { return false; } }

    public virtual float GetStatPercent(StatKind kind, in StatusInstance status)
    {
        return 0f;
    }

    public virtual float GetStatAmount(StatKind kind, in StatusInstance status)
    {
        return 0f;
    }

    public virtual int GetShield(in StatusInstance status)
    {
        return 0;
    }

    public virtual int AbsorbDamage(int damage, ref StatusInstance status)
    {
        return damage;
    }

    public virtual void OnHitByAttack(in StatusInstance status, BattleUnit owner, BattleUnit attacker, int damage, DamageSettings settings, List<AttackResult> results)
    {
    }
}
