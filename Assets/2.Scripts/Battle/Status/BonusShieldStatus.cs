using UnityEngine;

public class BonusShieldStatus : StatusEffect
{
    public override int GetShield(in StatusInstance status)
    {
        return Mathf.RoundToInt(status.Power);
    }

    public override int AbsorbDamage(int damage, ref StatusInstance status)
    {
        int shield = GetShield(status);
        int absorbed = Mathf.Min(damage, shield);
        if (absorbed <= 0)
        {
            return damage;
        }

        status = status.WithPower(shield - absorbed);
        return damage - absorbed;
    }
}
