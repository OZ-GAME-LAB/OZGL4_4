using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


//블랙잭 세션 도중 화면 상에 표시될 카드
//카드의 문양, 등급, 앞면 뒷면 등을 표시한다.
public class CardVisualizer : MonoBehaviour
{
    private CardInstance cardInstance;
    //[SerializeField] TMP_Text cardSuitText;
    //[SerializeField] TMP_Text cardRankText;

    [Header("카드 뒤집기 연출 시간")]
    [SerializeField] private float flipDuration = 0.2f;

    [Header("카드 뒷면")]
    [SerializeField] private GameObject cardClose;

    [Header("카드 앞면")]
    [SerializeField] private Image image;

    private Vector3 originalScale;

    public CardInstance CardInstance => cardInstance;

    private void Awake()
    {
        originalScale = transform.localScale;
        image = GetComponent<Image>();        
    }

    //초기화하면서, 동시에 카드의 명칭을 필드에 표기한다.
    public void Initialize(CardInstance cardInstance)
    {
        this.cardInstance = cardInstance;

        RefreshCardText();



    }

    //카드에 표기된 텍스트를 갱신한다.
    public void RefreshCardText()
    {
        if (cardInstance == null)
        {
            return;
        }


        if (cardInstance.isOpened)
        {
            //cardSuitText.text = cardInstance.Data.Suit.ToString();
            //cardRankText.text = cardInstance.Data.Rank.ToString();
            image.sprite = cardInstance.Data.CardFront;

            ShowFront();
        }
        else
        {
            //cardSuitText.text = "?";
            //cardRankText.text = "?";
            ShowBack();
        }
    }

    public void ShowBack() { cardClose.SetActive(true); }   //카드 뒷면 표시

    [ContextMenu("ShowFront")]
    public void ShowFront() { cardClose.SetActive(false); } //카드 앞면 표시

    public void FlipCard()
    {
        //if (cardInstance.isOpened) return;


        StartCoroutine(FlipCardCo());
    }

    private IEnumerator FlipCardCo()
    {
        Debug.Log("카드 뒤집기 시작");

        float timer = 0;

        while(timer < flipDuration)
        {
            timer += Time.deltaTime;

            float t = timer / flipDuration;
            float x = Mathf.Lerp(1f, 0f, t);

            transform.localScale = new Vector3(originalScale.x * x, originalScale.y, originalScale.z);
            yield return null;
        }
        RefreshCardText();
        ShowFront();
        timer = 0;

        while (timer < flipDuration)
        {
            timer += Time.deltaTime;

            float t = timer / flipDuration;
            float x = Mathf.Lerp(0f, 1f, t);

            transform.localScale = new Vector3(originalScale.x * x, originalScale.y, originalScale.z);

            yield return null;
        }

        transform.localScale = originalScale;
    }

 
}
