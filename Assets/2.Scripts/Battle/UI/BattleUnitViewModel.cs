using System;
using System.Collections.Generic;

/// <summary>
/// 화면이 유닛 하나를 그릴 때 보는 값. 화면은 BattleUnit을 직접 만지지 않고 이것만 본다.
/// 값은 숫자로만 주고, 글자 모양("체력 30/50")은 화면마다 정한다.
/// </summary>
public class BattleUnitViewModel : IDisposable
{
    private struct RoundValues
    {
        public int Shield;
        public int Attack;
        public int MagicAttack;
        public int Defense;
        public int Speed;
        public float CritChance;
    }

    private readonly BattleUnit unit;
    private readonly List<StatusInstance> keptStatuses = new List<StatusInstance>();
    private readonly int[] keptSkillCooldowns;
    private RoundValues kept; // 새 라운드를 보여 주기 전까지 대신 보여 줄 값
    private bool isKept;
    private bool isDisposed;

    public BattleUnitViewModel(BattleUnit unit)
    {
        this.unit = unit ?? throw new ArgumentNullException(nameof(unit));
        keptSkillCooldowns = new int[unit.Data.SkillCount];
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
    public int Shield { get { return isKept ? kept.Shield : unit.Shield; } }
    public bool IsDead { get { return unit.IsDead; } }

    public int Attack { get { return isKept ? kept.Attack : unit.Attack; } }
    public int MagicAttack { get { return isKept ? kept.MagicAttack : unit.MagicAttack; } }
    public int Defense { get { return isKept ? kept.Defense : unit.Defense; } }
    public int Speed { get { return isKept ? kept.Speed : unit.Speed; } }
    public float CritChance { get { return isKept ? kept.CritChance : unit.CritChance; } }
    public float CritDamage { get { return unit.Data.CritDamage; } } // 단위: %
    public float SkillPower { get { return unit.Data.SkillPower; } } // 단위: %

    public int AttackTrend { get { return Math.Sign(Attack - unit.Data.Attack); } }
    public int MagicAttackTrend { get { return Math.Sign(MagicAttack - unit.Data.MagicAttack); } }

    public int DefenseTrend { get { return Math.Sign(Defense - unit.Data.Defense); } }
    public int SpeedTrend { get { return Math.Sign(Speed - unit.Data.Speed); } }
    public int CritChanceTrend { get { return Math.Sign(CritChance - unit.Data.CritChance); } }

    public bool HasSkill { get { return unit.Data.Skill != null; } }
    public bool UsesMagicAttack { get { return HasSkill && unit.Data.Skill.UsesMagicAttack; } }
    public int SkillCooldown { get { return unit.Data.SkillCount > 0 ? GetSkillCooldown(0) : 0; } }
    public bool IsSkillReady { get { return HasSkill && SkillCooldown == 0; } }

    // 가장 빨리 쓸 수 있는 스킬까지 남은 라운드. 쓸 수 있는 것이 있거나 스킬이 없으면 0
    public int NextSkillCooldown { get { return FindNextSkillCooldown(); } }

    public UnitMotion LoopMotion
    {
        get
        {
            for (int i = 0; i < StatusCount; i++)
            {
                UnitMotion motion = GetStatus(i).Effect.LoopMotion;
                if (motion != UnitMotion.Idle)
                {
                    return motion;
                }
            }

            return UnitMotion.Idle;
        }
    }

    // 몸에 효과를 띄우는 상태. 여러 개면 먼저 걸린 것. 없으면 null
    public StatusEffect BodyEffect
    {
        get
        {
            for (int i = 0; i < StatusCount; i++)
            {
                StatusEffect effect = GetStatus(i).Effect;
                if (effect.HoldFx != null)
                {
                    return effect;
                }
            }

            return null;
        }
    }

    private int StatusCount { get { return isKept ? keptStatuses.Count : unit.StatusCount; } }

    // 규칙에서는 라운드가 바로 바뀌지만, 앞 연출이 끝날 때까지 지금 값을 보여 준다. 체력은 붙잡지 않는다.
    public void KeepRoundEnd()
    {
        kept = new RoundValues
        {
            Shield = unit.Shield,
            Attack = unit.Attack,
            MagicAttack = unit.MagicAttack,
            Defense = unit.Defense,
            Speed = unit.Speed,
            CritChance = unit.CritChance
        };
        for (int i = 0; i < keptSkillCooldowns.Length; i++)
        {
            keptSkillCooldowns[i] = unit.GetSkillCooldown(i);
        }

        keptStatuses.Clear();
        for (int i = 0; i < unit.StatusCount; i++)
        {
            keptStatuses.Add(unit.GetStatus(i));
        }

        isKept = true;
    }

    // 1라운드 쉴드는 전투를 만들 때 이미 차 있어서, 차기 전 모습으로 보여 준다.
    public void KeepBattleStart()
    {
        KeepRoundEnd();
        kept.Shield = 0;
        Changed?.Invoke();
    }

    public void ShowRoundStart()
    {
        if (isKept)
        {
            isKept = false;
            Changed?.Invoke();
        }
    }

    public int GetSkillCooldown(int skillIndex)
    {
        return isKept ? keptSkillCooldowns[skillIndex] : unit.GetSkillCooldown(skillIndex);
    }

    // startIndex 칸부터 채우고, 다음에 채울 칸 번호를 돌려준다.
    public int GetStatuses(bool isDebuff, UnitStatusEntry[] statuses, int startIndex = 0)
    {
        int count = startIndex;
        for (int i = 0; i < StatusCount && count < statuses.Length; i++)
        {
            StatusInstance status = GetStatus(i);
            if (status.Effect.IsDebuff != isDebuff)
            {
                continue;
            }

            statuses[count] = new UnitStatusEntry(status.Effect, status.Power, status.Effect.GetShownRounds(status));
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

    private StatusInstance GetStatus(int index)
    {
        return isKept ? keptStatuses[index] : unit.GetStatus(index);
    }

    private int FindNextSkillCooldown()
    {
        int next = 0;
        for (int i = 0; i < unit.Data.SkillCount; i++)
        {
            int cooldown = GetSkillCooldown(i);
            next = i == 0 ? cooldown : Math.Min(next, cooldown);
        }

        return next;
    }

    private void OnUnitChanged()
    {
        Changed?.Invoke();
    }
}
