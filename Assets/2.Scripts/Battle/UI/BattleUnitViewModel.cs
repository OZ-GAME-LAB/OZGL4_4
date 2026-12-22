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

    public int Attack { get { return unit.Data.Attack; } }
    public int MagicAttack { get { return unit.Data.MagicAttack; } }
    public int Defense { get { return unit.Data.Defense; } }
    public int Speed { get { return unit.Data.Speed; } }
    public float CritChance { get { return unit.Data.CritChance; } } // 단위: %
    public float CritDamage { get { return unit.Data.CritDamage; } } // 단위: %
    public float SkillPower { get { return unit.Data.SkillPower; } } // 단위: %

    public bool HasSkill { get { return unit.Data.Skill != null; } }
    public bool UsesMagicAttack { get { return HasSkill && unit.Data.Skill.UsesMagicAttack; } }
    public int SkillCooldown { get { return unit.SkillCooldown; } }
    public bool IsSkillReady { get { return HasSkill && unit.IsSkillReady; } }

    public const int MaxStatuses = 4;

    public int GetStatuses(UnitStatusEntry[] statuses)
    {
        int count = 0;
        if (unit.CounterRounds > 0)
        {
            statuses[count++] = new UnitStatusEntry(UnitStatusKind.CounterStance, unit.CounterRounds);
        }

        if (unit.BonusShieldRounds > 0)
        {
            statuses[count++] = new UnitStatusEntry(UnitStatusKind.BonusShield, unit.BonusShieldRounds);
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
