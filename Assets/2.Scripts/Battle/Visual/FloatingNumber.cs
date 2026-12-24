using UnityEngine;

public class FloatingNumber : MonoBehaviour
{
    [SerializeField] private SpriteRenderer chip;
    [Tooltip("왼쪽 자리부터. 이 개수보다 긴 숫자는 9로 채워 보여 준다")]
    [SerializeField] private SpriteRenderer[] digits;

    [Header("모양")]
    [SerializeField] private FloatingNumberStyle damageStyle;
    [SerializeField] private FloatingNumberStyle criticalStyle;
    [SerializeField] private FloatingNumberStyle shieldStyle;
    [Tooltip("옆 숫자와 겹치는 테두리 너비")]
    [Min(0f)]
    [SerializeField] private float digitOverlap = 0.03125f;
    [Tooltip("이 자릿수부터 칩을 키운다")]
    [Min(1)]
    [SerializeField] private int wideDigitCount = 3;
    [Min(1f)]
    [SerializeField] private float wideChipScale = 1.35f;

    [Header("움직임")]
    [Tooltip("발에서 처음 뜨는 곳까지")]
    [SerializeField] private Vector2 startOffset = new Vector2(0f, 0.8f);
    [SerializeField] private float riseHeight = 0.25f;
    [Tooltip("튀어나오는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float popSeconds = 0.15f;
    [Tooltip("튀어나올 때 가장 커지는 배율")]
    [SerializeField] private float popScale = 1.3f;
    [Min(0.01f)]
    [SerializeField] private float lifeSeconds = 0.9f;
    [Tooltip("사라지기 시작해서 다 사라질 때까지(초)")]
    [Min(0.01f)]
    [SerializeField] private float fadeSeconds = 0.25f;

    private Vector3 startPosition;
    private float baseScale;
    private float time;

    public bool IsPlaying { get { return gameObject.activeSelf; } }

    public void Play(int amount, FloatingNumberKind kind, Vector3 footPosition)
    {
        FloatingNumberStyle style = GetStyle(kind);
        int digitCount = ShowDigits(amount, style);
        chip.sprite = style.Chip;
        chip.transform.localScale = Vector3.one * (digitCount >= wideDigitCount ? wideChipScale : 1f);

        startPosition = footPosition + (Vector3)startOffset;
        baseScale = style.Scale;
        time = 0f;
        gameObject.SetActive(true);
        Animate();
    }

    public void Stop()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= lifeSeconds)
        {
            Stop();
            return;
        }

        Animate();
    }

    private void Animate()
    {
        float left = 1f - time / lifeSeconds;
        transform.position = startPosition + Vector3.up * (riseHeight * (1f - left * left)); // 처음에 빠르고 갈수록 느려진다.
        transform.localScale = Vector3.one * (baseScale * GetPop());
        SetAlpha(Mathf.Clamp01((lifeSeconds - time) / fadeSeconds));
    }

    // 작게 시작해 popScale까지 커졌다가 제 크기로 돌아온다.
    private float GetPop()
    {
        float progress = time / popSeconds;
        if (progress >= 2f)
        {
            return 1f;
        }

        return progress < 1f ? Mathf.Lerp(0.5f, popScale, progress) : Mathf.Lerp(popScale, 1f, progress - 1f);
    }

    private int ShowDigits(int amount, FloatingNumberStyle style)
    {
        int count = CountDigits(amount);
        if (count > digits.Length)
        {
            count = digits.Length;
            amount = GetLargestNumber(count);
        }

        float width = digitOverlap;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            bool isUsed = i < count;
            digits[i].gameObject.SetActive(isUsed);
            if (isUsed)
            {
                digits[i].sprite = style.GetDigit(amount % 10);
                amount /= 10;
                width += digits[i].sprite.bounds.size.x - digitOverlap;
            }
        }

        float left = -width * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float digitWidth = digits[i].sprite.bounds.size.x;
            digits[i].transform.localPosition = new Vector3(left + digitWidth * 0.5f, 0f, 0f);
            left += digitWidth - digitOverlap;
        }

        return count;
    }

    private void SetAlpha(float alpha)
    {
        Color color = new Color(1f, 1f, 1f, alpha);
        chip.color = color;
        for (int i = 0; i < digits.Length; i++)
        {
            digits[i].color = color;
        }
    }

    private FloatingNumberStyle GetStyle(FloatingNumberKind kind)
    {
        switch (kind)
        {
            case FloatingNumberKind.Critical:
                return criticalStyle;
            case FloatingNumberKind.Shield:
                return shieldStyle;
            default:
                return damageStyle;
        }
    }

    private static int CountDigits(int value)
    {
        int count = 1;
        while (value >= 10)
        {
            value /= 10;
            count++;
        }

        return count;
    }

    private static int GetLargestNumber(int digitCount)
    {
        int number = 0;
        for (int i = 0; i < digitCount; i++)
        {
            number = number * 10 + 9;
        }

        return number;
    }
}
