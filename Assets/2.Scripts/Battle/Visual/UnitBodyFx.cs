using UnityEngine;

public class UnitBodyFx : MonoBehaviour
{
    private const int SortingOrder = 6; // 유닛 몸(3~5)보다 위, 맞는 효과(8)보다 아래

    private SpriteRenderer spriteRenderer;
    private StatusEffect effect; // 지금 몸에 띄운 상태. 없으면 null
    private FxSheet endSheet; // 풀리는 효과를 트는 중이면 그 그림
    private float time;

    public static UnitBodyFx Create(Transform parent)
    {
        UnitBodyFx bodyFx = new GameObject("BodyFx").AddComponent<UnitBodyFx>();
        bodyFx.transform.SetParent(parent, false);
        bodyFx.spriteRenderer = bodyFx.gameObject.AddComponent<SpriteRenderer>();
        bodyFx.spriteRenderer.sortingOrder = SortingOrder;
        bodyFx.enabled = false;
        return bodyFx;
    }

    // null이면 띄우던 상태가 풀린 것
    public void Show(StatusEffect newEffect)
    {
        if (newEffect == effect)
        {
            return;
        }

        endSheet = newEffect == null ? effect.EndFx : null;
        effect = newEffect;
        time = 0f;
        FitFxScale();
        enabled = true;
        Draw();
    }

    public void Clear()
    {
        effect = null;
        endSheet = null;
        Stop();
    }

    private void Update()
    {
        time += Time.deltaTime;
        Draw();
    }

    private void Draw()
    {
        if (effect != null)
        {
            spriteRenderer.sprite = effect.HoldFx.GetLoopFrame(time);
            return;
        }

        Sprite frame = endSheet != null ? endSheet.GetFrame(time) : null;
        if (frame == null)
        {
            Stop();
            return;
        }

        spriteRenderer.sprite = frame;
    }

    private void Stop()
    {
        spriteRenderer.sprite = null;
        enabled = false;
    }

    // 유닛은 줄여 그리지만 맞는 효과는 원래 크기라서, 이어질 때 크기가 튀지 않게 맞춘다.
    private void FitFxScale()
    {
        transform.localScale = Vector3.one / transform.parent.lossyScale.x;
    }
}
