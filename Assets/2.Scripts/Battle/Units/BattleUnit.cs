using UnityEngine;

public class BattleUnit
{
    private readonly BattleUnitData data;
    private readonly BattleTeam team;
    private int currentHealth;
    private int shield;
    private int skillCooldown;

    public BattleUnit(BattleUnitData data, BattleTeam team)
    {
        this.data = data;
        this.team = team;
        currentHealth = data.MaxHealth;

        if (currentHealth <= 0)
        {
            Debug.LogError($"최대 체력이 0 이하인 유닛: {team} ID {data.Id}, 체력 {data.MaxHealth}");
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
        shield -= absorbed;
        currentHealth = Mathf.Max(currentHealth - (damage - absorbed), 0);
    }

    public void SetShield(int amount)
    {
        shield = Mathf.Max(amount, 0);
    }

    public void StartSkillCooldown(int rounds)
    {
        skillCooldown = Mathf.Max(rounds, 0);
    }

    public void TickSkillCooldown()
    {
        if (skillCooldown > 0)
        {
            skillCooldown--;
        }
    }
}
