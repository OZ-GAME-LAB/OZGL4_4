public enum AttackResultKind
{
    Damage = 0, // 피해
    Shield = 1,
    Stance = 2,
    Counter = 3, // 반격으로 받은 피해 (Target = 먼저 공격했던 유닛)
    StatusApplied = 4,
    Summoned = 5, // 전투 중에 새로 놓인 유닛
    Dismissed = 6, // 다시 불러내느라 치운 유닛
}

// 공격·스킬로 유닛 하나에 일어난 일
public readonly struct AttackResult
{
    private readonly BattleUnit target;
    private readonly AttackResultKind kind;
    private readonly int amount;
    private readonly bool isCritical;
    private readonly StatusEffect status;

    public AttackResult(BattleUnit target, int damage, bool isCritical)
        : this(target, AttackResultKind.Damage, damage, isCritical, null)
    {
    }

    private AttackResult(BattleUnit target, AttackResultKind kind, int amount, bool isCritical, StatusEffect status)
    {
        this.target = target;
        this.kind = kind;
        this.amount = amount;
        this.isCritical = isCritical;
        this.status = status;
    }

    public static AttackResult ShieldGained(BattleUnit target, int amount, StatusEffect status)
    {
        return new AttackResult(target, AttackResultKind.Shield, amount, false, status);
    }

    public static AttackResult StanceTaken(BattleUnit target, StatusEffect status)
    {
        return new AttackResult(target, AttackResultKind.Stance, 0, false, status);
    }

    public static AttackResult StatusApplied(BattleUnit target, StatusEffect status)
    {
        return new AttackResult(target, AttackResultKind.StatusApplied, 0, false, status);
    }

    public static AttackResult Summoned(BattleUnit unit)
    {
        return new AttackResult(unit, AttackResultKind.Summoned, 0, false, null);
    }

    public static AttackResult Dismissed(BattleUnit unit)
    {
        return new AttackResult(unit, AttackResultKind.Dismissed, 0, false, null);
    }

    // attacker: 반격을 맞은 유닛(먼저 공격했던 쪽)
    public static AttackResult Countered(BattleUnit attacker, int damage)
    {
        return new AttackResult(attacker, AttackResultKind.Counter, damage, false, null);
    }

    public BattleUnit Target { get { return target; } }
    public AttackResultKind Kind { get { return kind; } }
    public int Amount { get { return amount; } }
    // 피해일 때만 그 값, 아니면 0 (코어 데모가 쓰는 옛 이름)
    public int Damage { get { return kind == AttackResultKind.Damage ? amount : 0; } }
    public bool IsCritical { get { return isCritical; } }
    public StatusEffect Status { get { return status; } }
}
