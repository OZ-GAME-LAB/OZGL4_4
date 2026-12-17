using System.Collections.Generic;
using UnityEngine;


//CardInstance를 저장하는 클래스.
//딜러와 플레이어 덱의 공통기능(카드 추출, 셔플 등) 담당한다.


[System.Serializable]
public class DeckBase
{
    [SerializeField] private List<CardInstance> cardInstances = new List<CardInstance>();

    //현재 덱에 남은 카드 갯수를 반환하는 프로퍼티
    public int CardCount => cardInstances.Count;

    //가장 위의 인덱스의 카드를 반환하며, 성공적으로 반환 시 인덱스를 1씩 당긴다.
    public CardInstance DrawCard()
    {
        if(cardInstances.Count == 0 || cardInstances[0] == null || cardInstances[0].Data == null)
        {
            Debug.Log("[Deck] : 반환할 카드가 없습니다.");
            return null;
        }

        CardInstance drawnCard = cardInstances[0];

        cardInstances.RemoveAt(0);

        return drawnCard;
    }

    //덱에 새로운 카드를 추가하는 메서드
    public void AddCard(CardInstance cardInstance)
    {
        if (cardInstance == null || cardInstance.Data == null)
        {
            Debug.Log("[Deck] : 카드 추가 실패 - 유효하지 않은 카드");
            return;
        }

        //이거 없애야 할 수도 있음. 기획 상 상점에서 카드를 구매할 수 있는데, 같은 Data를 가진 카드가 두 개라면 추가가 안 되지 않으려나.
        if (cardInstances.Contains(cardInstance))
        {
            Debug.Log($"[Deck] : 카드 추가 실패 - 이미 덱에 존재함. {cardInstance.Data.CardID}");
            return;
        }

        cardInstances.Add(cardInstance);
    }

    //덱에서 특정 카드 인스턴스를 영구히 제거하는 메서드
    public void RemoveCard(CardInstance cardInstance)
    {
        if (cardInstance == null)
        {
            Debug.Log("Deck : 카드 제거 실패 - 매개변수가 null");
            return;
        }

        if (!cardInstances.Contains(cardInstance))
        {
            Debug.Log("Deck : 카드 제거 실패 - 매개변수와 일치하는 카드 없음");
            return;
        }

        //덱에서 카드 제거
        cardInstances.Remove(cardInstance);

    }


    //덱을 셔플하는 메서드
    public void ShuffleDeck()
    {
        if(cardInstances.Count <= 1)
        {
            return;
        }

        for (int i = cardInstances.Count -1; i >0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            CardInstance temp = cardInstances[i];
            cardInstances[i] = cardInstances[randomIndex];
            cardInstances[randomIndex] = temp;
        }
    }   
}
