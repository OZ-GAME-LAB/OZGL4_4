using UnityEngine;
using UnityEngine.UI;

public class TurnOrderSlot : MonoBehaviour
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

    public void Show(Texture face, BattleTeam team, bool isCurrent, bool isDone)
    {
        bool isAlly = team == BattleTeam.Ally;
        portrait.texture = face;
        portrait.enabled = face != null;
        portrait.uvRect = isAlly ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f);
        teamFrame.color = isAlly ? allyColor : enemyColor;
        currentMark.SetActive(isCurrent);
        group.alpha = isDone ? doneAlpha : 1f;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
