using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PreparationUnitView : MonoBehaviour
{
    [SerializeField] private TextMesh statsLabel;

    private BattleDeployment battleDeployment;

    internal RunState Run { get; private set; }
    internal OwnedUnit Unit { get; private set; }

    public bool TryBind(RunState run, Guid instanceId) => TryBind(run, instanceId, null);

    public bool TryBind(RunState run, Guid instanceId, BattleDeployment deployment)
    {
        if (run == null || (deployment != null && FindBattleUnit(deployment, instanceId) == null))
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
                battleDeployment = deployment;
                Run.UnitAbsorbed += OnUnitAbsorbed;
                if (battleDeployment != null)
                {
                    battleDeployment.Changed += RefreshStats;
                }

                RefreshStats();
                return true;
            }
        }

        return false;
    }

    private void OnUnitAbsorbed(OwnedUnit target, Guid materialId)
    {
        if (Unit.InstanceId == materialId)
        {
            Unbind();
            gameObject.SetActive(false);
        }
        else if (Unit == target && battleDeployment == null)
        {
            RefreshStats();
        }
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void Unbind()
    {
        if (battleDeployment != null)
        {
            battleDeployment.Changed -= RefreshStats;
            battleDeployment = null;
        }

        if (Run != null)
        {
            Run.UnitAbsorbed -= OnUnitAbsorbed;
            Run = null;
            Unit = null;
        }
    }

    private void RefreshStats()
    {
        if (statsLabel == null)
        {
            return;
        }

        if (battleDeployment != null)
        {
            BattleUnit battleUnit = FindBattleUnit(battleDeployment, Unit.InstanceId);
            if (battleUnit != null)
            {
                BattleUnitData data = battleUnit.Data;
                WriteLabel(data.Attack, data.MagicAttack, data.MaxHealth);
            }

            return;
        }

        BattleUnitStats stats = Unit.CreateBattleStats();
        WriteLabel(stats.Attack, stats.MagicAttack, stats.MaxHealth);
    }

    private void WriteLabel(int attackValue, int magicAttack, int maxHealth)
    {
        string unitName = Unit.SummonCard is UnitSummonCard card
            ? $"{gameObject.name} [{FormatRank(card.Rank)}]"
            : gameObject.name;
        string attack = attackValue > 0 || magicAttack == 0 ? $"ATK {attackValue}  " : "";
        string magic = magicAttack > 0 ? $"MATK {magicAttack}  " : "";
        statsLabel.text = $"{unitName}\n{attack}{magic}HP {maxHealth}";
        if (Unit.SummonCard.HasValue || (long)Unit.Strength + Unit.Agility + Unit.Intelligence + Unit.Luck > 0)
        {
            statsLabel.text += $"\nSTR {Unit.Strength}  AGI {Unit.Agility}\nINT {Unit.Intelligence}  LCK {Unit.Luck}";
        }
    }

    private static BattleUnit FindBattleUnit(BattleDeployment deployment, Guid instanceId)
    {
        string id = instanceId.ToString();
        foreach (BattleUnit unit in deployment.Units)
        {
            if (unit.Id == id)
            {
                return unit;
            }
        }

        return null;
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
