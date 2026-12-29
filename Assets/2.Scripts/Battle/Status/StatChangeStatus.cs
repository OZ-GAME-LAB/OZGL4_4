using UnityEngine;

[CreateAssetMenu(fileName = "StatChangeStatus", menuName = "Battle/Status/Stat Change")]
public class StatChangeStatus : StatusEffect
{
    [Tooltip("바꿀 스탯")]
    [SerializeField] private StatKind stat;
    [Tooltip("켜면 내린다(디버프), 끄면 올린다(버프). 얼마나 바꿀지는 거는 스킬이 정한다")]
    [SerializeField] private bool isDecrease;
    [Tooltip("켜면 세기만큼 수치를 그대로 더하고 뺀다. 끄면 세기를 %로 본다")]
    [SerializeField] private bool isFlat;

    public override bool IsDebuff { get { return isDecrease; } }

    public override string GetDescription(float power)
    {
        string sign = isDecrease ? "-" : "+";
        string unit = isFlat ? "" : "%";
        return $"{sign}{Mathf.RoundToInt(power)}{unit}";
    }

    public override float GetStatPercent(StatKind kind, in StatusInstance status)
    {
        return kind == stat && !isFlat ? GetSignedPower(status) : 0f;
    }

    public override float GetStatAmount(StatKind kind, in StatusInstance status)
    {
        return kind == stat && isFlat ? GetSignedPower(status) : 0f;
    }

    private float GetSignedPower(in StatusInstance status)
    {
        return isDecrease ? -status.Power : status.Power;
    }
}
