using System;
using UnityEngine;

public class BattleUnit
{
    private readonly BattleUnitData data;
    private readonly BattleTeam team;
    private int currentHealth;
    private int shield; // 기본 쉴드. 라운드마다 다시 채운다(ShieldRefillEffect)
    private int bonusShield; // 스킬(호령 등)로 받은 쉴드. 다시 채우지 않는다
    private int bonusShieldRounds; // 받은 쉴드 남은 라운드. 0이면 없음
    private int skillCooldown;
    private float counterPercent;
    private int counterRounds; // 반격 자세 남은 라운드. 0이면 자세가 아님

    // 체력·쉴드(받은 쉴드 포함)·쿨타임·반격 자세가 실제로 바뀌었을 때만 알린다.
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
    // 기본 쉴드 + 받은 쉴드. 화면은 이 값만 본다.
    public int Shield { get { return shield + bonusShield; } }
    public int BonusShield { get { return bonusShield; } }
    public int BonusShieldRounds { get { return bonusShieldRounds; } }
    public bool IsDead { get { return currentHealth <= 0; } }
    public int SkillCooldown { get { return skillCooldown; } }
    public bool IsSkillReady { get { return skillCooldown == 0; } }
    public bool IsInCounterStance { get { return counterRounds > 0; } }
    // 단위: %. 받은 피해의 몇 %를 되받아치는지
    public float CounterPercent { get { return counterPercent; } }
    public int CounterRounds { get { return counterRounds; } }

    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            Debug.LogError($"피해가 음수: {team} ID {Id}, 피해 {damage}");
            return;
        }

        // 다시 채워지는 기본 쉴드를 먼저 깎아서, 받은 쉴드가 오래 남게 한다.
        int baseAbsorbed = Mathf.Min(damage, shield);
        int bonusAbsorbed = Mathf.Min(damage - baseAbsorbed, bonusShield);
        int healthDamage = damage - baseAbsorbed - bonusAbsorbed;
        int newHealth = Mathf.Max(currentHealth - healthDamage, 0);
        bool shieldChanged = baseAbsorbed > 0 || bonusAbsorbed > 0;
        if (!shieldChanged && newHealth == currentHealth)
        {
            return; // 피해 0이거나 이미 쓰러진 유닛
        }

        shield -= baseAbsorbed;
        bonusShield -= bonusAbsorbed;
        currentHealth = newHealth;
        Changed?.Invoke();
    }

    // 기본 쉴드만 바꾼다. 받은 쉴드는 그대로.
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

    // rounds: 받은 라운드를 포함해 몇 라운드 동안인지. 라운드가 시작될 때 BonusShieldEffect가 1씩 줄인다.
    // 남은 받은 쉴드가 있으면 더하지 않고 새 값으로 바꾼다.
    public void StartBonusShield(int amount, int rounds)
    {
        if (amount <= 0 || rounds <= 0)
        {
            Debug.LogError($"받을 쉴드나 지속 라운드가 0 이하: {team} ID {Id}, 쉴드 {amount}, 라운드 {rounds}");
            return;
        }

        if (amount == bonusShield && rounds == bonusShieldRounds)
        {
            return;
        }

        bonusShield = amount;
        bonusShieldRounds = rounds;
        Changed?.Invoke();
    }

    public void TickBonusShield()
    {
        if (bonusShieldRounds == 0)
        {
            return;
        }

        bonusShieldRounds--;
        if (bonusShieldRounds == 0)
        {
            bonusShield = 0;
        }

        Changed?.Invoke();
    }

    // rounds: 쓴 라운드를 포함해 몇 라운드 동안인지. 라운드가 시작될 때 CounterStanceEffect가 1씩 줄인다.
    // 이미 자세면 세기·남은 라운드를 새 값으로 바꾼다.
    public void StartCounterStance(float percent, int rounds)
    {
        if (percent <= 0f || rounds <= 0)
        {
            Debug.LogError($"반격 세기나 지속 라운드가 0 이하: {team} ID {Id}, 세기 {percent}, 라운드 {rounds}");
            return;
        }

        if (Mathf.Approximately(percent, counterPercent) && rounds == counterRounds)
        {
            return;
        }

        counterPercent = percent;
        counterRounds = rounds;
        Changed?.Invoke();
    }

    public void TickCounterStance()
    {
        if (counterRounds == 0)
        {
            return;
        }

        counterRounds--;
        if (counterRounds == 0)
        {
            counterPercent = 0f;
        }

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
