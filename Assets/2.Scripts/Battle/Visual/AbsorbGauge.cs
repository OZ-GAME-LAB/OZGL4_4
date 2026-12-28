using UnityEngine;
using UnityEngine.UI;

public class AbsorbGauge : MonoBehaviour
{
    [SerializeField] private DeploymentController controller;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Image fill;
    [Tooltip("유닛의 발에서 고리 가운데까지")]
    [SerializeField] private Vector2 offset = new Vector2(0f, 0.38f);
    [SerializeField] private Color fillingColor = new Color(0.8f, 0.45f, 1f);
    [Tooltip("다 차서 놓으면 흡수될 때")]
    [SerializeField] private Color readyColor = new Color(1f, 0.85f, 0.3f);

    private void LateUpdate()
    {
        float progress = controller.AbsorbProgress;
        bool isShown = progress > 0f;
        if (canvas.enabled != isShown)
        {
            canvas.enabled = isShown;
        }

        if (!isShown)
        {
            return;
        }

        fill.fillAmount = progress;
        fill.color = controller.IsAbsorbReady ? readyColor : fillingColor;
        transform.position = controller.AbsorbTarget.transform.position + (Vector3)offset;
    }
}
