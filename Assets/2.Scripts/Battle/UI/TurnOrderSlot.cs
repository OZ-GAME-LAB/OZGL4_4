using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TurnOrderSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RawImage portrait;
    [Tooltip("팀 색을 칠할 그림")]
    [SerializeField] private Graphic teamFrame;
    [SerializeField] private Color allyColor = Color.blue;
    [SerializeField] private Color enemyColor = Color.red;
    [Tooltip("지금 차례일 때만 켜는 표시")]
    [SerializeField] private GameObject currentMark;
    [SerializeField] private CanvasGroup group;
    [Tooltip("이번 라운드에 이미 움직인 유닛의 진하기")]
    [Range(0f, 1f)]
    [SerializeField] private float doneAlpha = 0.4f;
    [Tooltip("이 유닛을 가리키는 동안의 크기")]
    [Min(1f)]
    [SerializeField] private float pointedScale = 1.2f;
    [SerializeField] private Color pointedColor = Color.white;

    private BattleTeam team;
    private bool isDone;
    private bool isPointed;

    public event Action<TurnOrderSlot> PointerEntered;
    public event Action<TurnOrderSlot> PointerExited;

    public void Show(Texture face, BattleTeam unitTeam, bool isCurrent, bool hasActed)
    {
        team = unitTeam;
        isDone = hasActed;
        bool isAlly = team == BattleTeam.Ally;
        portrait.texture = face;
        portrait.enabled = face != null;
        portrait.uvRect = isAlly ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f);
        currentMark.SetActive(isCurrent);
        gameObject.SetActive(true);
        Refresh();
    }

    public void SetPointed(bool pointed)
    {
        if (pointed != isPointed)
        {
            isPointed = pointed;
            Refresh();
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        PointerEntered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        PointerExited?.Invoke(this);
    }

    // 이미 움직인 유닛도 가리키는 동안에는 또렷하게 보인다.
    private void Refresh()
    {
        Color teamColor = team == BattleTeam.Ally ? allyColor : enemyColor;
        teamFrame.color = isPointed ? pointedColor : teamColor;
        group.alpha = isDone && !isPointed ? doneAlpha : 1f;
        float scale = isPointed ? pointedScale : 1f;
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
