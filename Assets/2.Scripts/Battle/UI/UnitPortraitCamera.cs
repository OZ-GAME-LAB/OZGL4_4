using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UnitPortraitCamera : MonoBehaviour
{
    private const int DepthBits = 24;

    [Tooltip("꺼 둔 카메라. 찍을 때만 쓴다")]
    [SerializeField] private Camera portraitCamera;
    [Tooltip("발에서 얼굴 가운데까지")]
    [SerializeField] private Vector2 faceOffset;
    [Tooltip("찍은 그림의 가로·세로 픽셀")]
    [Min(16)]
    [SerializeField] private int size = 64;

    private readonly Dictionary<UnitMotionAnimator, RenderTexture> portraits = new Dictionary<UnitMotionAnimator, RenderTexture>();

    private void OnDestroy()
    {
        foreach (RenderTexture portrait in portraits.Values)
        {
            portrait.Release();
            Destroy(portrait);
        }

        portraits.Clear();
    }

    public Texture GetPortrait(UnitMotionAnimator bodyPrefab)
    {
        // 화면이 바뀌면 그래픽 장치가 그림을 비울 수 있어 남아 있는지도 본다.
        if (portraits.TryGetValue(bodyPrefab, out RenderTexture portrait) && portrait.IsCreated())
        {
            return portrait;
        }

        if (portrait == null)
        {
            portrait = new RenderTexture(size, size, DepthBits, RenderTextureFormat.ARGB32);
            portrait.filterMode = FilterMode.Point;
            portraits.Add(bodyPrefab, portrait);
        }

        Shoot(bodyPrefab, portrait);
        return portrait;
    }

    private void Shoot(UnitMotionAnimator bodyPrefab, RenderTexture target)
    {
        Vector3 facePosition = portraitCamera.transform.position + Vector3.forward;
        Vector3 footPosition = facePosition - (Vector3)faceOffset;
        UnitMotionAnimator body = Instantiate(bodyPrefab, footPosition, Quaternion.identity);
        body.LookRight();
        SortingGroup.UpdateAllSortingGroups(); // 막 만든 몸은 그리는 순서가 아직 정해지지 않았다.

        portraitCamera.targetTexture = target;
        portraitCamera.Render();
        portraitCamera.targetTexture = null;

        body.gameObject.SetActive(false); // Destroy는 프레임 끝에 지우므로 먼저 감춘다.
        Destroy(body.gameObject);
    }
}
