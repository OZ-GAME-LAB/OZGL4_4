using TMPro;
using UnityEngine;

public class UnitStatPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text nameLabel;

    [Header("스탯")]
    [SerializeField] private TMP_Text healthLabel;
    [SerializeField] private TMP_Text shieldLabel;
    [SerializeField] private TMP_Text attackLabel;
    [Tooltip("마법 공격을 쓰는 유닛만 켜는 줄")]
    [SerializeField] private GameObject magicRow;
    [SerializeField] private TMP_Text magicLabel;
    [SerializeField] private TMP_Text defenseLabel;
    [SerializeField] private TMP_Text speedLabel;
    [SerializeField] private TMP_Text critLabel;
    [SerializeField] private TMP_Text skillLabel;

    [Header("버프로 바뀐 스탯 색")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color raisedColor = Color.green;
    [SerializeField] private Color loweredColor = Color.red;

    [Header("걸린 상태")]
    [Tooltip("버프부터 채우고 남는 칸에 디버프를 채운다")]
    [SerializeField] private UnitStatusIcon[] statusIcons;
    [Tooltip("상태가 걸릴 일이 없는 배치 화면에서는 비운다")]
    [SerializeField] private UnitStatusDetails details;

    private BattleUnitView view;
    private UnitStatusEntry[] entries;
    private bool isDirty;

    public BattleUnitView View { get { return view; } }

    public void Show(BattleUnitView newView, string unitName)
    {
        Unbind();
        view = newView;
        view.Model.Changed += MarkDirty;
        nameLabel.SetText(unitName);
        gameObject.SetActive(true);
        if (details != null)
        {
            details.ScrollToTop();
        }

        Refresh(view.Model);
    }

    public void Hide()
    {
        Unbind();
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        Unbind();
    }

    // 머리 위 체력처럼 맞는 순간에 바뀌도록 기다린다.
    private void LateUpdate()
    {
        if (isDirty && view != null && view.Model != null && !view.IsStatusHeld)
        {
            Refresh(view.Model);
        }
    }

    private void Unbind()
    {
        if (view != null && view.Model != null)
        {
            view.Model.Changed -= MarkDirty;
        }

        view = null;
    }

    private void MarkDirty()
    {
        isDirty = true;
    }

    private void Refresh(BattleUnitViewModel model)
    {
        isDirty = false;
        healthLabel.SetText("{0}/{1}", model.CurrentHealth, model.MaxHealth);
        shieldLabel.SetText("{0}", model.Shield);
        ShowStat(attackLabel, model.Attack, model.AttackTrend);
        magicRow.SetActive(model.UsesMagicAttack);
        ShowStat(magicLabel, model.MagicAttack, model.MagicAttackTrend);
        ShowStat(defenseLabel, model.Defense, model.DefenseTrend);
        ShowStat(speedLabel, model.Speed, model.SpeedTrend);
        critLabel.SetText("{0:0}%", model.CritChance);
        critLabel.color = GetTrendColor(model.CritChanceTrend);
        ShowSkill(model);
        ShowStatuses(model);
    }

    private void ShowStat(TMP_Text label, int value, int trend)
    {
        label.SetText("{0}", value);
        label.color = GetTrendColor(trend);
    }

    private void ShowSkill(BattleUnitViewModel model)
    {
        if (!model.HasSkill)
        {
            skillLabel.SetText("NONE");
        }
        else if (model.NextSkillCooldown > 0)
        {
            skillLabel.SetText("CD {0}", model.NextSkillCooldown);
        }
        else
        {
            skillLabel.SetText("READY");
        }
    }

    private void ShowStatuses(BattleUnitViewModel model)
    {
        entries ??= new UnitStatusEntry[GetStatusCapacity()];
        int count = model.GetStatuses(false, entries);
        count = model.GetStatuses(true, entries, count);
        for (int i = 0; i < statusIcons.Length; i++)
        {
            if (i < count)
            {
                statusIcons[i].Show(entries[i]);
            }
            else
            {
                statusIcons[i].Hide();
            }
        }

        if (details != null)
        {
            details.SetUnit(view.Unit, model, entries, count);
        }
    }

    private int GetStatusCapacity()
    {
        return details == null ? statusIcons.Length : Mathf.Max(statusIcons.Length, details.LineCount);
    }

    private Color GetTrendColor(int trend)
    {
        if (trend == 0)
        {
            return normalColor;
        }

        return trend > 0 ? raisedColor : loweredColor;
    }
}
