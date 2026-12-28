using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class FxProjectile : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private FxSheet sheet;
    private Vector3 from;
    private Vector3 to;
    private float duration;
    private float time;

    public bool IsFlying { get { return gameObject.activeSelf; } }

    // 그림은 오른쪽으로 날아가게 그려져 있고, 기준점은 촉이다.
    public void Launch(FxSheet newSheet, Vector3 start, Vector3 end, float seconds, int sortingOrder)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        sheet = newSheet;
        from = start;
        to = end;
        duration = seconds;
        time = 0f;

        Vector3 direction = end - start;
        bool isFlyingLeft = direction.x < 0f;
        spriteRenderer.flipX = isFlyingLeft;
        spriteRenderer.sortingOrder = sortingOrder;
        spriteRenderer.sprite = sheet.GetLoopFrame(0f);
        transform.SetPositionAndRotation(start, Quaternion.FromToRotation(isFlyingLeft ? Vector3.left : Vector3.right, direction));
        gameObject.SetActive(true);
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= duration)
        {
            gameObject.SetActive(false);
            return;
        }

        transform.position = Vector3.Lerp(from, to, time / duration);
        spriteRenderer.sprite = sheet.GetLoopFrame(time);
    }
}
