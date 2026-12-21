using System;
using System.Collections.Generic;
using System.Linq;

namespace BlackjackRoguelike.Relics
{
    public static class QuestRelicBonuses
    {
        public static bool BlocksShop(IEnumerable<RelicDataSO> ownedRelics) =>
            Quests(ownedRelics).Any(effect => effect.BlocksShop);

        public static decimal AllyDamageTakenMultiplier(IEnumerable<RelicDataSO> ownedRelics) =>
            1m + Quests(ownedRelics).Sum(effect => effect.AllyDamageTakenBonusPercent) / 100m;

        public static decimal AllyDamageDealtMultiplier(int gold, IEnumerable<RelicDataSO> ownedRelics)
        {
            if (gold < 0)
                throw new ArgumentOutOfRangeException(nameof(gold));

            int percent = Rewards(ownedRelics).Where(effect => effect.GoldPerDamageBonusPercent > 0)
                .Sum(effect => gold / effect.GoldPerDamageBonusPercent);
            return 1m + percent / 100m;
        }

        public static int ApplyGoldGainBonus(int goldGain, IEnumerable<RelicDataSO> ownedRelics)
        {
            if (goldGain < 0)
                throw new ArgumentOutOfRangeException(nameof(goldGain));

            long percent = 100L + Rewards(ownedRelics).Sum(effect => effect.GoldGainBonusPercent);
            return checked((int)(goldGain * percent / 100));
        }

        public static int CalculateRoundGoldGain(int goldBeforePayout, int battleReward, IReadOnlyList<RelicDataSO> ownedRelics)
        {
            if (goldBeforePayout < 0)
                throw new ArgumentOutOfRangeException(nameof(goldBeforePayout));
            if (battleReward < 0)
                throw new ArgumentOutOfRangeException(nameof(battleReward));

            // 이자는 전투 보상을 받기 전 보유 골드로 계산한다.
            long percent = Rewards(ownedRelics).Sum(effect => effect.RoundEndGoldPercent);
            int interest = checked((int)(goldBeforePayout * percent / 100));
            return ApplyGoldGainBonus(checked(battleReward + interest), ownedRelics);
        }

        private static IEnumerable<QuestRelicEffectSO> Quests(IEnumerable<RelicDataSO> ownedRelics) =>
            ownedRelics.Where(relic => relic != null).Select(relic => relic.Effect).OfType<QuestRelicEffectSO>();

        private static IEnumerable<QuestRewardEffectSO> Rewards(IEnumerable<RelicDataSO> ownedRelics) =>
            ownedRelics.Where(relic => relic != null).Select(relic => relic.Effect).OfType<QuestRewardEffectSO>();
    }
}
