using UnityEngine;

public class HudBackdrop : MonoBehaviour
{
    private const float MaxStepSeconds = 0.04f; // 시작 순간 화면이 버벅여도 중간을 건너뛰지 않게 한다.

    [Tooltip("띠만 그리는 캔버스. 보유 유닛이 띠 위에 보이도록 켜질 때 HUD에서 떼어 테이블과 유닛 사이에 그린다")]
    [SerializeField] private Canvas barCanvas;
    [SerializeField] private RectTransform bar;
    [Tooltip("전투가 시작될 때 아래에서 올라오는 전투 버튼 묶음")]
    [SerializeField] private RectTransform battlePanel;
    [Tooltip("전투 중 띠 높이. 배치 중에는 보유 유닛 줄에 맞춘다")]
    [Min(0f)]
    [SerializeField] private float battleHeight = 192f;
    [Tooltip("올라오는 데 걸리는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float riseSeconds = 0.7f;

    private float height;
    private float startHeight;
    private float rosterTop;
    private float elapsed;
    private bool isShown;
    private bool isDeploying;

    private void Awake()
    {
        // HUD 캔버스 안에 있으면 늘 유닛 앞에 그려진다.
        barCanvas.transform.SetParent(null, false);
        barCanvas.renderMode = RenderMode.ScreenSpaceCamera;
    }

    private void OnEnable()
    {
        barCanvas.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        // 씬이 닫힐 때는 띠가 먼저 사라질 수 있다.
        if (barCanvas != null)
        {
            barCanvas.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (barCanvas != null)
        {
            Destroy(barCanvas.gameObject);
        }
    }

    private void Update()
    {
        // 배치 중에는 카메라가 바뀌면 유닛 줄 자리도 바뀌므로 다 올라온 뒤에도 맞춘다.
        if (!isShown || (!isDeploying && elapsed >= riseSeconds))
        {
            return;
        }

        elapsed += Mathf.Min(Time.deltaTime, MaxStepSeconds);
        float left = 1f - Mathf.Clamp01(elapsed / riseSeconds);
        left *= left * left; // 빠르게 올라오다 천천히 멈춘다
        SetHeight(Mathf.Lerp(isDeploying ? GetRosterHeight() : battleHeight, startHeight, left));
        if (!isDeploying)
        {
            SetPanelY(-battleHeight * left);
        }
    }

    public void SetCamera(Camera worldCamera)
    {
        barCanvas.worldCamera = worldCamera;
    }

    // worldTop: 띠가 덮어야 하는 보유 유닛 줄의 윗선
    public void RiseForDeployment(float worldTop)
    {
        rosterTop = worldTop;
        isDeploying = true;
        BeginMove();
    }

    public void RiseForBattle()
    {
        isDeploying = false;
        SetPanelY(-battleHeight);
        BeginMove();
    }

    public void Hide()
    {
        isShown = false;
        SetHeight(0f);
    }

    private void BeginMove()
    {
        isShown = true;
        startHeight = height;
        elapsed = 0f;
    }

    private float GetRosterHeight()
    {
        float screenY = barCanvas.worldCamera.WorldToScreenPoint(new Vector3(0f, rosterTop, 0f)).y;
        return Mathf.Max(0f, screenY / barCanvas.scaleFactor);
    }

    private void SetHeight(float newHeight)
    {
        // 다 올라온 뒤 같은 값을 매 프레임 넣지 않는다.
        if (newHeight == height)
        {
            return;
        }

        height = newHeight;
        bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, height - bar.rect.height);
    }

    private void SetPanelY(float y)
    {
        battlePanel.anchoredPosition = new Vector2(battlePanel.anchoredPosition.x, y);
    }
}
