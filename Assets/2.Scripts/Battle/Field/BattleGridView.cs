using UnityEngine;

public class BattleGridView : MonoBehaviour
{
    [SerializeField] private BattleTeam team;

    [Header("위, 중간, 아래 순서")]
    [SerializeField] private Transform[] frontCells;
    [SerializeField] private Transform[] backCells;

    [Header("칸 고르기")]
    [Tooltip("칸 하나를 누른 것으로 보는 크기")]
    [SerializeField] private Vector2 clickSize = new Vector2(1.4f, 1.4f);
    [SerializeField] private Color selectableColor = new Color(0.45f, 0.85f, 0.5f);
    [SerializeField] private Color affectedColor = new Color(1f, 0.75f, 0.25f);

    private SpriteRenderer[] frontRenderers;
    private SpriteRenderer[] backRenderers;
    private Color normalColor;

    public BattleTeam Team { get { return team; } }

    public Vector3 GetCellPosition(GridPosition position)
    {
        if (!BattleGrid.IsInside(position))
        {
            Debug.LogError($"판 밖의 칸: {team} {position}", this);
            return transform.position;
        }

        Transform[] cells = position.Line == GridLine.Front ? frontCells : backCells;
        return cells[position.Lane].position;
    }

    public bool TryGetCell(Vector2 worldPoint, out GridPosition position)
    {
        return TryGetCell(GridLine.Front, worldPoint, out position) || TryGetCell(GridLine.Back, worldPoint, out position);
    }

    public void SetMark(GridPosition position, BattleCellMark mark)
    {
        if (!BattleGrid.IsInside(position))
        {
            Debug.LogError($"판 밖의 칸: {team} {position}", this);
            return;
        }

        CacheRenderers();
        SpriteRenderer[] renderers = position.Line == GridLine.Front ? frontRenderers : backRenderers;
        renderers[position.Lane].color = GetColor(mark);
    }

    private bool TryGetCell(GridLine line, Vector2 worldPoint, out GridPosition position)
    {
        Transform[] cells = line == GridLine.Front ? frontCells : backCells;
        for (int lane = 0; lane < cells.Length; lane++)
        {
            Vector2 offset = worldPoint - (Vector2)cells[lane].position;
            if (Mathf.Abs(offset.x) <= clickSize.x * 0.5f && Mathf.Abs(offset.y) <= clickSize.y * 0.5f)
            {
                position = new GridPosition(line, lane);
                return true;
            }
        }

        position = default;
        return false;
    }

    private Color GetColor(BattleCellMark mark)
    {
        switch (mark)
        {
            case BattleCellMark.Selectable:
                return selectableColor;
            case BattleCellMark.Affected:
                return affectedColor;
            default:
                return normalColor;
        }
    }

    // 판이 꺼져 있으면 Awake가 아직 안 불렸을 수 있어서 처음 쓸 때 찾아 둔다.
    private void CacheRenderers()
    {
        if (frontRenderers != null)
        {
            return;
        }

        frontRenderers = FindRenderers(frontCells);
        backRenderers = FindRenderers(backCells);
        normalColor = frontRenderers[0].color;
    }

    private static SpriteRenderer[] FindRenderers(Transform[] cells)
    {
        SpriteRenderer[] renderers = new SpriteRenderer[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            renderers[i] = cells[i].GetComponent<SpriteRenderer>();
        }

        return renderers;
    }
}
