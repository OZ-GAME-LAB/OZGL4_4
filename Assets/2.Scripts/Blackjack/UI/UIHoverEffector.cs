using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;


//마우스를 올리고 때는 것에 따라 / 모바일 환경에선 터치를 누르고 때는 것에 따라
//DOTween 효과를 부여할 클래스
//IpointerEnterHandler, IPointerExitHandler는 PC용 / IPointerDownHandler, IPointerUpHandler는 모바일용

public class UIHoverEffector : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Vector3 originalScale;
    [Header("크기 설정")]
    [SerializeField] private float hoverScale = 1.09f;

    private Tween zoomInTween;
    private Tween zoomOutTween;

    private void Awake()
    {
        //원본크기 저장
        originalScale = transform.localScale;

        //Tween행동을 저장
        zoomInTween = transform
            .DOScale(hoverScale, 0.15f)
            .SetEase(Ease.OutQuad)
            .Pause()
            .SetAutoKill(false);

        zoomOutTween = transform
            .DOScale(originalScale, 0.15f)
            .SetEase(Ease.OutQuad)
            .Pause()
            .SetAutoKill(false);
    }


    //버튼에 마우스를 댈 때
    public void OnPointerEnter(PointerEventData eventData)
    {        
        zoomOutTween.Pause();
        zoomInTween.Restart();        
    }

    //버튼에서 마우스를 땔 때
    public void OnPointerExit(PointerEventData eventData)
    {
        zoomInTween.Pause();
        zoomOutTween.Restart();
    }
    
    //버튼을 최초 클릭할 때
    //public void OnPointerDown(PointerEventData eventData)
    //{ 
    //    zoomOutTween.Pause();
    //    zoomInTween.Restart();
    //}

    ////버튼 클릭이 끝났을 때
    //public void OnPointerUp(PointerEventData eventData)
    //{
    //    zoomInTween.Pause();
    //    zoomOutTween.Restart();
    //}

    private void OnDestroy()
    {
        zoomInTween?.Kill();
        zoomOutTween?.Kill();
    }
}
