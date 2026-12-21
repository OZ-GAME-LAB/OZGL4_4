using UnityEngine;

public class UnitStatusView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer selectionRing;
    [SerializeField] private Color allyRingColor = new Color(0.35f, 1f, 0.45f);
    [SerializeField] private Color enemyRingColor = new Color(1f, 0.3f, 0.25f);
    [SerializeField] private Color absorbRingColor = new Color(0.8f, 0.45f, 1f);

    private UnitSelectionMark shownMark = UnitSelectionMark.None;

    private void Awake()
    {
        selectionRing.gameObject.SetActive(false);
    }

    public void SetSelection(UnitSelectionMark mark)
    {
        if (mark == shownMark)
        {
            return;
        }

        shownMark = mark;
        bool isShown = mark != UnitSelectionMark.None;
        selectionRing.gameObject.SetActive(isShown);
        if (isShown)
        {
            selectionRing.color = GetRingColor(mark);
        }
    }

    private Color GetRingColor(UnitSelectionMark mark)
    {
        switch (mark)
        {
            case UnitSelectionMark.Ally:
                return allyRingColor;
            case UnitSelectionMark.Enemy:
                return enemyRingColor;
            case UnitSelectionMark.Absorb:
                return absorbRingColor;
            default:
                Debug.LogError($"고리 색이 없는 표시: {mark}", this);
                return Color.white;
        }
    }
}
