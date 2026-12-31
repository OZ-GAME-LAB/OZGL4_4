using System;
using System.Collections.Generic;
using UnityEngine;

public class BattleUnit
{
    private const int StartingStatusCapacity = 4;

    private readonly BattleUnitData data;
    private readonly BattleTeam team;
    private readonly BattleUnit summoner; // 불러낸 유닛. 처음부터 있던 유닛은 null
    private readonly List<StatusInstance> statuses = new List<StatusInstance>(StartingStatusCapacity);
    private int currentHealth;
    private int shield; // 기본 쉴드. 라운드마다 다시 채운다(ShieldRefillEffect)
    private readonly int[] skillCooldowns;

    private int attack;
    private int magicAttack;
    private int defense;
    private int speed;
    private float critChance;
    private float damageDealtMultiplier = 1f;
    private float damageTakenMultiplier = 1f;
    private float statusDamageTakenMultiplier = 1f;

    public event Action Changed;

    public BattleUnit(BattleUnitData data, BattleTeam team)
    {
        this.data = data;
        this.team = team;
        skillCooldowns = new int[data.SkillCount];
        currentHealth = data.MaxHealth;
        RecalculateStats();

        if (currentHealth <= 0)
        {
            Debug.LogError($"최대 체력이 0 이하인 유닛: {team} ID {data.Id}, 체력 {data.MaxHealth}");
        }

        if (string.IsNullOrEmpty(data.DisplayName))
        {
            Debug.LogError($"표시 이름이 비어 있는 유닛: {team} ID {data.Id}, 직업 {data.UnitTypeId}. 직업 표나 몬스터 에셋의 표시 이름을 채울 것");
        }
    }

    // 전투 중에 불러낸 유닛. 유물 배율은 불러낸 유닛과 같다.
    public BattleUnit(BattleUnitData data, BattleUnit summoner) : this(data, summoner.team)
    {
        this.summoner = summoner;
        damageDealtMultiplier = summoner.damageDealtMultiplier;
        damageTakenMultiplier = summoner.damageTakenMultiplier;
    }

    public string Id { get { return data.Id; } }
    public BattleTeam Team { get { return team; } }
    public BattleUnit Summoner { get { return summoner; } }
    // 불러낸 유닛은 차례가 없고, 이것만 남으면 진다.
    public bool CanAct { get { return summoner == null; } }
    public BattleUnitData Data { get { return data; } }
    public int CurrentHealth { get { return currentHealth; } }
    public bool IsDead { get { return currentHealth <= 0; } }
    public int SkillCooldown { get { return skillCooldowns.Length > 0 ? skillCooldowns[0] : 0; } }
    public bool IsSkillReady { get { return SkillCooldown == 0; } }
    public int StatusCount { get { return statuses.Count; } }

    public int Attack { get { return attack; } }
    public int MagicAttack { get { return magicAttack; } }
    public int Defense { get { return defense; } }
    public int Speed { get { return speed; } }
    public float CritChance { get { return critChance; } }
    public float DamageDealtMultiplier { get { return damageDealtMultiplier; } }
    public float DamageTakenMultiplier { get { return damageTakenMultiplier * statusDamageTakenMultiplier; } }

