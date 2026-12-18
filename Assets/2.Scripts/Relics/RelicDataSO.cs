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
        [Tooltip("유물마다 고유한 ID를 지정한다. 배포 후에도 같은 ID를 사용한다.")]
        [SerializeField] private string relicId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private RelicRarity rarity;
        [SerializeField, Min(0)] private int shopPrice;
        [SerializeField, TextArea] private string effectDescription;
        [SerializeField] private RelicEffectSO effect;

        public string RelicId => relicId;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public RelicRarity Rarity => rarity;
        public int ShopPrice => shopPrice;
        public string EffectDescription => effectDescription;
        public RelicEffectSO Effect => effect;
    }
}
