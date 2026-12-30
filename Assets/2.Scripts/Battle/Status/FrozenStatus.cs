using UnityEngine;

[CreateAssetMenu(fileName = "FrozenStatus", menuName = "Battle/Status/Frozen")]
public class FrozenStatus : StatusEffect
{
    private const float NoPower = 1f; // 세기를 쓰지 않는 상태

    [Tooltip("풀린 뒤 다시 얼지 않게 지켜 주는 상태")]
    [SerializeField] private FreezeGuardStatus guardStatus;
    [Tooltip("풀린 라운드를 포함해 몇 라운드 동안 다시 얼지 않는지")]
    [Min(1)]
    [SerializeField] private int guardRounds = 3;

    public override bool IsDebuff { get { return true; } }
    public override bool BlocksTurn { get { return true; } }
    public int GuardRounds { get { return guardRounds; } }

    // 이미 얼었거나 막 풀린 유닛은 얼지 않는다.
    public bool TryFreeze(BattleUnit target)
    {
        if (target.TryGetStatus(this, out _) || target.TryGetStatus(guardStatus, out _))
        {
            return false;
        }

        // 이번 라운드에 이미 움직인 유닛은 다음 라운드 차례를 잃는다.
        target.AddStatus(this, NoPower, 2);
        return true;
    }

    // 라운드가 얼마나 남았든 잃는 차례는 한 번뿐이다.
    public override int GetShownRounds(in StatusInstance status)
    {
        return 1;
    }

    public override void OnBlockedTurnEnded(BattleUnit owner)
    {
        owner.AddStatus(guardStatus, NoPower, guardRounds);
    }
}
