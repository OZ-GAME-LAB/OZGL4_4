using UnityEngine;

[CreateAssetMenu(fileName = "BonusShieldStatus", menuName = "Battle/Status/Bonus Shield")]
public class BonusShieldStatus : StatusEffect
{
    public override int GetShield(in StatusInstance status)
    {
        return Mathf.RoundToInt(status.Power);
    }

    public override int AbsorbDamage(int damage, ref StatusInstance status)
    {
        int absorbed = Mathf.Min(damage, GetShield(status));
        if (absorbed <= 0)
        {
            return damage;
        }

        status = status.WithPower(status.Power - absorbed);
        return damage - absorbed;
    }
}
