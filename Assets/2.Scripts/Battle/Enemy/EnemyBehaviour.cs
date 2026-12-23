using System;
using UnityEngine;

// 점수 판정 AI: 성격은 가중치로, 특수 판단은 Score 덮어쓰기
[CreateAssetMenu(fileName = "EnemyBehaviour", menuName = "Battle/Enemy AI/Enemy Behaviour")]
public class EnemyBehaviour : ScriptableObject
{
    [Serializable]
    private struct SkillWeights
    {
        public BattleSkill skill;
        [Tooltip("이 스킬 후보면 더한다")]
        public int weight;
        [Tooltip("이 스킬이 맞히는 유닛 1명당 더한다")]
        public int hitWeight;
        [Tooltip("겨눈 적의 남은 체력 1당 뺀다. 1이면 체력이 낮은 적부터 겨눈다")]
        public int lowHealthWeight;
        [Tooltip("겨눈 적에게 추가 효과가 있으면 더한다 (예: 방패 부수기는 쉴드가 있는 적)")]
        public int bonusTargetWeight;
    }

    [Header("행동")]
    [Tooltip("공격하거나 스킬을 쓰면 더한다. 넘기면 0. 아래 항목들을 다 더한 것보다 크게 둔다")]
    [SerializeField] private int actWeight = 100000;
    [Tooltip("스킬 후보면 더한다. 행동함만큼 주면 스킬을 쓸 수 있을 때 늘 스킬을 쓴다")]
    [SerializeField] private int skillWeight;
    [Tooltip("스킬이 맞히는 유닛 1명당 더한다")]
    [SerializeField] private int skillHitWeight;
    [Tooltip("스킬마다 점수를 다르게 줄 때만 적는다. 여기 적은 스킬은 위의 두 값 대신 이 값을 쓴다")]
    [SerializeField] private SkillWeights[] skillWeights = Array.Empty<SkillWeights>();

    [Header("공격 대상")]
    [Tooltip("대상의 남은 체력 1당 뺀다. 1이면 체력이 낮은 대상부터 친다")]
    [SerializeField] private int lowHealthWeight;
    [Tooltip("대상이 후열이면 더한다. 체력 차이보다 크게 두어야 후열부터 친다")]
    [SerializeField] private int backLineWeight;

    [Header("이동")]
    [Tooltip("자리를 바꾼 동료가 공격할 수 있게 되면 더하고, 못 하게 되면 뺀다. 보통 행동함과 같게")]
    [SerializeField] private int teammateReachWeight = 100000;
    [Tooltip("앞이 빈 우리 후열 동료를 하나 더 막아 줄 때마다 더한다")]
    [SerializeField] private int guardWeight;
    [Tooltip("움직이지 않으면 더한다. 점수가 같을 때 제자리에 있게 한다")]
    [SerializeField] private int stayWeight = 1;

    public virtual EnemyAction ChooseAction(IBattleQuery battle)
    {
        return EnemyScoring.PickBest(battle, this);
    }

    public virtual int Score(in EnemyCandidate candidate)
    {
        EnemyAction action = candidate.Action;
        int score = action.HasMoved ? 0 : stayWeight;
        score += candidate.TeammateReachChange * teammateReachWeight;
        score += candidate.GuardChange * guardWeight;

        switch (action.Type)
        {
            case EnemyActionType.Attack:
                score += actWeight - candidate.Target.CurrentHealth * lowHealthWeight;
                if (action.TargetPosition.Line == GridLine.Back)
                {
                    score += backLineWeight;
                }

                break;

            case EnemyActionType.Skill:
                score += actWeight + ScoreSkill(candidate);
                break;
        }

        return score;
    }

    private int ScoreSkill(in EnemyCandidate candidate)
    {
        for (int i = 0; i < skillWeights.Length; i++)
        {
            if (skillWeights[i].skill == candidate.Skill)
            {
                return ScoreListedSkill(skillWeights[i], candidate);
            }
        }

        return skillWeight + candidate.SkillHits * skillHitWeight;
    }

    private static int ScoreListedSkill(in SkillWeights weights, in EnemyCandidate candidate)
    {
        int score = weights.weight + candidate.SkillHits * weights.hitWeight;
        BattleUnit target = candidate.Target;
        if (target == null)
        {
            return score;
        }

        score -= target.CurrentHealth * weights.lowHealthWeight;
        if (candidate.Skill.HasBonusAgainst(target))
        {
            score += weights.bonusTargetWeight;
        }

        return score;
    }
}
