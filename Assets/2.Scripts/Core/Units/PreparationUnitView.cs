using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PreparationUnitView : MonoBehaviour
{
    [SerializeField] private TextMesh statsLabel;

    internal RunState Run { get; private set; }
    internal OwnedUnit Unit { get; private set; }

    public bool TryBind(RunState run, Guid instanceId)
    {
        if (run == null)
        {
            return false;
        }

        foreach (OwnedUnit unit in run.OwnedUnits)
        {
            if (unit.InstanceId == instanceId)
            {
                Unbind();
                Run = run;
                Unit = unit;
                Run.UnitAbsorbed += OnUnitAbsorbed;
                RefreshStats();
                return true;
            }
        }

        return false;
    }

    private void OnUnitAbsorbed(OwnedUnit target, Guid materialId)
    {
        if (Unit == target)
        {
            RefreshStats();
        }
        else if (Unit.InstanceId == materialId)
        {
            Unbind();
            gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void Unbind()
    {
        if (Run != null)
        {
            Run.UnitAbsorbed -= OnUnitAbsorbed;
            Run = null;
            Unit = null;
        }
    }

    private void RefreshStats()
    {
        if (statsLabel != null)
        {
            BattleUnitStats stats = Unit.CreateBattleStats();
            string unitName = Unit.SummonCard is UnitSummonCard card
                ? $"{gameObject.name} [{FormatRank(card.Rank)}]"
                : gameObject.name;
            int attackValue = stats.Attack;
            string attack = attackValue > 0 || stats.MagicAttack == 0 ? $"ATK {attackValue}  " : "";
            string magic = stats.MagicAttack > 0 ? $"MATK {stats.MagicAttack}  " : "";
            statsLabel.text = $"{unitName}\n{attack}{magic}HP {stats.MaxHealth}";
            if (Unit.SummonCard.HasValue || (long)Unit.Strength + Unit.Agility + Unit.Intelligence + Unit.Luck > 0)
            {
                statsLabel.text += $"\nSTR {Unit.Strength}  AGI {Unit.Agility}\nINT {Unit.Intelligence}  LCK {Unit.Luck}";
            }
        }
    }

    private static string FormatRank(UnitSummonCard.CardRank rank) => rank switch
    {
        UnitSummonCard.CardRank.Ace => "A",
        UnitSummonCard.CardRank.Jack => "J",
        UnitSummonCard.CardRank.Queen => "Q",
        UnitSummonCard.CardRank.King => "K",
        _ => ((int)rank).ToString()
    };
}
