using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class UnitStatusIcon
{
    [SerializeField] private GameObject root;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text roundLabel;

    public void Show(UnitStatusEntry entry)
    {
        icon.sprite = entry.Effect.Icon;
        roundLabel.SetText("{0}", entry.Rounds);
        root.SetActive(true);
    }

    public void Hide()
    {
        root.SetActive(false);
    }
}
