using System;
using UnityEngine;

public class BattleUnit
{
    private readonly BattleUnitData data;
    private readonly BattleTeam team;
    private int currentHealth;
    private int shield;
    private int skillCooldown;

    // 체력·쉴드·쿨타임이 실제로 바뀌었을 때만 알린다.
    public event Action Changed;

    public BattleUnit(BattleUnitData data, BattleTeam team)
    {
        this.data = data;
        this.team = team;
        currentHealth = data.MaxHealth;

        if (currentHealth <= 0)
        {
            Debug.LogError($"최대 체력이 0 이하인 유닛: {team} ID {data.Id}, 체력 {data.MaxHealth}");
        }

        if (string.IsNullOrEmpty(data.DisplayName))
        {
            Debug.LogError($"표시 이름이 비어 있는 유닛: {team} ID {data.Id}, 직업 {data.UnitTypeId}. 직업 표나 몬스터 에셋의 표시 이름을 채울 것");
        }
    }

    public string Id { get { return data.Id; } }
    public BattleTeam Team { get { return team; } }
    public BattleUnitData Data { get { return data; } }
    public int CurrentHealth { get { return currentHealth; } }
    public int Shield { get { return shield; } }
    public bool IsDead { get { return currentHealth <= 0; } }
    public int SkillCooldown { get { return skillCooldown; } }
    public bool IsSkillReady { get { return skillCooldown == 0; } }

    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            Debug.LogError($"피해가 음수: {team} ID {Id}, 피해 {damage}");
            return;
        }

        int absorbed = Mathf.Min(damage, shield);
        int newHealth = Mathf.Max(currentHealth - (damage - absorbed), 0);
        if (absorbed == 0 && newHealth == currentHealth)
        {
            return; // 피해 0이거나 이미 쓰러진 유닛
        }

        shield -= absorbed;
        currentHealth = newHealth;
        Changed?.Invoke();
    }

    public void SetShield(int amount)
    {
        int newShield = Mathf.Max(amount, 0);
        if (newShield == shield)
        {
            return;
        }

        shield = newShield;
        Changed?.Invoke();
    }

    public void StartSkillCooldown(int rounds)
    {
        int newCooldown = Mathf.Max(rounds, 0);
        if (newCooldown == skillCooldown)
        {
            return;
        }

        skillCooldown = newCooldown;
        Changed?.Invoke();
    }

    public void TickSkillCooldown()
    {
        if (skillCooldown > 0)
        {
            skillCooldown--;
            Changed?.Invoke();
        }
    }
}
