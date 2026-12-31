using System;
using System.Collections.Generic;

namespace BlackjackRoguelike.Relics
{
    public readonly struct SummonStatBonus
    {
        public int Strength { get; }
        public int Agility { get; }
        public int Intelligence { get; }
        public int Luck { get; }

        internal SummonStatBonus(int strength, int agility, int intelligence, int luck)
        {
            Strength = strength;
            Agility = agility;
            Intelligence = intelligence;
            Luck = luck;
        }
    }

    public static class SummonStatRelics
    {
        // 미리보기와 실제 소환에서 각각 원본을 한 번만 변환한다. 덱과 블랙잭 정산에는 영향을 주지 않는다.
        public static UnitSummonCard GetEffectiveSummonCard(UnitSummonCard card,
            IReadOnlyList<RelicDataSO> ownedRelics, bool isPlayerCharlieWin)
        {
            if (!isPlayerCharlieWin || !card.IsValid) return card;
            if (ownedRelics == null) throw new ArgumentNullException(nameof(ownedRelics));

            foreach (RelicDataSO relic in ownedRelics)
            {
                if (relic == null || relic.Effect is not QuestRewardEffectSO { ReverseCharlieSummonValue: true })
                    continue;

                // J·Q·K는 10으로 계산하고, 에이스는 1과 11 모두 높은 에이스로 소환한다.
                var rank = card.Rank == UnitSummonCard.CardRank.Ace
                    ? UnitSummonCard.CardRank.Ace
                    : (UnitSummonCard.CardRank)(12 - card.SummonValue);
                return new UnitSummonCard(card.Suit, rank, false, card.BlackjackStatPercent);
            }

            return card;
        }

        // 배치 전에 새로 소환한 유닛의 주스탯에 이 보너스를 한 번 더한다.
        public static SummonStatBonus CalculateBonus(UnitSummonCard card, IEnumerable<RelicDataSO> ownedRelics)
        {
            if (!card.IsValid)
                throw new ArgumentException("A valid summon card is required.", nameof(card));
            if (ownedRelics == null)
                throw new ArgumentNullException(nameof(ownedRelics));

            int strength = 0;
            int agility = 0;
            int intelligence = 0;
            int luck = 0;
            int aceBonusPercent = 0;

            foreach (RelicDataSO relic in ownedRelics)
            {
                if (relic == null)
                    continue;

                if (card.Rank == UnitSummonCard.CardRank.Ace && relic.Effect is QuestRewardEffectSO reward)
                    aceBonusPercent = checked(aceBonusPercent + reward.AceSummonBonusPercent);
                if (relic.Effect is not SummonStatEffectSO effect)
                    continue;

                int bonus = effect.CalculateBonus(card);
                checked
                {
                    switch (effect.TargetStat)
                    {
                        case SummonStat.Strength:
                            strength += bonus;
                            break;
                        case SummonStat.Agility:
                            agility += bonus;
                            break;
                        case SummonStat.Intelligence:
                            intelligence += bonus;
                            break;
                        case SummonStat.Luck:
                            luck += bonus;
                            break;
                    }
                }
            }

            if (aceBonusPercent == 0)
                return new SummonStatBonus(strength, agility, intelligence, luck);

            // 에이스 강화는 카드 기본값과 다른 유물 보너스를 합친 수치에 적용한다.
            int value = card.SummonValue;
            return new SummonStatBonus(
                AddAceBonus(strength, card.Suit == UnitSummonCard.CardSuit.Hearts ? value : 0, aceBonusPercent),
                AddAceBonus(agility, card.Suit == UnitSummonCard.CardSuit.Spades ? value : 0, aceBonusPercent),
                AddAceBonus(intelligence, card.Suit == UnitSummonCard.CardSuit.Diamonds ? value : 0, aceBonusPercent),
                AddAceBonus(luck, card.Suit == UnitSummonCard.CardSuit.Clubs ? value : 0, aceBonusPercent));
        }

        private static int AddAceBonus(int bonus, int baseStat, int percent)
        {
            decimal increase = (baseStat + (decimal)bonus) * percent / 100m;
            return checked(bonus + (int)Math.Round(increase, MidpointRounding.AwayFromZero));
        }
    }
}
