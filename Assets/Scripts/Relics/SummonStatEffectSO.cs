using System;
using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    public enum SummonStat
    {
        Strength = 0,
        Agility = 1,
        Intelligence = 2,
        Luck = 3
    }

    [CreateAssetMenu(fileName = "SummonStatEffect", menuName = "Game Data/Relics/Effects/Summon Stat")]
    public sealed class SummonStatEffectSO : RelicEffectSO
    {
        [SerializeField] private SummonStat targetStat;
        [SerializeField] private bool restrictToSuit;
        [SerializeField] private UnitSummonCard.CardSuit requiredSuit = UnitSummonCard.CardSuit.Hearts;
        [SerializeField, Min(0)] private int flatBonus;
        [SerializeField, Min(0)] private int bonusPercent;

        public SummonStat TargetStat => targetStat;

        internal int CalculateBonus(UnitSummonCard card)
        {
            if (restrictToSuit && card.Suit != requiredSuit)
                return 0;

            // Only the card's own primary stat has a base value at summon time.
            int baseStat = targetStat == PrimaryStatFor(card.Suit) ? card.SummonValue : 0;
            decimal increase = baseStat * (decimal)bonusPercent / 100m;
            return checked(flatBonus + (int)Math.Round(increase, MidpointRounding.AwayFromZero));
        }

        private static SummonStat PrimaryStatFor(UnitSummonCard.CardSuit suit) => suit switch
        {
            UnitSummonCard.CardSuit.Hearts => SummonStat.Strength,
            UnitSummonCard.CardSuit.Spades => SummonStat.Agility,
            UnitSummonCard.CardSuit.Diamonds => SummonStat.Intelligence,
            UnitSummonCard.CardSuit.Clubs => SummonStat.Luck,
            _ => throw new ArgumentOutOfRangeException(nameof(suit))
        };
    }
}
