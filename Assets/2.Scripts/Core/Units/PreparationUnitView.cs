using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PreparationUnitView : MonoBehaviour
{
    [SerializeField] private TextMesh statsLabel;

    private BattleDeployment battleDeployment;

    internal RunState Run { get; private set; }
    internal OwnedUnit Unit { get; private set; }
    internal TextMesh StatsLabel => statsLabel;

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

        string label = $"{gameObject.name} [{FormatRank(Unit.SummonCard.Rank)}]";
        BattleUnit battleUnit = battleDeployment == null ? null : FindBattleUnit(battleDeployment, Unit.InstanceId);
        if (battleUnit != null)
        {
            BattleUnitData data = battleUnit.Data;
            string attack = data.Attack > 0 || data.MagicAttack == 0 ? $"ATK {data.Attack}  " : "";
            string magic = data.MagicAttack > 0 ? $"MATK {data.MagicAttack}  " : "";
            label += $"\n{attack}{magic}HP {data.MaxHealth}";
        }

        statsLabel.text = $"{label}\n{FormatPrimaryStats(Unit)}";
    }

    internal static string FormatPrimaryStats(OwnedUnit unit) =>
        $"{FormatStat("STR", unit.StrengthBreakdown)}\n{FormatStat("AGI", unit.AgilityBreakdown)}" +
        $"\n{FormatStat("INT", unit.IntelligenceBreakdown)}\n{FormatStat("LCK", unit.LuckBreakdown)}";

    private static string FormatStat(string name, UnitStatBreakdown stat)
    {
        string total = $"{name} {stat.Total}";
        if (stat.AbsorptionBonus == 0 && stat.RelicBonus == 0 && stat.BlackjackAdjustment == 0)
        {
            return total;
        }

        string absorption = stat.AbsorptionBonus == 0 ? "" : $"<color=#92DDD0>{stat.AbsorptionBonus:+0;-0} Absorb</color>";
        string relics = stat.RelicBonus == 0 ? "" : $"<color=#FFD481>{stat.RelicBonus:+0;-0} Relic</color>";
        string blackjack = stat.BlackjackAdjustment switch
        {
            < 0 => $"<color=#FFABAB>{stat.BlackjackAdjustment} Debuff</color>",
            > 0 => $"<color=#A8E6A2>+{stat.BlackjackAdjustment} Buff</color>",
            _ => ""
        };
        return $"{total} ({(absorption + " " + relics + " " + blackjack).Trim()})";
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
