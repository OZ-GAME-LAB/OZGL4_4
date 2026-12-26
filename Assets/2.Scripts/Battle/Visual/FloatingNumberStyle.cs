using System;
using UnityEngine;

[Serializable]
public struct FloatingNumberStyle
{
    [SerializeField] private Sprite chip;
    [Tooltip("0부터 9까지 순서대로")]
    [SerializeField] private Sprite[] digits;
    [Min(0.1f)]
    [SerializeField] private float scale;

    public readonly Sprite Chip { get { return chip; } }
    public readonly float Scale { get { return scale; } }

    public readonly Sprite GetDigit(int digit)
    {
        return digits[digit];
    }
}
