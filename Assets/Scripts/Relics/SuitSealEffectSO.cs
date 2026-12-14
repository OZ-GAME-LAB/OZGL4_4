using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    [CreateAssetMenu(fileName = "SuitSealEffect", menuName = "Game Data/Relics/Effects/Suit Seal")]
    public sealed class SuitSealEffectSO : RelicEffectSO
    {
        [SerializeField] private Suit targetSuit;

        public Suit TargetSuit => targetSuit;
    }
}
