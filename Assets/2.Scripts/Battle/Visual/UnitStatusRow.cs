using System;
using TMPro;
using UnityEngine;

[Serializable]
public class UnitStatusRow
{
    [SerializeField] private SpriteRenderer[] icons;
    [SerializeField] private TMP_Text[] roundTexts;

    private const int NotShown = -1;

    private UnitStatusEntry[] newEntries;
    private UnitStatusEntry[] shownEntries;
    private int shownCount = NotShown;

    public void Reset(UnityEngine.Object owner)
    {
        shownCount = NotShown;
        if (newEntries != null)
        {
            return;
        }

        if (icons.Length != roundTexts.Length)
        {
            Debug.LogError($"버프 칸의 그림과 숫자 개수가 다름: 그림 {icons.Length}, 숫자 {roundTexts.Length}", owner);
        }

        newEntries = new UnitStatusEntry[icons.Length];
        shownEntries = new UnitStatusEntry[icons.Length];
    }

    public void Refresh(BattleUnitViewModel model, bool isDebuff)
    {
        int count = model.GetStatuses(isDebuff, newEntries);
        if (!HasChanged(count))
        {
            return;
        }

        shownCount = count;
        for (int i = 0; i < icons.Length; i++)
        {
            bool isShown = i < count;
            icons[i].gameObject.SetActive(isShown);
            if (!isShown)
            {
                continue;
            }

            UnitStatusEntry entry = newEntries[i];
            shownEntries[i] = entry;
            icons[i].sprite = entry.Effect.Icon;
            roundTexts[i].SetText("{0}", entry.Rounds);
        }
    }

    private bool HasChanged(int count)
    {
        if (count != shownCount)
        {
            return true;
        }

        for (int i = 0; i < count; i++)
        {
            if (newEntries[i].Effect != shownEntries[i].Effect || newEntries[i].Rounds != shownEntries[i].Rounds)
            {
                return true;
            }
        }

        return false;
    }
}