    public bool IsTurnBlocked
    {
        get
        {
            for (int i = 0; i < statuses.Count; i++)
            {
                if (statuses[i].Effect.BlocksTurn)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public int Shield
    {
        get
        {
            int total = shield;
            for (int i = 0; i < statuses.Count; i++)
            {
                total += statuses[i].Effect.GetShield(statuses[i]);
            }

            return total;
        }
    }

    public StatusInstance GetStatus(int index)
    {
        return statuses[index];
    }

    public bool TryGetStatus(StatusEffect effect, out StatusInstance status)
    {
        int index = IndexOfStatus(effect);
        status = index >= 0 ? statuses[index] : default;
        return index >= 0;
    }

    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            Debug.LogError($"피해가 음수: {team} ID {Id}, 피해 {damage}");
            return;
        }

        int baseAbsorbed = Mathf.Min(damage, shield);
        int remainingDamage = damage - baseAbsorbed;
        bool statusChanged = false;
        for (int i = 0; i < statuses.Count && remainingDamage > 0; i++)
        {
            StatusInstance status = statuses[i];
            int before = remainingDamage;
            remainingDamage = status.Effect.AbsorbDamage(remainingDamage, ref status);
            if (remainingDamage == before)
            {
                continue;
            }

            statusChanged = true;
            if (status.Power > 0f)
            {
                statuses[i] = status;
            }
            else
            {
                statuses.RemoveAt(i); // 다 쓴 상태는 라운드가 남아도 바로 없앤다.
                i--;
            }
        }

        int newHealth = Mathf.Max(currentHealth - remainingDamage, 0);
        if (baseAbsorbed == 0 && !statusChanged && newHealth == currentHealth)
        {
            return; // 피해 0이거나 이미 쓰러진 유닛
        }

        shield -= baseAbsorbed;
        currentHealth = newHealth;
        if (statusChanged)
        {
            RecalculateStats();
        }

        Changed?.Invoke();
    }

    // 피해 없이 바로 쓰러뜨린다. 판에서 빼는 일은 BattleFlow가 한다.
    public void Dismiss()
    {
        if (IsDead)
        {
            return;
        }

        currentHealth = 0;
        Changed?.Invoke();
    }

    // 유물처럼 전투 내내 유지되는 배율. 1이면 그대로, 1.2면 20% 늘어난다.
    public void SetDamageMultipliers(float dealt, float taken)
    {
        if (dealt < 0f || taken < 0f)
        {
            Debug.LogError($"피해 배율이 음수: {team} ID {Id}, 주는 피해 {dealt}, 받는 피해 {taken}");
            return;
        }

        damageDealtMultiplier = dealt;
        damageTakenMultiplier = taken;
    }

    public void OnHitByAttack(BattleUnit attacker, int damage, DamageSettings settings, List<AttackResult> results)
    {
        for (int i = 0; i < statuses.Count; i++)
        {
            statuses[i].Effect.OnHitByAttack(statuses[i], this, attacker, damage, settings, results);
        }
    }

    public void SetBaseShield(int amount)
    {
        int newShield = Mathf.Max(amount, 0);
        if (newShield == shield)
        {
            return;
        }

        shield = newShield;
        Changed?.Invoke();
    }

    public void AddStatus(StatusEffect effect, float power, int rounds)
    {
        if (effect == null)
        {
            Debug.LogError($"걸 상태가 없음(null): {team} ID {Id}");
            return;
        }

        if (power <= 0f || rounds <= 0)
        {
            Debug.LogError($"상태 세기나 지속 라운드가 0 이하: {team} ID {Id}, {effect.name}, 세기 {power}, 라운드 {rounds}");
            return;
        }

        StatusInstance added = new StatusInstance(effect, power, rounds);
        int index = IndexOfStatus(effect);
        if (index < 0)
        {
            statuses.Add(added);
        }
        else
        {
            StatusInstance current = statuses[index];
            if (Mathf.Approximately(current.Power, power) && current.Rounds == rounds)
            {
                return;
            }

            statuses[index] = added;
        }

        RecalculateStats();
        Changed?.Invoke();
    }

    public void TickStatuses()
    {
        if (statuses.Count == 0)
        {
            return;
        }

        for (int i = statuses.Count - 1; i >= 0; i--)
        {
            int rounds = statuses[i].Rounds - 1;
            if (rounds <= 0)
            {
                statuses.RemoveAt(i);
            }
            else
            {
                statuses[i] = statuses[i].WithRounds(rounds);
            }
        }

        RecalculateStats();
        Changed?.Invoke();
    }

    // 차례를 막던 상태를 푼다. 막힌 차례가 끝날 때 BattleFlow가 부른다.
    public void EndBlockedTurn()
    {
        for (int i = statuses.Count - 1; i >= 0; i--)
        {
            StatusEffect effect = statuses[i].Effect;
            if (effect.BlocksTurn)
            {
                statuses.RemoveAt(i);
                effect.OnBlockedTurnEnded(this);
            }
        }

        RecalculateStats();
        Changed?.Invoke();
    }

    public int GetSkillCooldown(int skillIndex)
    {
        return skillCooldowns[skillIndex];
    }

    public void StartSkillCooldown(int skillIndex, int rounds)
    {
        int newCooldown = Mathf.Max(rounds, 0);
        if (newCooldown == skillCooldowns[skillIndex])
        {
            return;
        }

        skillCooldowns[skillIndex] = newCooldown;
        Changed?.Invoke();
    }

    public void TickSkillCooldowns()
    {
        bool changed = false;
        for (int i = 0; i < skillCooldowns.Length; i++)
        {
            if (skillCooldowns[i] > 0)
            {
                skillCooldowns[i]--;
                changed = true;
            }
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    private void RecalculateStats()
    {
        attack = ApplyStatuses(data.Attack, StatKind.Attack);
        magicAttack = ApplyStatuses(data.MagicAttack, StatKind.MagicAttack);
        defense = ApplyStatuses(data.Defense, StatKind.Defense);
        speed = ApplyStatuses(data.Speed, StatKind.Speed);
        critChance = Mathf.Max(data.CritChance + SumStatPercent(StatKind.CritChance) + SumStatAmount(StatKind.CritChance), 0f);
        statusDamageTakenMultiplier = Mathf.Max(100f + SumDamageTakenPercent(), 0f) / 100f;
    }

    private int ApplyStatuses(int baseValue, StatKind kind)
    {
        float value = baseValue * (100f + SumStatPercent(kind)) / 100f + SumStatAmount(kind);
        return Mathf.Max(Mathf.FloorToInt(value + 0.5f), 0);
    }

    private float SumStatPercent(StatKind kind)
    {
        float total = 0f;
        for (int i = 0; i < statuses.Count; i++)
        {
            total += statuses[i].Effect.GetStatPercent(kind, statuses[i]);
        }

        return total;
    }

    private float SumStatAmount(StatKind kind)
    {
        float total = 0f;
        for (int i = 0; i < statuses.Count; i++)
        {
            total += statuses[i].Effect.GetStatAmount(kind, statuses[i]);
        }

        return total;
    }

    private float SumDamageTakenPercent()
    {
        float total = 0f;
        for (int i = 0; i < statuses.Count; i++)
        {
            total += statuses[i].Effect.GetDamageTakenPercent(statuses[i]);
        }

        return total;
    }

    private int IndexOfStatus(StatusEffect effect)
    {
        for (int i = 0; i < statuses.Count; i++)
        {
            if (statuses[i].Effect == effect)
            {
                return i;
            }
        }

        return -1;
    }
}
