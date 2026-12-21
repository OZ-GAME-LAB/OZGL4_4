using System.Collections.Generic;

public class RoundStartEffects
{
    private readonly List<IRoundStartEffect> effects = new List<IRoundStartEffect>();

    public RoundStartEffects()
    {
        // 모든 전투에 들어가는 기본 규칙. 적힌 순서대로 적용한다.
        effects.Add(new ShieldRefillEffect());
        effects.Add(new SkillCooldownEffect());
        effects.Add(new CounterStanceEffect());
        effects.Add(new BonusShieldEffect());
    }

    public void Apply(BattleField field)
    {
        ApplyTo(field.Allies);
        ApplyTo(field.Enemies);
    }

    private void ApplyTo(IReadOnlyList<BattleUnit> units)
    {
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].IsDead)
            {
                continue;
            }

            for (int j = 0; j < effects.Count; j++)
            {
                effects[j].Apply(units[i]);
            }
        }
    }
}
