using System.Collections.Generic;
using UnityEngine;

//플레이어, 딜러의 패를 담당하는 클래스
//합 계산은 이곳에서 진행한다.
[System.Serializable]
public class Hand
{
    [SerializeField] private List<CardInstance> hands = new List<CardInstance>();
    [SerializeField] private int currentSum;

    //현재 패값을 다른 클래스에서 읽을 수 있도록 하는 프로퍼티
    public int CurrentSum => currentSum;
    
    //현재 패의 갯수를 반환하는 프로퍼티
    public int CardCount => hands.Count;

    //현재 패에 어떤 카드가 있는지를 조회할 수 있는 읽기 전용 프로퍼티
    public IReadOnlyList<CardInstance> Hands => hands;


    //결과 프로퍼티. 블랙잭은 초기 2장으로 21을 달성한 경우. 파이브카드찰리는 21이하에서 카드가 5장인 경우
    public bool IsBust => CurrentSum >21;
    public bool IsBlackjack => CardCount == 2 && CurrentSum == 21;
    public bool IsFiveCardCharlie => CardCount == 5 && CurrentSum <= 21;

    public void AddCardToHand(CardInstance cardInstance)
    {
        if(cardInstance != null && cardInstance.Data != null)
        {
            hands.Add(cardInstance);
            RefreshCalculation();
        }
    }

    public CardInstance ReturnCard()
    {
        if(hands.Count <= 0)
        {
            return null;
        }

        CardInstance cardInstance = hands[0];

        hands.RemoveAt(0);

        RefreshCalculation();

        return cardInstance;
    }

    //패에 존재하는 카드의 합을 확인하는 메서드
    public void RefreshCalculation()
    {
        int tempSum = 0;

        for(int i = 0; i < hands.Count; i++)
        {
            //딜러의 미공개 카드는 합산에 포함하지 않는다.
            if (!hands[i].isOpened)
                continue;


            tempSum = tempSum + hands[i].Data.GetBaseValue();

        }

        //A가 있을 때 숫자가 21을 넘었을 경우 검증
        if(tempSum > 21)
        {
            tempSum = CheckAce(tempSum);
        }

        currentSum = tempSum;
    }
    
    private int CheckAce(int tempSum)
    {
        //현재 패들을 모두 순회
        for (int i = 0; i < hands.Count; i++)
        {
            //데이터 상 Rank가 Ace라면
            if (hands[i].Data.Rank == Rank.Ace)
            {
                //합계에서 10을 뺀다.
                tempSum = tempSum - 10;

                //뺀 값이 21이하가 됐다면
                if (tempSum <= 21)
                {
                    //더 차감하지 않고 종료
                    break;
                }
            }
        }

        return tempSum;
    }      

    //카드를 공개상태로 돌리기만 하는 메서드
    //이 메서드를 호출하는 것은 DeckManager로 한정해야 할 것이다.
    public void RevealAllCard()
    {
        for (int i = 0; i < hands.Count;i++)
        {
            if (hands[i].isOpened == false)
            {
                hands[i].RevealCard();
            }
        }
    }
}
