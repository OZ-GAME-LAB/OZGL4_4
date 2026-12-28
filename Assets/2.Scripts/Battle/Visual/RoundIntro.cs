using System;
using UnityEngine;

[Serializable]
public class RoundIntro
{
    [Tooltip("ROUND 글자를 보여 주는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float textSeconds = 0.8f;
    [Tooltip("쉴드·상태가 바뀐 뒤 첫 차례까지(초)")]
    [Min(0f)]
    [SerializeField] private float effectSeconds = 0.4f;

    private bool isTextShown;
    private float textLeft;
    private float effectLeft;

    public bool IsPlaying { get { return isTextShown || effectLeft > 0f; } }

    public void Begin()
    {
        isTextShown = true;
        textLeft = textSeconds;
        effectLeft = effectSeconds;
    }

    public void Stop()
    {
        isTextShown = false;
        effectLeft = 0f;
    }

    // 글자가 끝난 순간에만 true
    public bool Tick(float deltaTime)
    {
        if (!isTextShown)
        {
            effectLeft -= deltaTime;
            return false;
        }

        textLeft -= deltaTime;
        isTextShown = textLeft > 0f;
        return !isTextShown;
    }
}
