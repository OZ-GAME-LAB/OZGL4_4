using UnityEngine;

//플레이어 Stand 이후 딜러의 행동을 담당하는 클래스
public class DealerAI : MonoBehaviour
{
    [Header("오토히트 한계")]
    [SerializeField] private int autoHitLimit = 16;


    public void DealerTurn(BlackjackState currentState)
    {
        if(currentState != BlackjackState.DealerTurn)
        {
            return;
        }

        Debug.Log("[DealerAI] : 행동을 시작합니다.");

        CheckHand();

        DealerAct();
    }

    //가려져있던 카드를 공개로 전환하고 숫자 갱신
    private void CheckHand()
    {
        BlackjackManager.Instance.DeckManager.DealerHand.RevealAllCard();

        BlackjackManager.Instance.DeckManager.DealerHand.RefreshCalculation();
        Debug.Log($"[DealerAI] : 가려진 카드를 공개합니다. 합 :{BlackjackManager.Instance.DeckManager.DealerHand.CurrentSum}");
    }

    //16 이상이 될 때까지, 그리고 플레이어보다 높거나 블랙잭이거나 버스트할 때까지 드로우
    private void DealerAct()
    {
        //플레이어와 자신의 패의 참조를 복사
        Hand dealerHand = BlackjackManager.Instance.DeckManager.DealerHand;
        Hand playerHand = BlackjackManager.Instance.DeckManager.PlayerHand;

        while(true)
        {
            #region(옛날 판정)
            ////딜러가 버스트했거나 블랙잭이면 멈춘다.
            ////TODO : 두 경우에 따라 승리값이 달라져야 함
            //if(dealerHand.CurrentSum > 21 || dealerHand.CurrentSum == 21)
            //{
            //    break;
            //}

            //// 16 이하라면 반드시 Hit
            //if (dealerHand.CurrentSum <= autoHitLimit)
            //{
            //    BlackjackManager.Instance.DeckManager.Hit(dealerHand);
            //    continue;
            //}

            ////딜러의 패가 플레이어의 패보다 높거나, 플레이어가 버스트했다면 멈춘다.
            //if (dealerHand.CurrentSum > playerHand.CurrentSum || playerHand.IsBust)
            //{
            //    break;
            //}


            //// 플레이어보다 낮거나 같다면 추가 Hit
            //BlackjackManager.Instance.DeckManager.Hit(dealerHand);
#endregion(옛날판정)

            // 딜러가 버스트했거나 21에 도달하면 종료
            if (dealerHand.CurrentSum >= 21)
                break;

            // 16 이하라면 Hit
            if (dealerHand.CurrentSum <= autoHitLimit)
            {
                if (BlackjackManager.Instance.DeckManager.Hit(dealerHand) == null)
                    break;

                continue;
            }

            // 17 이상이면 Stand
            break;

        }

        Debug.Log($"[DealerAI] : 행동을 종료합니다. 현재 패 :{dealerHand.CurrentSum}");
    }

}
