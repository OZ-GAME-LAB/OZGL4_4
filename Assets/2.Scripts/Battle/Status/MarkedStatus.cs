using UnityEngine;

[CreateAssetMenu(fileName = "MarkedStatus", menuName = "Battle/Status/Marked")]
public class MarkedStatus : StatusEffect
{
    public override bool IsDebuff { get { return true; } }

    public override float GetDamageTakenPercent(in StatusInstance status)
    {
        return status.Power;
    }
}
