using UnityEngine;

/// <summary>
/// 화면에 보이는 한 팀의 2×3 판. 칸 주소가 화면의 어디인지 알려 준다.
/// </summary>
public class BattleGridView : MonoBehaviour
{
    [SerializeField] private BattleTeam team;

    [Header("위, 중간, 아래 순서")]
    [SerializeField] private Transform[] frontCells;
    [SerializeField] private Transform[] backCells;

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
}
