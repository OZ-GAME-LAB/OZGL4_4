using UnityEngine;

[CreateAssetMenu(fileName = "FxSheet", menuName = "Battle/Fx/Fx Sheet")]
public class FxSheet : ScriptableObject
{
    [SerializeField] private Sprite[] frames;
    [Min(1f)]
    [SerializeField] private float framesPerSecond = 30f;

    // 끝났으면 null
    public Sprite GetFrame(float time)
    {
        int index = (int)(time * framesPerSecond);
        return index < frames.Length ? frames[index] : null;
    }

    public Sprite GetLoopFrame(float time)
    {
        int index = (int)(time * framesPerSecond);
        return frames[index % frames.Length];
    }
}
