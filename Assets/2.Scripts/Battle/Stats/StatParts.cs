using System;
using UnityEngine;

public readonly struct StatParts
{
    private const int MainStatCount = 4;

    private readonly float baseValue;
    private readonly float strength;
    private readonly float agility;
    private readonly float intelligence;
    private readonly float luck;

    public StatParts(float baseValue, float strength = 0f, float agility = 0f, float intelligence = 0f, float luck = 0f)
    {
        this.baseValue = baseValue;
        this.strength = strength;
        this.agility = agility;
        this.intelligence = intelligence;
        this.luck = luck;
    }

    public int Total { get { return Round(baseValue + strength + agility + intelligence + luck); } }

    // 따로 반올림하면 합이 Total과 어긋난다. 내림한 뒤 남은 만큼을 버린 소수가 큰 쪽부터 1씩 준다.
    public RoundedStatParts GetRoundedParts()
    {
        // stackalloc: 배열을 힙이 아니라 스택에 만들어 쓰레기 메모리가 안 생긴다.
        Span<float> remainders = stackalloc float[MainStatCount] { strength, agility, intelligence, luck };
        Span<int> shares = stackalloc int[MainStatCount];
        int left = Total - Round(baseValue);
        for (int i = 0; i < MainStatCount; i++)
        {
            shares[i] = Mathf.FloorToInt(remainders[i]);
            remainders[i] -= shares[i];
            left -= shares[i];
        }

        for (; left > 0; left--)
        {
            int largest = 0;
            for (int i = 1; i < MainStatCount; i++)
            {
                if (remainders[i] > remainders[largest])
                {
                    largest = i;
                }
            }

            shares[largest]++;
            remainders[largest] = -1f;
        }

        return new RoundedStatParts(shares[0], shares[1], shares[2], shares[3]);
    }

    private static int Round(float value)
    {
        return Mathf.FloorToInt(value + 0.5f);
    }
}
