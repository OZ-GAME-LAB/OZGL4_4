using DG.Tweening;
using UnityEngine;

//버튼들이 활성화/ 비활성화될 때 연출을 담당할 스크립트
//이걸 버튼에 넣지 말고 패널에 넣을 수 있도록
//버튼은 HoverEffector면 충분할 듯
public class ButtonEffector : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 originalPosition;
    private Vector3 originalScale;

    private Sequence seq1;
    private Sequence seq2;

    [Header("활성화 시 적용될 연출")]
    [SerializeField] private Ease ease1 = Ease.OutBack;
    [SerializeField] private Vector3 endValue1 = new Vector3(1.1f, 1.1f, 1.1f);
    [SerializeField] private float duration1 = 0.3f;

    [Header("비활성화 시 적용될 연출")]
    [SerializeField] private Ease ease2 = Ease.OutBack;
    [SerializeField] private Vector3 endValue2 = new Vector3(0f, 0f, 0f);
    [SerializeField] private float duration2 = 0.3f;



    private void Awake()
    {
        rect = GetComponent<RectTransform>();

        originalPosition = rect.anchoredPosition;

        originalScale = rect.localScale;

        InitSequence1();

        InitSequence2();

    }

    private void InitSequence1()
    {
        seq1 = DOTween.Sequence().Pause();

        seq1.Append(rect.DOShakeAnchorPos(duration1, 15f, 10, 90));

        seq1.Join(rect.DOScale(endValue1, duration1)).SetEase(ease1);

        seq1.SetAutoKill(false);
    }

    private void InitSequence2()
    {
        seq2 = DOTween.Sequence().Pause();

        seq2.Append(rect.DOShakeAnchorPos(duration2, 15f, 10, 90));

        seq2.Join(rect.DOScale(endValue2, duration2)).SetEase(ease2);

        seq2.SetAutoKill(false);

        seq2.OnComplete(()=>
        {
            gameObject.SetActive(false);
            rect.localScale = originalScale;
            rect.anchoredPosition = originalPosition;
        });
    }

    private void OnEnable()
    {
        if(seq1 != null)
        {
            seq1.Restart();
        }

    }


    public void DisableButton()
    {
        if(seq2 != null)
        {
            seq2.Restart();
        }
    }
}
