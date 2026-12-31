using UnityEngine;
using UnityEngine.Rendering;

// 지금은 맞는 순간의 짧은 흔들림만 필요해서 코드로 처리한다.
// 카메라 이동·확대가 들어가는 인게임 컷신 같은 연출을 추가할 때는 Cinemachine으로 변경한다.
[DefaultExecutionOrder(100)] // 코어가 카메라 자리를 정한 뒤에 흔든다.
public class BattleCameraShake : MonoBehaviour
{
    private const float HorizontalSpeed = 95f;
    private const float VerticalSpeed = 77f;

    [Tooltip("전장을 비추는 카메라를 여기서 받는다")]
    [SerializeField] private PlayerTurnController controller;
    [Tooltip("흔들리기 시작해서 멈출 때까지(초)")]
    [Min(0.01f)]
    [SerializeField] private float shakeSeconds = 0.35f;

    private float strength;
    private float secondsLeft;
    private bool isShifted; // 카메라를 옮겨 놓고 아직 안 되돌렸는지
    private Vector3 restPosition;
    private Vector3 shiftedPosition;

    private void Awake()
    {
        enabled = false;
        if (controller == null)
        {
            Debug.LogWarning("조작 컴포넌트가 비어 있어서 화면이 흔들리지 않는다", this);
        }
    }

    private void OnEnable()
    {
        RenderPipelineManager.endCameraRendering += OnCameraRendered;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnCameraRendered;
        RestoreCamera();
        secondsLeft = 0f;
    }

    // newStrength: 가장 많이 벗어나는 거리(월드 단위). 이미 더 세게 흔들리는 중이면 무시한다.
    public void Play(float newStrength)
    {
        bool isWeaker = newStrength < GetCurrentStrength();
        if (newStrength <= 0f || isWeaker || controller == null || controller.WorldCamera == null)
        {
            return;
        }

        strength = newStrength;
        secondsLeft = shakeSeconds;
        enabled = true;
    }

    public void Stop()
    {
        enabled = false;
    }

    private void LateUpdate()
    {
        RestoreCamera(); // 앞 프레임이 그려지지 않았으면 아직 남아 있다.
        secondsLeft -= Time.deltaTime;
        if (secondsLeft <= 0f || controller.WorldCamera == null)
        {
            enabled = false;
            return;
        }

        float current = GetCurrentStrength();
        Vector3 direction = new Vector3(Mathf.Cos(secondsLeft * HorizontalSpeed), Mathf.Sin(secondsLeft * VerticalSpeed), 0f);
        Transform cameraTransform = controller.WorldCamera.transform;
        restPosition = cameraTransform.position;
        shiftedPosition = restPosition + direction * current;
        cameraTransform.position = shiftedPosition;
        isShifted = true;
    }

    // 그리고 나면 바로 되돌려서, 칸 누르기와 코어의 카메라 자리 계산에는 흔들림이 섞이지 않는다.
    private void OnCameraRendered(ScriptableRenderContext context, Camera renderedCamera)
    {
        if (isShifted && renderedCamera == controller.WorldCamera)
        {
            RestoreCamera();
        }
    }

    private void RestoreCamera()
    {
        if (!isShifted)
        {
            return;
        }

        isShifted = false;
        if (controller == null || controller.WorldCamera == null)
        {
            return;
        }

        // 그 사이에 다른 코드가 카메라를 옮겼으면 그 자리를 따른다.
        Transform cameraTransform = controller.WorldCamera.transform;
        if (cameraTransform.position == shiftedPosition)
        {
            cameraTransform.position = restPosition;
        }
    }

    private float GetCurrentStrength()
    {
        float left = Mathf.Clamp01(secondsLeft / shakeSeconds);
        return strength * left;
    }
}
