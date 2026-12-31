using System;
using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    [CreateAssetMenu(fileName = "BlackjackWinRewardEffect", menuName = "Game Data/Relics/Effects/Blackjack Win Reward")]
    public sealed class BlackjackWinRewardEffectSO : RelicEffectSO
    {
        [Tooltip("블랙잭 승리 시 이 목록에서 한 가지를 같은 확률로 지급한다. 이미 보유한 유물도 뽑을 수 있다.")]
        [SerializeField] private RelicDataSO[] rewards = Array.Empty<RelicDataSO>();

        internal bool HasValidRewards => rewards is { Length: > 0 } && Array.TrueForAll(rewards, relic =>
            relic != null && relic.OwnershipType == RelicOwnershipType.PermanentStackable
            && relic.Effect is SummonStatEffectSO);

        internal RelicDataSO RollReward() => rewards[UnityEngine.Random.Range(0, rewards.Length)];
    }
}
