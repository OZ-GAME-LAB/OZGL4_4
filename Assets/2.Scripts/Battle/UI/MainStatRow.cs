using System;
using TMPro;
using UnityEngine;

[Serializable]
public class MainStatRow
{
    private const float ZeroAlpha = 0.35f;
    private const float MinShownAmount = 0.5f; // 이보다 작으면 반올림해서 +0이 된다.

    [SerializeField] private TMP_Text valueLabel;
    [Tooltip("이 주스탯이 올린 수치. 앞에서부터 채우고 남는 칸은 끈다")]
    [SerializeField] private TMP_Text[] effectLabels;

    private int shownCount;

    // 전에 적은 효과도 함께 지운다.
    public void SetValue(int value)
    {
        valueLabel.SetText("{0}", value);
        valueLabel.alpha = value > 0 ? 1f : ZeroAlpha;
        shownCount = 0;
        for (int i = 0; i < effectLabels.Length; i++)
        {
            effectLabels[i].gameObject.SetActive(false);
        }
    }

    public void AddEffect(string format, float amount)
    {
        if (amount < MinShownAmount)
        {
            return;
        }

        if (shownCount == effectLabels.Length)
        {
            Debug.LogError($"주스탯 효과를 적을 칸이 모자람: {format}", valueLabel);
            return;
        }

        TMP_Text label = effectLabels[shownCount];
        label.SetText(format, amount);
        label.gameObject.SetActive(true);
        shownCount++;
    }
}
