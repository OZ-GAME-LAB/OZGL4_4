using System;
using UnityEngine;

// 점수 판정 AI: 성격은 가중치로, 특수 판단은 Score 덮어쓰기
[CreateAssetMenu(fileName = "EnemyBehaviour", menuName = "Battle/Enemy/Behaviour")]
public class EnemyBehaviour : ScriptableObject
{
    [Serializable]
    private struct SkillWeights
    {
        public BattleSkill skill;
        [Tooltip("이 스킬의 기본 점수")]
        public int weight;
        [Tooltip("맞히는 유닛 1명당 +")]
        public int hitWeight;
        [Tooltip("대상의 남은 체력 1당 -")]
        public int lowHealthWeight;
        [Tooltip("추가 효과가 있는 대상이면 + (예: 쉴드)")]
        public int bonusTargetWeight;
    }

    [Header("행동")]
    [Tooltip("공격·스킬이면 +. 아래 합보다 크게")]
    [SerializeField] private int actWeight = 100000;
    [Tooltip("스킬이면 +. 행동 점수만큼 주면 늘 스킬 먼저")]
    [SerializeField] private int skillWeight;
    [Tooltip("스킬이 맞히는 유닛 1명당 +")]
    [SerializeField] private int skillHitWeight;
    [Tooltip("스킬별 점수. 적은 스킬은 위의 두 값 대신 씀")]
    [SerializeField] private SkillWeights[] skillWeights = Array.Empty<SkillWeights>();

    [Header("공격 대상")]
    [Tooltip("대상의 남은 체력 1당 -")]
    [SerializeField] private int lowHealthWeight;
    [Tooltip("후열이면 +. 체력 차이보다 크게")]
    [SerializeField] private int backLineWeight;

    [Header("이동")]
    [Tooltip("자리를 바꾼 동료가 공격할 수 있게 되면 +, 못 하게 되면 -")]
    [SerializeField] private int teammateReachWeight = 100000;
    [Tooltip("막아 주는 후열 동료 1명당 +")]
    [SerializeField] private int guardWeight;
    [Tooltip("움직이지 않으면 +")]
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
