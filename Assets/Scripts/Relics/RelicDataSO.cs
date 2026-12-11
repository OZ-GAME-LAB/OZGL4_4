using UnityEngine;

namespace BlackjackRoguelike.Relics
{
    public enum RelicRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4
    }

    [CreateAssetMenu(fileName = "Relic", menuName = "Game Data/Relics/Relic")]
    public sealed class RelicDataSO : ScriptableObject
    {
        [Tooltip("Use a unique ID and keep it stable across releases.")]
        [SerializeField] private string relicId;
        [SerializeField] private string displayName;
        [SerializeField] private RelicRarity rarity;
        [SerializeField, Min(0)] private int shopPrice;
        [SerializeField, TextArea] private string effectDescription;
        [SerializeField] private RelicEffectSO effect;

        public string RelicId => relicId;
        public string DisplayName => displayName;
        public RelicRarity Rarity => rarity;
        public int ShopPrice => shopPrice;
        public string EffectDescription => effectDescription;
        public RelicEffectSO Effect => effect;
    }
}
