using TMPro;
using UnityEngine;


//블랙잭 세션 도중 화면 상에 표시될 카드
//카드의 문양, 등급, 앞면 뒷면 등을 표시한다.
public class CardVisualizer : MonoBehaviour
{
    private CardInstance cardInstance;
    [SerializeField] TMP_Text cardSuitText;
    [SerializeField] TMP_Text cardRankText;

    public CardInstance CardInstance => cardInstance;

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
            cardSuitText.text = cardInstance.Data.Suit.ToString();
            cardRankText.text = cardInstance.Data.Rank.ToString();
        }
        else
        {
            cardSuitText.text = "?";
            cardRankText.text = "?";
        }
    }

 
}
