using System.Collections;
using UnityEngine;

//플레이어 Stand 이후 딜러의 행동을 담당하는 클래스
public class DealerAI : MonoBehaviour
{
    [Header("오토히트 한계")]
    [SerializeField] private int autoHitLimit = 16;

    [Header("행동 딜레이")]
    [SerializeField] private float delay = 0.5f;
    private WaitForSeconds wait;


    //플레이어와 자신의 패 참조
    Hand dealerHand => BlackjackManager.Instance.DeckManager.DealerHand;
    Hand playerHand => BlackjackManager.Instance.DeckManager.PlayerHand;

    private void Awake()
    {
        wait = new WaitForSeconds(delay);
    }  

    //딜러의 행동을 시작하는 코루틴
    //기본적으로 CheckBothHand 코루틴을 시작하며, 필요에 따라 DealerHit 코루틴을 시작할 수 있게 한다.
    public IEnumerator DealerTurnCo(BlackjackState currentState)
    {

        Debug.Log("[DealerAI] : 행동을 시작합니다.");

        if (currentState != BlackjackState.DealerTurn)
        {
            yield break;
        }

        yield return StartCoroutine(CheckBothHandCo());


        Debug.Log($"[DealerAI] : 행동을 종료합니다. 현재 패 : {dealerHand.CurrentSum}");
    }

    private IEnumerator CheckBothHandCo()
    {
        if (dealerHand.CardCount <= 0)
        {
            Debug.Log("[DealerAI] : 딜러의 패가 없으므로 아무런 행동을 하지 않습니다.");
            yield break;
        }

        //플레이어의 패가 블랙잭인 경우 : 자신의 공개 패에 따라 행동이 달라짐
        if (playerHand.IsBlackjack)
        {

            //자신의 공개 패(일단 인덱스 0이라고 하긴했는데?)가 10 또는 11이라면 카드만 공개하고 계산을 수정한다.
            if (dealerHand.Hands[0].Data.GetBaseValue() == 10 || dealerHand.Hands[0].Data.GetBaseValue() == 11)
            {
                Debug.Log("[DealerAI] : 플레이어의 패가 블랙잭이고, 딜러의 공개 카드가 10 또는 11입니다.");
                BlackjackManager.Instance.DeckManager.ProcessCardReveal(dealerHand);

                yield return wait;

                Debug.Log($"[DealerAI] : 가려진 카드{dealerHand.Hands[1].Data.CardID}를 공개합니다. 합 :{dealerHand.CurrentSum}");
                
            }

            //플레이어는 블랙잭이나 딜러의 공개 카드가 A 또는 10이 아닐 경우에는 카드 공개 없이 행동을 종료한다.
            else
            {
                Debug.Log("[DealerAI] : 플레이어의 패는 블랙잭이지만 딜러는 블랙잭을 만들 수 없는 경우입니다.");
                
            }

            yield break;
        }

        //플레이어가 버스트했을 경우에는 카드 공개도 하지 않고, 계산도 수정하지 않는다.
        if (playerHand.IsBust)
        {
            Debug.Log("[DealerAI] : 플레이어가 버스트했으므로 추가 행동을 하지 않습니다.");
            yield break;
        }

        //플레이어가 버스트도 블랙잭도 아닌 경우에는 카드를 공개하고 계산을 수정한 후, 추가로 히트할지 말지 결정해야 한다.
        Debug.Log("[DealerAI] : 플레이어가 버스트도 블랙잭도 아니므로 카드를 공개하고 추가 행동을 개시합니다.");
        BlackjackManager.Instance.DeckManager.ProcessCardReveal(dealerHand);

        yield return wait;

        Debug.Log($"[DealerAI] : 가려진 카드{dealerHand.Hands[1].Data.CardID}를 공개합니다. 합 :{dealerHand.CurrentSum}");

        yield return StartCoroutine(DealerHitCo());
    }

    private IEnumerator DealerHitCo()
    {
        while (true)
        {
            //자신의 패가 21이상이거나 파이브카드찰리를 달성한 상황이라면 뽑지 않고 break한다.
            if (dealerHand.CurrentSum >= 21 || dealerHand.IsFiveCardCharlie)
                break;

            //21미만이면서 플레이어의 패보다 자신의 패가 낮거나 같을 때에는 무조건 히트한다.
            if (dealerHand.CurrentSum <= playerHand.CurrentSum)
            {
                if (BlackjackManager.Instance.DeckManager.Hit(dealerHand) == null)
                    break;

                yield return wait;

                continue;
            }

            // 17 이상이면 Stand
            break;

        }
    }

    #region(코루틴화 이전 메서드)
    //public void DealerTurn(BlackjackState currentState)
    //{
    //    if(currentState != BlackjackState.DealerTurn)
    //    {
    //        return;
    //    }

