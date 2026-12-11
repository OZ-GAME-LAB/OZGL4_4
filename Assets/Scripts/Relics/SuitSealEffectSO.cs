using System;
using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    [CreateAssetMenu(fileName = "SuitSealEffect", menuName = "Game Data/Relics/Effects/Suit Seal")]
    public sealed class SuitSealEffectSO : RelicEffectSO
    {
        public SuitSealRelic<TCard, TSuit> CreateForRun<TCard, TSuit>(Func<TCard, TSuit> getBaseSuit)
            where TCard : class
            where TSuit : struct, Enum
        {
            return new SuitSealRelic<TCard, TSuit>(getBaseSuit);
        }
    }
}
