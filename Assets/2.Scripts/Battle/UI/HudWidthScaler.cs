using UnityEngine;

public class HudWidthScaler : MonoBehaviour
{
    [Tooltip("화면이 넉넉할 때의 크기")]
    [Min(0.1f)]
    [SerializeField] private float maxScale = 1.2f;
    [Tooltip("펼친 창까지 더한 폭")]
    [Min(1f)]
    [SerializeField] private float contentWidth = 806f;
    [Tooltip("양옆 버튼에 내줄 폭의 합")]
    [Min(0f)]
    [SerializeField] private float reservedWidth = 816f;

    private RectTransform area;
    private float fittedWidth = -1f;

    private void Awake()
    {
        area = (RectTransform)transform.parent;
    }

    private void OnEnable()
    {
        Fit();
    }

    // 창이 떠 있는 동안 화면 크기가 바뀔 수 있다.
    private void Update()
    {
        Fit();
    }

    private void Fit()
    {
        float width = area.rect.width;
        if (width == fittedWidth)
        {
            return;
        }

        fittedWidth = width;
        float scale = Mathf.Min(maxScale, (width - reservedWidth) / contentWidth);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
