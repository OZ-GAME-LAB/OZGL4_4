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
        // Add these bonuses to the new unit's primary stats once, before deployment.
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

            foreach (RelicDataSO relic in ownedRelics)
            {
                if (relic == null || relic.Effect is not SummonStatEffectSO effect)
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

            return new SummonStatBonus(strength, agility, intelligence, luck);
        }
    }
}
