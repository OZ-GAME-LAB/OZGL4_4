using UnityEngine;

public class BattleFieldPlacement : MonoBehaviour
{
    private const float MinMove = 0.001f; // 이보다 작은 차이는 계산 오차로 본다.

    [SerializeField] private BattleGridView allyGrid;
    [SerializeField] private BattleGridView enemyGrid;
    [SerializeField] private DeploymentFieldView deploymentView;

    // 두 팀 칸의 한가운데를 이 자리로 옮긴다. 칸에 선 유닛은 판의 자식이라 같이 움직인다.
    public void CenterOn(Vector2 worldPoint)
    {
        Vector2 center = (allyGrid.GetCellPosition(new GridPosition(GridLine.Back, 0))
            + enemyGrid.GetCellPosition(new GridPosition(GridLine.Back, BattleGrid.LaneCount - 1))) * 0.5f;
        Vector2 offset = worldPoint - center;
        if (offset.sqrMagnitude < MinMove * MinMove)
        {
            return;
        }

        transform.position += (Vector3)offset;
    }

    // 판이 움직이면 보유 유닛도 따라 움직이므로 CenterOn 뒤에 부른다.
    public void PlaceRoster(Vector2 worldCenter, float worldWidth)
    {
        deploymentView.PlaceRoster(worldCenter, worldWidth);
    }
}
