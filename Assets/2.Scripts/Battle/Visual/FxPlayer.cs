using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class FxPlayer : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private FxSheet sheet;
    private float time;

    public bool IsPlaying { get { return gameObject.activeSelf; } }

    // 효과 그림은 오른쪽을 보고 그려져 있다.
    public void Play(FxSheet newSheet, Vector3 position, bool faceLeft, int sortingOrder)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        sheet = newSheet;
        time = 0f;
        transform.position = position;
        spriteRenderer.flipX = faceLeft;
        spriteRenderer.sortingOrder = sortingOrder;
        spriteRenderer.sprite = sheet.GetFrame(0f);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        time += Time.deltaTime;
        Sprite frame = sheet.GetFrame(time);
        if (frame == null)
        {
            gameObject.SetActive(false);
            return;
        }

        spriteRenderer.sprite = frame;
    }
}
