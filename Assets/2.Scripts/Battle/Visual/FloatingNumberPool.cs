using System.Collections.Generic;
using UnityEngine;

public class FloatingNumberPool : MonoBehaviour
{
    private const int PrewarmCount = 8;

    private readonly List<FloatingNumber> numbers = new List<FloatingNumber>();
    private FloatingNumber prefab;

    public static FloatingNumberPool Create(Transform parent, FloatingNumber prefab)
    {
        FloatingNumberPool pool = new GameObject("FloatingNumberPool").AddComponent<FloatingNumberPool>();
        pool.transform.SetParent(parent, false);
        pool.prefab = prefab;
        for (int i = 0; i < PrewarmCount; i++)
        {
            pool.CreateNumber();
        }

        return pool;
    }

    public void Play(int amount, FloatingNumberKind kind, Vector3 footPosition)
    {
        GetIdleNumber().Play(amount, kind, footPosition);
    }

    public void StopAll()
    {
        for (int i = 0; i < numbers.Count; i++)
        {
            numbers[i].Stop();
        }
    }

    private FloatingNumber GetIdleNumber()
    {
        for (int i = 0; i < numbers.Count; i++)
        {
            if (!numbers[i].IsPlaying)
            {
                return numbers[i];
            }
        }

        return CreateNumber();
    }

    private FloatingNumber CreateNumber()
    {
        FloatingNumber number = Instantiate(prefab, transform);
        number.Stop();
        numbers.Add(number);
        return number;
    }
}
