using UnityEngine;

public class UnitStatusDetails : MonoBehaviour
{
    [Tooltip("설명이 닫혀 있을 때만 켜는 키 안내")]
    [SerializeField] private GameObject hint;
    [SerializeField] private GameObject panel;
    [Tooltip("스킬도 걸린 상태도 없다고 알리는 글자")]
    [SerializeField] private GameObject emptyLabel;
    [Tooltip("상태보다 위에 놓는다. 한 유닛이 가진 스킬 수만큼 둔다")]
    [SerializeField] private UnitStatusDetailLine[] skillLines;
    [SerializeField] private UnitStatusDetailLine[] lines;
    [Tooltip("{0} 이름, {1} 설명")]
    [SerializeField] private string format = "<color=#FFD650>{0}</color> {1}";
    [Tooltip("{0} 스킬 이름, {1} 설명")]
    [SerializeField] private string skillFormat = "<color=#8FD3FF>{0}</color>\n{1}";

    [Header("스크롤")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [Tooltip("휠 한 칸에 움직이는 거리")]
    [SerializeField] private float scrollStep = 48f;

    private BattleUnit unit;
    private BattleUnitViewModel model;
    private UnitStatusEntry[] entries;
    private int count;
    private bool isOpen;

    public int LineCount { get { return lines.Length; } }

    // newModel: 라운드 시작 연출 전까지 지난 쿨타임을 보여 주려고 받는다.
    public void SetUnit(BattleUnit newUnit, BattleUnitViewModel newModel, UnitStatusEntry[] newEntries, int newCount)
    {
        unit = newUnit;
        model = newModel;
        entries = newEntries;
        count = newCount;
        Refresh();
    }

    public void SetOpen(bool shouldOpen)
    {
        if (shouldOpen != isOpen)
        {
            isOpen = shouldOpen;
            ScrollToTop();
            Refresh();
        }
    }

    // wheel: 휠을 위로 굴리면 양수
    public void Scroll(float wheel)
    {
        if (wheel == 0f || !panel.activeSelf)
        {
            return;
        }

        float hiddenHeight = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        float y = content.anchoredPosition.y - Mathf.Sign(wheel) * scrollStep;
        SetScroll(Mathf.Clamp(y, 0f, hiddenHeight));
    }

    public void ScrollToTop()
    {
        SetScroll(0f);
    }

    private void SetScroll(float y)
    {
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
    }

    private void Refresh()
    {
        hint.SetActive(!isOpen);
        panel.SetActive(isOpen);
        if (!isOpen || unit == null)
        {
            return;
        }

        emptyLabel.SetActive(unit.Data.SkillCount == 0 && count == 0);
        ShowSkills();
        for (int i = 0; i < lines.Length; i++)
        {
            if (i < count)
            {
                lines[i].ShowStatus(entries[i], format);
            }
            else
            {
                lines[i].Hide();
            }
        }
    }

    private void ShowSkills()
    {
        int skillCount = unit.Data.SkillCount;
        if (skillCount > skillLines.Length)
        {
            Debug.LogError($"스킬 설명 줄이 모자람: 스킬 {skillCount}, 줄 {skillLines.Length}", this);
        }

        for (int i = 0; i < skillLines.Length; i++)
        {
            if (i < skillCount)
            {
                skillLines[i].ShowSkill(unit, i, model.GetSkillCooldown(i), skillFormat);
            }
            else
            {
                skillLines[i].Hide();
            }
        }
    }
}
