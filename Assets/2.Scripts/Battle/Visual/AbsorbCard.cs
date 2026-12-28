using UnityEngine;
using UnityEngine.UI;

public class AbsorbCard : MonoBehaviour
{
    private const int LightSortingOrder = 8; // 유닛 몸보다 위, 발밑 표시보다 아래

    [SerializeField] private Canvas canvas;
    [SerializeField] private RawImage card;
    [Tooltip("카드 뒷면")]
    [SerializeField] private Texture2D back;
    [Tooltip("유닛의 발에서 카드가 들어갈 곳까지")]
    [SerializeField] private Vector2 bodyOffset = new Vector2(0f, 0.38f);

    [Header("날아가기")]
    [Min(0.1f)]
    [SerializeField] private float flyTime = 0.6f;
    [Tooltip("앞면으로 시작해 도는 바퀴 수")]
    [Min(0f)]
    [SerializeField] private float turns = 1.5f;
    [Min(0f)]
    [SerializeField] private float arcHeight = 0.4f;
    [Tooltip("들어가는 순간의 크기")]
    [Range(0f, 1f)]
    [SerializeField] private float endScale = 0.28f;

    [Header("들어간 뒤")]
    [SerializeField] private FxPlayer lightPlayer;
    [SerializeField] private FxSheet lightSheet;
    [Min(0.1f)]
    [SerializeField] private float swellTime = 0.35f;
    [Tooltip("몸이 커지는 정도")]
    [Min(0f)]
    [SerializeField] private float swellAmount = 0.12f;

    private BattleUnitView target; // 재생 중이 아니면 null
    private Texture2D face;
    private Vector2 start;
    private float elapsed;

    private void Awake()
    {
        canvas.enabled = false;
        enabled = false;
    }

    // from: 재료 유닛의 가운데
    public void Play(Texture2D cardFace, Vector2 from, BattleUnitView newTarget)
    {
        Stop();
        face = cardFace;
        start = from;
        target = newTarget;
        elapsed = 0f;
        canvas.enabled = true;
        enabled = true;
        ShowFlight(0f);
    }

    private void LateUpdate()
    {
        // 전투가 시작되거나 그 유닛이 다시 흡수되면 화면이 지워진다.
        if (target == null)
        {
            Stop();
            return;
        }

        bool wasFlying = elapsed < flyTime;
        elapsed += Time.deltaTime;
        if (elapsed < flyTime)
        {
            ShowFlight(elapsed / flyTime);
            return;
        }

        if (wasFlying)
        {
            canvas.enabled = false;
            lightPlayer.Play(lightSheet, GetBodyPosition(), false, LightSortingOrder);
        }

        float progress = (elapsed - flyTime) / swellTime;
        if (progress >= 1f)
        {
            Stop();
            return;
        }

        SetSwell(Mathf.Sin(progress * Mathf.PI) * swellAmount);
    }

    private void Stop()
    {
        if (target != null)
        {
            SetSwell(0f);
        }

        target = null;
        canvas.enabled = false;
        enabled = false;
    }

    private void ShowFlight(float progress)
    {
        float eased = progress * progress * progress;
        Vector2 position = Vector2.Lerp(start, GetBodyPosition(), eased);
        position.y += Mathf.Sin(progress * Mathf.PI) * (1f - progress) * arcHeight;
        transform.position = position;

        float turn = Mathf.Cos(progress * turns * 2f * Mathf.PI);
        float scale = Mathf.Lerp(1f, endScale, eased);
        card.texture = turn >= 0f ? face : back;
        card.rectTransform.localScale = new Vector3(Mathf.Abs(turn) * scale, scale, 1f);
    }

    private Vector2 GetBodyPosition()
    {
        return (Vector2)target.transform.position + bodyOffset;
    }

    private void SetSwell(float amount)
    {
        target.Character.transform.localScale = Vector3.one * (1f + amount);
    }
}
