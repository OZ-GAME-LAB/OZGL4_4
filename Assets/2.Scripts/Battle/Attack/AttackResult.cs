public enum AttackResultKind
{
    Damage = 0, // 피해
    Shield = 1, // 쉴드 받음
    Stance = 2, // 반격 자세를 잡음
    Counter = 3, // 반격으로 받은 피해 (Target = 먼저 공격했던 유닛)
}

// 공격·스킬로 유닛 하나에 일어난 일
public readonly struct AttackResult
{
    private readonly BattleUnit target;
    private readonly AttackResultKind kind;
    private readonly int amount;
    private readonly bool isCritical;

    public AttackResult(BattleUnit target, int damage, bool isCritical)
        : this(target, AttackResultKind.Damage, damage, isCritical)
    {
    }

    private AttackResult(BattleUnit target, AttackResultKind kind, int amount, bool isCritical)
    {
        this.target = target;
        this.kind = kind;
        this.amount = amount;
        this.isCritical = isCritical;
    }

    public static AttackResult ShieldGained(BattleUnit target, int amount)
    {
        return new AttackResult(target, AttackResultKind.Shield, amount, false);
    }

    public static AttackResult StanceTaken(BattleUnit target)
    {
        return new AttackResult(target, AttackResultKind.Stance, 0, false);
    }

    // attacker: 반격을 맞은 유닛(먼저 공격했던 쪽)
    public static AttackResult Countered(BattleUnit attacker, int damage)
    {
        return new AttackResult(attacker, AttackResultKind.Counter, damage, false);
    }

    public BattleUnit Target { get { return target; } }
    public AttackResultKind Kind { get { return kind; } }
    // 피해·반격이면 피해량, 쉴드면 쉴드량, 자세면 0
    public int Amount { get { return amount; } }
    // 피해일 때만 그 값, 아니면 0 (코어 데모가 쓰는 옛 이름)
    public int Damage { get { return kind == AttackResultKind.Damage ? amount : 0; } }
    public bool IsCritical { get { return isCritical; } }
}
