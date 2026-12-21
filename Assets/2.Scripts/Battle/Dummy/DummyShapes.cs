using UnityEngine;

/// <summary>
/// 확인용 화면이 네모와 글자를 만들 때 쓰는 도구. 진짜 화면을 만들면 지운다.
/// sortingOrder: 칸 0, 칸 표시 1, 유닛·버튼 2, 글자·체력바 3~5, 상세 스탯 6~7
/// </summary>
public class DummyShapes
{
    private readonly SpriteRenderer boxPrefab;
    private readonly Font font;

    public DummyShapes(SpriteRenderer boxPrefab, Font font)
    {
        this.boxPrefab = boxPrefab;
        this.font = font;
    }

    public SpriteRenderer CreateBox(Transform parent, Vector3 localPosition, Color color, Vector2 size, int sortingOrder)
    {
        SpriteRenderer box = Object.Instantiate(boxPrefab, parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = new Vector3(size.x, size.y, 1f);
        box.color = color;
        box.sortingOrder = sortingOrder;
        return box;
    }

    public TextMesh CreateText(Transform parent, Vector3 localPosition, float size, Color color, int sortingOrder)
    {
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(parent, false);
        textObject.transform.localPosition = localPosition;

        TextMesh text = textObject.AddComponent<TextMesh>();
        text.font = font;
        text.fontSize = 48;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;

        MeshRenderer textRenderer = textObject.GetComponent<MeshRenderer>();
        textRenderer.sharedMaterial = font.material;
        textRenderer.sortingOrder = sortingOrder;
        return text;
    }
}
