using UnityEngine;

[CreateAssetMenu(fileName = "UnitDefinition", menuName = "Blackjack Roguelike/Unit Definition")]
public sealed class UnitDefinition : ScriptableObject
{
    private const int ProvisionalBaseMaxHealth = 18;

    [SerializeField] private string unitTypeId;
    [SerializeField, Min(0)] private int baseAttack;
    [SerializeField, Min(1)] private int baseMaxHealth = 1;
    [SerializeField, Min(0)] private int absorptionAttackGrant;
    [SerializeField, Min(0)] private int absorptionMaxHealthGrant;

    public string UnitTypeId => unitTypeId;
    public int BaseAttack => baseAttack;
    public int BaseMaxHealth => baseMaxHealth;
    public int AbsorptionAttackGrant => absorptionAttackGrant;
    public int AbsorptionMaxHealthGrant => absorptionMaxHealthGrant;

    internal bool IsValid => !string.IsNullOrWhiteSpace(unitTypeId)
        && baseAttack >= 0 && baseMaxHealth > 0
        && absorptionAttackGrant >= 0 && absorptionMaxHealthGrant >= 0;

    internal static bool TryCreateSummon(UnitSummonCard card, out OwnedUnit unit)
    {
        unit = null;
        string unitTypeId = card.Suit switch
        {
            UnitSummonCard.CardSuit.Hearts => "warrior",
            UnitSummonCard.CardSuit.Clubs => "rogue",
            UnitSummonCard.CardSuit.Spades => "archer",
            UnitSummonCard.CardSuit.Diamonds => "mage",
            _ => null
        };

        if (unitTypeId == null)
        {
            return false;
        }

        int baseHealth = ProvisionalBaseMaxHealth;
        if (card.Suit == UnitSummonCard.CardSuit.Clubs)
        {
            UnitDefinition rogue = Resources.Load<UnitDefinition>("Units/Rogue");
            if (rogue != null)
            {
                if (!rogue.IsValid || rogue.UnitTypeId != unitTypeId)
                {
                    return false;
                }

                baseHealth = rogue.BaseMaxHealth;
            }
        }

        // Strength supplies warrior health. Other classes use provisional rank-based health.
        long fixedMaxHealth = card.Suit == UnitSummonCard.CardSuit.Hearts ? 0 : (long)baseHealth + card.SummonValue;
        if (fixedMaxHealth > int.MaxValue)
        {
            return false;
        }

        unit = new OwnedUnit(unitTypeId, fixedBaseAttack: 0, fixedBaseMaxHealth: (int)fixedMaxHealth, summonCard: card);
        return true;
    }
}
