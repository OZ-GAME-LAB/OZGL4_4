using System.Collections.Generic;
using UnityEngine;

// 버프·디버프 한 종류. 새 상태는 이 클래스를 이어받아 필요한 함수만 덮어쓴다.
// 여러 유닛이 같은 에셋을 쓰므로 여기에는 값을 저장하지 않는다(세기·라운드는 StatusInstance).
public abstract class StatusEffect : ScriptableObject
{
    [Tooltip("스탯 창에 보일 짧은 이름 (예: ATTACK UP)")]
    [SerializeField] private string displayName;
    [Tooltip("스탯 창에서 Shift를 누르면 보일 설명. {0} 자리에 세기가 들어간다. 스탯 변화는 비워 둔다")]
    [SerializeField] private string description;
    [Tooltip("머리 위 버프 칸에 보일 아이콘")]
    [SerializeField] private Sprite icon;
    [Tooltip("걸려 있는 동안 틀어 둘 반복 동작. 없으면 Idle")]
    [SerializeField] private UnitMotion loopMotion = UnitMotion.Idle;
    [Tooltip("걸려 있는 동안 몸에 되풀이할 효과. 비우면 없음")]
    [SerializeField] private FxSheet holdFx;
    [Tooltip("풀릴 때 한 번 틀 효과. 비우면 없음")]
    [SerializeField] private FxSheet endFx;
    [Tooltip("켜면 걸려 있는 동안 반복 동작을 멈춘다")]
    [SerializeField] private bool stopsMotion;

    public string DisplayName { get { return displayName; } }
    public Sprite Icon { get { return icon; } }
    public UnitMotion LoopMotion { get { return loopMotion; } }
    public FxSheet HoldFx { get { return holdFx; } }
    public FxSheet EndFx { get { return endFx; } }
    public bool StopsMotion { get { return stopsMotion; } }

    public virtual bool IsDebuff { get { return false; } }

    // 걸려 있으면 자기 차례에 아무것도 못 한다. 그 차례가 끝나면 풀린다.
    public virtual bool BlocksTurn { get { return false; } }

    public virtual string GetDescription(float power)
    {
        return string.Format(description, Mathf.RoundToInt(power));
    }

    // 화면에 보일 남은 라운드
    public virtual int GetShownRounds(in StatusInstance status)
    {
        return status.Rounds;
    }

    public virtual float GetStatPercent(StatKind kind, in StatusInstance status)
    {
        return 0f;
    }

    public virtual float GetStatAmount(StatKind kind, in StatusInstance status)
    {
        return 0f;
    }

    // 받는 피해가 몇 % 늘거나 주는지. 30이면 30% 더 아프다.
    public virtual float GetDamageTakenPercent(in StatusInstance status)
    {
        return 0f;
    }

    // 막힌 차례가 끝나 이 상태가 풀린 직후
    public virtual void OnBlockedTurnEnded(BattleUnit owner)
    {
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
