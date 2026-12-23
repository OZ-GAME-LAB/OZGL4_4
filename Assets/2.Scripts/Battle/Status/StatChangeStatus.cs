using UnityEngine;

[CreateAssetMenu(fileName = "StatChangeStatus", menuName = "Battle/Status/Stat Change")]
public class StatChangeStatus : StatusEffect
{
    [Tooltip("바꿀 스탯")]
    [SerializeField] private StatKind stat;
    [Tooltip("켜면 내린다(디버프), 끄면 올린다(버프). 얼마나 바꿀지는 거는 스킬이 정한다")]
    [SerializeField] private bool isDecrease;

    public override bool IsDebuff { get { return isDecrease; } }

    public override float GetStatPercent(StatKind kind, in StatusInstance status)
    {
        if (kind != stat)
        {
            return 0f;
        }

        return isDecrease ? -status.Power : status.Power;
    }
}
