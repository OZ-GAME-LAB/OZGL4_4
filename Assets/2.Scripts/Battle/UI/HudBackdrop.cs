using UnityEngine;
using UnityEngine.UI;

public class HudBackdrop : MonoBehaviour
{
    private const float MaxStepSeconds = 0.04f; // 시작 순간 화면이 버벅여도 중간을 건너뛰지 않게 한다.

    [Tooltip("띠가 화면 비율을 맞출 때 따르는 HUD 캔버스 설정")]
    [SerializeField] private CanvasScaler hudScaler;
    [Tooltip("띠만 그리는 캔버스. 보유 유닛이 띠 위에 보이도록 켜질 때 HUD에서 떼어 테이블과 유닛 사이에 그린다")]
    [SerializeField] private Canvas barCanvas;
    [SerializeField] private RectTransform bar;
    [Tooltip("배치부터 전투가 치워질 때까지 까는 전투 전용 맵. 바닥 색은 안에 있는 Felt의 Color로 바꾼다")]
    [SerializeField] private RectTransform map;
    [Tooltip("배치가 시작될 때 아래에서 올라오는 유닛 수·START 묶음")]
    [SerializeField] private RectTransform deploymentPanel;
    [Tooltip("전투가 시작될 때 아래에서 올라오는 전투 버튼 묶음")]
    [SerializeField] private RectTransform battlePanel;
    [Tooltip("배치 중에만 띠 위에 까는, 보유 유닛이 서는 받침대")]
    [SerializeField] private GameObject rosterTray;
    [Min(0f)]
    [SerializeField] private float barHeight = 192f;
    [Tooltip("올라오는 데 걸리는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float riseSeconds = 0.7f;

    private float height;
    private float startHeight;
    private float elapsed;
    private bool isShown;
    private bool isDeploying;

    public bool IsShown { get { return isShown; } }
    public bool IsDeploying { get { return isShown && isDeploying; } }
    public Camera WorldCamera { get { return barCanvas.worldCamera; } }

    // 다 올라왔을 때의 띠 높이
    public float RestHeight { get { return barHeight; } }

    private void Awake()
    {
        // 화면 비율이 달라도 띠와 버튼이 같은 비율로 커지고 작아지게, 씬에서 바꾼 HUD 설정을 따른다.
        CanvasScaler barScaler = barCanvas.GetComponent<CanvasScaler>();
        barScaler.screenMatchMode = hudScaler.screenMatchMode;
        barScaler.matchWidthOrHeight = hudScaler.matchWidthOrHeight;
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
        if (!isShown || elapsed >= riseSeconds)
        {
            return;
        }

        elapsed += Mathf.Min(Time.deltaTime, MaxStepSeconds);
        float left = 1f - Mathf.Clamp01(elapsed / riseSeconds);
        left *= left * left; // 빠르게 올라오다 천천히 멈춘다
        SetHeight(Mathf.Lerp(barHeight, startHeight, left));
        SetPanelY(-barHeight * left);
    }

    public void SetCamera(Camera worldCamera)
    {
        barCanvas.worldCamera = worldCamera;
    }

    public void RiseForDeployment()
    {
        isDeploying = true;
        BeginMove();
    }

    public void RiseForBattle()
    {
        isDeploying = false;
        BeginMove();
    }

    public void Hide()
    {
        isShown = false;
        map.gameObject.SetActive(false);
        rosterTray.SetActive(false);
        SetHeight(0f);
    }

    private void BeginMove()
    {
        isShown = true;
        map.gameObject.SetActive(true);
        rosterTray.SetActive(isDeploying);
        startHeight = height;
        elapsed = 0f;
        SetPanelY(-barHeight);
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
        RectTransform panel = isDeploying ? deploymentPanel : battlePanel;
        panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, y);
    }
}
