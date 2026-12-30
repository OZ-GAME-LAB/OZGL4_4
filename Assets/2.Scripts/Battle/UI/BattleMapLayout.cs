using UnityEngine;

[DefaultExecutionOrder(50)] // 코어가 카메라와 배너 자리를 정한 뒤, 화면 흔들림보다는 먼저 맞춘다.
public class BattleMapLayout : MonoBehaviour
{
    [SerializeField] private Canvas hudCanvas;
    [Tooltip("코어가 골드·유물 줄 바로 아래로 옮기는 배너. 이 자리에 맵 위쪽 테두리를 맞춘다")]
    [SerializeField] private RectTransform topGuide;

    [SerializeField] private Canvas mapCanvas;
    [SerializeField] private RectTransform map;
    [Tooltip("맵 그림 위쪽 끝에서 나무 테두리까지의 높이. 이만큼은 골드·유물 줄 뒤로 숨는다")]
    [Min(0f)]
    [SerializeField] private float frameTop = 111f;
    [Tooltip("맵 그림 위쪽 끝에서 유닛이 서는 바닥까지의 높이")]
    [Min(0f)]
    [SerializeField] private float feltTop = 155f;
    [Tooltip("맵 아래쪽을 덮는 띠. 덮고 남은 바닥 한가운데에 전투판을 놓는다")]
    [SerializeField] private HudBackdrop backdrop;
    [Tooltip("받침대에서 보유 유닛이 서는 곳")]
    [SerializeField] private RectTransform rosterArea;

    private BattleFieldPlacement placement;
    private float mapTop = float.NaN;

    public void SetPlacement(BattleFieldPlacement fieldPlacement)
    {
        placement = fieldPlacement;
    }

    // 화면 크기나 코어가 정한 자리가 바뀔 때만 다시 놓는다.
    private void LateUpdate()
    {
        float inset = -topGuide.anchoredPosition.y;
        SetMapTop(frameTop - inset * hudCanvas.scaleFactor / mapCanvas.scaleFactor);
        if (placement != null && backdrop.IsShown && backdrop.WorldCamera != null)
        {
            PlaceField(backdrop.WorldCamera);
        }
    }

    private void PlaceField(Camera worldCamera)
    {
        Rect screen = ((RectTransform)mapCanvas.transform).rect;
        float worldPerUnit = worldCamera.orthographicSize * 2f / screen.height;
        Vector2 cameraPosition = worldCamera.transform.position;
        placement.CenterOn(cameraPosition + GetFeltCenter(screen) * worldPerUnit);
        if (backdrop.IsDeploying)
        {
            // 캔버스의 월드 자리는 카메라보다 한 프레임 늦어서, 캔버스 안에서의 자리로 계산한다.
            Vector2 rosterCenter = mapCanvas.transform.InverseTransformPoint(rosterArea.TransformPoint(rosterArea.rect.center));
            placement.PlaceRoster(cameraPosition + rosterCenter * worldPerUnit, rosterArea.rect.width * worldPerUnit);
        }
    }

    // 화면 가운데에서 잰 자리. 띠가 올라오는 동안 판이 따라 움직이지 않게, 다 올라온 높이로 계산한다.
    private Vector2 GetFeltCenter(Rect screen)
    {
        float top = screen.yMax + mapTop - feltTop;
        float bottom = screen.yMin + backdrop.RestHeight;
        return new Vector2(0f, (top + bottom) * 0.5f);
    }

    private void SetMapTop(float newTop)
    {
        if (newTop == mapTop)
        {
            return;
        }

        mapTop = newTop;
        map.offsetMax = new Vector2(map.offsetMax.x, mapTop);
    }
}