    //    Debug.Log("[DealerAI] : 행동을 시작합니다.");

    //    CheckBothHand();
    //}

    //가려져있던 카드를 공개로 전환하고 숫자 갱신
    //플레이어의 패를 확인하고 자신의 패를 확인한다.
    //private void CheckBothHand()
    //{
    //    if(dealerHand.CardCount <= 0)
    //    {
    //        Debug.Log("[DealerAI] : 딜러의 패가 없으므로 아무런 행동을 하지 않습니다.");
    //        return;
    //    }



    //    //플레이어의 패가 블랙잭인 경우 : 자신의 공개 패에 따라 행동이 달라짐
    //    if (playerHand.IsBlackjack)
    //    {

    //        //자신의 공개 패(일단 인덱스 0이라고 하긴했는데?)가 10 또는 11이라면 카드만 공개하고 계산을 수정한다.
    //        if (dealerHand.Hands[0].Data.GetBaseValue() == 10 || dealerHand.Hands[0].Data.GetBaseValue() == 11)
    //        {
    //            Debug.Log("[DealerAI] : 플레이어의 패가 블랙잭이고, 딜러의 공개 카드가 10 또는 11입니다.");
    //            BlackjackManager.Instance.DeckManager.ProcessCardReveal(dealerHand);

    //            Debug.Log($"[DealerAI] : 가려진 카드{dealerHand.Hands[1].Data.CardID}를 공개합니다. 합 :{dealerHand.CurrentSum}");
    //            return;
    //        }

    //        //플레이어는 블랙잭이나 딜러의 공개 카드가 A 또는 10이 아닐 경우에는 카드 공개 없이 행동을 종료한다.
    //        else
    //        {
    //            Debug.Log("[DealerAI] : 플레이어의 패는 블랙잭이지만 딜러는 블랙잭을 만들 수 없는 경우입니다.");
    //            return;
    //        }       
    //    }


    //    //플레이어가 버스트했을 경우에는 카드 공개도 하지 않고, 계산도 수정하지 않는다.
    //    if(playerHand.IsBust)
    //    {
    //        Debug.Log("[DealerAI] : 플레이어가 버스트했으므로 추가 행동을 하지 않습니다.");
    //        return;
    //    }


    //    //플레이어가 버스트도 블랙잭도 아닌 경우에는 카드를 공개하고 계산을 수정한 후, 행동을 개시한다.
    //    Debug.Log("[DealerAI] : 플레이어가 버스트도 블랙잭도 아니므로 카드를 공개하고 추가 행동을 개시합니다.");
    //    BlackjackManager.Instance.DeckManager.ProcessCardReveal(dealerHand);
    //    Debug.Log($"[DealerAI] : 가려진 카드{dealerHand.Hands[1].Data.CardID}를 공개합니다. 합 :{dealerHand.CurrentSum}");

    //    DealerAct();

    //}

    //16 이상이 될 때까지, 그리고 플레이어보다 높거나 21이거나 버스트할 때까지 드로우
    //    private void DealerAct()
    //    {

    //        while(true)
    //        {
    //            #region(옛날 판정)
    //            ////딜러가 버스트했거나 블랙잭이면 멈춘다.
    //            ////TODO : 두 경우에 따라 승리값이 달라져야 함
    //            //if(dealerHand.CurrentSum > 21 || dealerHand.CurrentSum == 21)
    //            //{
    //            //    break;
    //            //}

    //            //// 16 이하라면 반드시 Hit
    //            //if (dealerHand.CurrentSum <= autoHitLimit)
    //            //{
    //            //    BlackjackManager.Instance.DeckManager.Hit(dealerHand);
    //            //    continue;
    //            //}

    //            ////딜러의 패가 플레이어의 패보다 높거나, 플레이어가 버스트했다면 멈춘다.
    //            //if (dealerHand.CurrentSum > playerHand.CurrentSum || playerHand.IsBust)
    //            //{
    //            //    break;
    //            //}


    //            //// 플레이어보다 낮거나 같다면 추가 Hit
    //            //BlackjackManager.Instance.DeckManager.Hit(dealerHand);
    //#endregion(옛날판정)

    //            // 딜러가 버스트했거나 21에 도달하면 종료
    //            if (dealerHand.CurrentSum >= 21)
    //                break;

    //            // 16 이하라면 Hit
    //            if (dealerHand.CurrentSum <= autoHitLimit)
    //            {
    //                if (BlackjackManager.Instance.DeckManager.Hit(dealerHand) == null)
    //                    break;

    //                continue;
    //            }

    //            // 17 이상이면 Stand
    //            break;

    //        }

    //        Debug.Log($"[DealerAI] : 행동을 종료합니다. 현재 패 :{dealerHand.CurrentSum}");
    //    }
    #endregion

}
