// 점수 판정 후보 하나: 이동 + 행동
public readonly struct EnemyCandidate
{
    private readonly EnemyAction action;
    private readonly BattleUnit target;
    private readonly BattleSkill skill;
    private readonly int skillHits;
    private readonly int teammateReachChange;
    private readonly int guardChange;

    public EnemyCandidate(EnemyAction action, BattleUnit target, BattleSkill skill, int skillHits, int teammateReachChange, int guardChange)
    {
        this.action = action;
        this.target = target;
        this.skill = skill;
        this.skillHits = skillHits;
        this.teammateReachChange = teammateReachChange;
        this.guardChange = guardChange;
    }

    public EnemyAction Action { get { return action; } }
    // 공격 대상이나 스킬이 겨눈 칸의 적. 우리 편 스킬·넘김이면 null
    public BattleUnit Target { get { return target; } }
    public BattleSkill Skill { get { return skill; } }
    public int SkillHits { get { return skillHits; } }
    // 자리 바꾼 동료의 공격 가능: +1 / -1 / 0
    public int TeammateReachChange { get { return teammateReachChange; } }
    // 막아 주는 후열 동료 수 변화
    public int GuardChange { get { return guardChange; } }
}
