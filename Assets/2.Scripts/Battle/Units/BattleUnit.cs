using UnityEngine;

/// <summary>
/// 전투에 나와 있는 유닛 한 기. 아군과 적이 함께 사용
/// 전투가 끝나면 버리고, 다음 전투 때 새로 만든다. (체력이 다시 가득 참)
/// </summary>
public class BattleUnit
{
    private readonly BattleUnitData data;
    private readonly BattleTeam team;
    private int currentHealth;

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
    public bool IsDead { get { return currentHealth <= 0; } }

    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            Debug.LogError($"피해가 음수: {team} ID {Id}, 피해 {damage}");
            return;
        }

        currentHealth = Mathf.Max(currentHealth - damage, 0);
    }
}
