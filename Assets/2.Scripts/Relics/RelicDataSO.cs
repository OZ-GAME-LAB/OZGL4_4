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

    public enum RelicOwnershipType
    {
        [InspectorName("영구 단일 유물")] PermanentUnique = 0,
        [InspectorName("일회성 유물")] OneTime = 1,
        [InspectorName("영구 중첩 유물")] PermanentStackable = 2
    }

    [CreateAssetMenu(fileName = "Relic", menuName = "Game Data/Relics/Relic")]
    public sealed class RelicDataSO : ScriptableObject
    {
        [Tooltip("유물마다 고유한 ID를 지정한다. 배포 후에도 같은 ID를 사용한다.")]
        [SerializeField] private string relicId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private RelicRarity rarity;
        [Tooltip("유물 보유 방식에 따라 획득 후 보관과 중복 구매 여부를 결정한다.")]
        [SerializeField] private RelicOwnershipType ownershipType = RelicOwnershipType.PermanentUnique;
        [SerializeField, Min(0)] private int shopPrice;
        [SerializeField, TextArea] private string effectDescription;
        [SerializeField] private RelicEffectSO effect;

        public string RelicId => relicId;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public RelicRarity Rarity => rarity;
        public RelicOwnershipType OwnershipType => ownershipType;
        public int ShopPrice => shopPrice;
        public string EffectDescription => effectDescription;
        public RelicEffectSO Effect => effect;
    }
}
