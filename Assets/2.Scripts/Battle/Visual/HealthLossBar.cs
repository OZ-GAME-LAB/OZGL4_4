using System;
using UnityEngine;

[Serializable]
public class HealthLossBar
{
    [Tooltip("왼쪽 끝이 기준인 1픽셀 폭 그림. 체력바 왼쪽 끝에 둔 빈 물건의 자식")]
    [SerializeField] private SpriteRenderer bar;

    [Header("잔상")]
    [Tooltip("깎인 만큼 그대로 남아 있는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float holdSeconds = 0.25f;
    [Tooltip("줄어들어 사라지는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float shrinkSeconds = 0.35f;

    [Header("예상 피해")]
    [Tooltip("한 번 깜빡이는 시간(초)")]
    [Min(0.1f)]
    [SerializeField] private float blinkSeconds = 0.8f;
    [Range(0f, 1f)]
    [SerializeField] private float blinkMinAlpha = 0.25f;

    private int startPixel;
    private int endPixel;
    private int shownEndPixel;
    private float time;
    private bool isTrailing;
    private bool isExpecting;

    public void Hide()
    {
        isTrailing = false;
        isExpecting = false;
        bar.enabled = false;
    }

    // 앞 잔상이 남아 있으면 그 끝에서 이어서 줄어든다. 길이 단위는 체력바 픽셀
    public void BeginTrail(int previousPixels, int currentPixels)
    {
        endPixel = isTrailing ? Mathf.Max(shownEndPixel, previousPixels) : previousPixels;
        startPixel = currentPixels;
        isTrailing = endPixel > startPixel;
        isExpecting = false;
        time = 0f;
        bar.enabled = isTrailing;
        Draw(endPixel, 1f);
    }

    public void ShowExpected(int remainingPixels, int currentPixels)
    {
        startPixel = remainingPixels;
        endPixel = currentPixels;
        isTrailing = false;
        isExpecting = endPixel > startPixel;
        time = 0f;
        bar.enabled = isExpecting;
        Draw(endPixel, 1f);
    }

    public void HideExpected()
    {
        if (isExpecting)
        {
            Hide();
        }
    }

    public void Tick(float deltaTime)
    {
        if (isTrailing)
        {
            time += deltaTime;
            TickTrail();
        }
        else if (isExpecting)
        {
            time += deltaTime;
            float wave = 0.5f + 0.5f * Mathf.Cos(time / blinkSeconds * Mathf.PI * 2f);
            Draw(endPixel, Mathf.Lerp(blinkMinAlpha, 1f, wave));
        }
    }

    private void TickTrail()
    {
        float progress = (time - holdSeconds) / shrinkSeconds;
        if (progress >= 1f)
        {
            Hide();
            return;
        }

        if (progress > 0f)
        {
            Draw(Mathf.RoundToInt(Mathf.Lerp(endPixel, startPixel, progress)), 1f);
        }
    }

    private void Draw(int end, float alpha)
    {
        shownEndPixel = end;
        Transform barTransform = bar.transform;
        barTransform.localPosition = new Vector3(startPixel * bar.sprite.bounds.size.x, 0f, 0f);
        barTransform.localScale = new Vector3(end - startPixel, 1f, 1f);
        Color color = bar.color;
        color.a = alpha;
        bar.color = color;
    }
}
