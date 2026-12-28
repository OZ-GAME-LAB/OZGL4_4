using System;

/// <summary>
/// 화면이 유닛 하나를 그릴 때 보는 값. 화면은 BattleUnit을 직접 만지지 않고 이것만 본다.
/// 값은 숫자로만 주고, 글자 모양("체력 30/50")은 화면마다 정한다.
/// </summary>
public class BattleUnitViewModel : IDisposable
{
    private readonly BattleUnit unit;
    private bool isDisposed;

    public BattleUnitViewModel(BattleUnit unit)
    {
        this.unit = unit ?? throw new ArgumentNullException(nameof(unit));
        unit.Changed += OnUnitChanged;
    }

    public event Action Changed;

    public BattleTeam Team { get { return unit.Team; } }
    public string UnitTypeId { get { return unit.Data.UnitTypeId; } }
    // 비어 있으면 BattleUnit이 에러를 남기고, 화면에는 직업 ID를 대신 보여 준다.
    public string DisplayName { get { return string.IsNullOrEmpty(unit.Data.DisplayName) ? unit.Data.UnitTypeId : unit.Data.DisplayName; } }

    public int CurrentHealth { get { return unit.CurrentHealth; } }
    public int MaxHealth { get { return unit.Data.MaxHealth; } }
    public float HealthRatio { get { return MaxHealth > 0 ? (float)CurrentHealth / MaxHealth : 0f; } }
    public int Shield { get { return unit.Shield; } }
    public bool IsDead { get { return unit.IsDead; } }

    public int Attack { get { return unit.Attack; } }
    public int MagicAttack { get { return unit.MagicAttack; } }
    public int Defense { get { return unit.Defense; } }
    public int Speed { get { return unit.Speed; } }
    public float CritChance { get { return unit.CritChance; } }
    public float CritDamage { get { return unit.Data.CritDamage; } } // 단위: %
    public float SkillPower { get { return unit.Data.SkillPower; } } // 단위: %

    public int AttackTrend { get { return Math.Sign(unit.Attack - unit.Data.Attack); } }
    public int MagicAttackTrend { get { return Math.Sign(unit.MagicAttack - unit.Data.MagicAttack); } }

    public bool HasSkill { get { return unit.Data.Skill != null; } }
    public bool UsesMagicAttack { get { return HasSkill && unit.Data.Skill.UsesMagicAttack; } }
    public int SkillCooldown { get { return unit.SkillCooldown; } }
    public bool IsSkillReady { get { return HasSkill && unit.IsSkillReady; } }

    public UnitMotion LoopMotion
    {
        get
        {
            for (int i = 0; i < unit.StatusCount; i++)
            {
                UnitMotion motion = unit.GetStatus(i).Effect.LoopMotion;
                if (motion != UnitMotion.Idle)
                {
                    return motion;
                }
            }

            return UnitMotion.Idle;
        }
    }

    public int GetStatuses(bool isDebuff, UnitStatusEntry[] statuses)
    {
        int count = 0;
        for (int i = 0; i < unit.StatusCount && count < statuses.Length; i++)
        {
            StatusInstance status = unit.GetStatus(i);
            if (status.Effect.IsDebuff != isDebuff)
            {
                continue;
            }

            statuses[count] = new UnitStatusEntry(status.Effect, status.Rounds);
            count++;
        }

        return count;
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        unit.Changed -= OnUnitChanged;
        Changed = null;
    }

    private void OnUnitChanged()
    {
        Changed?.Invoke();
    }
}
