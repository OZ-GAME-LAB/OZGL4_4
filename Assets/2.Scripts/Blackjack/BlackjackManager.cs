using System;
using System.Collections;
using UnityEngine;

//블랙잭 시작, 드로우, 승패판정을 담당하는 매니저
//전역에서 접근 가능하게 설계됨
//추후 GameManager 클래스를 경유하여 전역으로 접근하게 될 때는 해제할 것

//TODO : PlayerHit, InitialHit, DealerAI의 DealerAct 메서드를 코루틴 기반으로 변환.


public enum BlackjackResult { None, PlayerWin, DealerWin, Draw, PSpecialWin, DSpecialWin}
public enum BlackjackState { None, Preparation, PlayerTurn, DealerTurn, Showdown, Result }

public class BlackjackManager : MonoBehaviour
{
    public static BlackjackManager Instance { get; private set; }

    [Header("딜러 AI")]
    [SerializeField] private DealerAI dealerAI;

    [SerializeField] private DeckManager deckManager;

    [Header("현재 블랙잭 상태")]
    [SerializeField] private BlackjackState currentState = BlackjackState.None;

    [Header("이번 블랙잭 결과")]
    [SerializeField] private BlackjackResult currentResult = BlackjackResult.None;

    [Header("이번 판 배팅 금액")]
    [SerializeField] private int bettingGold;


    [Header("게임 매니저")]
    [SerializeField] private GameManager gameManager;

    [Header("카드 지급 주기")]
    [SerializeField] private float hitTime = 0.5f;
    [SerializeField] private WaitForSeconds wait;


    private bool isHit;

    public event Action<BlackjackState> BlackjackStateChanged;

    //추후에 배팅 기능이 들어갈 때, int형 매개변수도 같이 건네야 할 것
    public event Action<BlackjackResult> BlackjackResultEvent;

    public event Action<int> BettingChanged;
    public BlackjackState CurrentState => currentState;
    public BlackjackResult CurrentResult => currentResult;   
    public DeckManager DeckManager => deckManager;
    public int BettingGold => bettingGold;

    private void Awake()
    {
        Instance = this;

        wait = new WaitForSeconds(hitTime);
    }


    //public void StartBet()
    //{
    //    if(currentState != BlackjackState.None)
    //    {
    //        Debug.Log("[BlackjackManager] : 블랙잭 베팅을 시작할 수 없는 상황입니다.");
    //        return;
    //    }


    //    ChangeState(BlackjackState.Bet);
    //}


    //베팅 단계에서 블랙잭 진행을 하지 않고 None상태로 되돌아가게 할 메서드
    //public void CancelBlackjack()
    //{
    //    if(CurrentState != BlackjackState.Bet)
    //    {
    //        Debug.Log("[BlackjackManager] : 블랙잭 포기를 할 수 있는 단계가 아닙니다.");
    //        return;
    //    }

    //    Debug.Log("[BlackjackManager] : 블랙잭을 포기합니다.");

    //    if (bettingGold > 0)
    //    {
    //        if(gameManager != null && gameManager.State != null)
    //        {
    //            gameManager.State.TryGrantGold(bettingGold);
    //            Debug.Log($"[BlackjackManager] : 베팅한 금액 {bettingGold}를 돌려받습니다. 현재 소지금 {gameManager.State.Gold}");
    //        }
    //        bettingGold = 0;
    //    }

    //    ChangeState(BlackjackState.None);
    //}

    public void StartBlackjack()
    {
        //이 조건문 어떻게 바꿔야 할지? 그냥 currentState != BlackjackState.None 하면 될 듯?
        if (currentState != BlackjackState.None)
        {
            Debug.Log("[BlackjackManager] : 현재 블랙잭이 진행중입니다.");
            return;
        }


        //TODO : 칩 보유 수량 검증
        //if(Player.chip <= 0)
        //{
        //    Debug.Log("플레이어의 칩이 부족하여 실행 불가");
        //    return;
        //}

        //ChangeState(BlackjackState.None);

        ////None으로 이벤트 발행하여 정리
        //ChangeResult(BlackjackResult.None);

        ChangeState(BlackjackState.Preparation);

        ReturnAllCard();
        deckManager.ShuffleDeck();

        if (!CanInitialHit())
        {
            ChangeState(BlackjackState.None);
            return;
        }

        //여기 쯤에서 스타트코루틴하는 게?
        StartCoroutine(StartBlackjackCo());


        //ChangeState(BlackjackState.PlayerTurn);

        //CheckInitialBlackjack();

        //Debug.Log($"현재 플레이어의 패 : {deckManager.PlayerHand.CurrentSum}");
        //Debug.Log($"현재 딜러의 패 : {deckManager.DealerHand.CurrentSum}");
    }

    private IEnumerator StartBlackjackCo()
    {        
        yield return wait;
        deckManager.Hit(deckManager.PlayerHand);
        yield return wait;
        deckManager.Hit(deckManager.DealerHand);
        yield return wait;
        deckManager.Hit(deckManager.PlayerHand);
        yield return wait;
        deckManager.Hit(deckManager.DealerHand, false);
        yield return wait;
        ChangeState(BlackjackState.PlayerTurn);

        CheckInitialBlackjack();

        Debug.Log($"현재 플레이어의 패 : {deckManager.PlayerHand.CurrentSum}");
        Debug.Log($"현재 딜러의 패 : {deckManager.DealerHand.CurrentSum}");
    }

    public void PlayerHit()
    {
        if (currentState != BlackjackState.PlayerTurn)
        {
            Debug.Log("[BlackjackManager] : 카드를 뽑을 수 있는 상태가 아닙니다.");
            return;
        }

        if (isHit == true)
        {
            Debug.Log("[BlackjackManager] : 현재 카드를 뽑고 있는 상황입니다.");
            return;
        }


        StartCoroutine(PlayerHitCo());

        //CardInstance drawnCard = deckManager.Hit(deckManager.PlayerHand);


        //if (drawnCard == null)
        //{
        //    Debug.Log("[BlackjackManager] : 카드 지급 실패");
        //    return;
        //}


        ////히트했을 때 21이상이라면 자동으로 Stand.
        //if (deckManager.PlayerHand.CurrentSum >= 21)
        //{
        //    PlayerStand();

        //}
    }

    private IEnumerator PlayerHitCo()
    {
        isHit = true;

        yield return wait;

        CardInstance drawnCard = deckManager.Hit(deckManager.PlayerHand);

        if (drawnCard == null)
        {
            Debug.Log("[BlackjackManager] : 카드 지급 실패");
            isHit = false;
            yield break;
        }

        yield return wait;

        //히트했을 때 21이상 또는 파이브 카드 찰리라면 자동으로 Stand.
        if (deckManager.PlayerHand.CurrentSum >= 21 || deckManager.PlayerHand.IsFiveCardCharlie)
        {
            isHit = false;
            PlayerStand();
        }

        isHit = false;
    }

    //스탠드가 진행되면, 딜러의 턴이 시작되고 딜러의 턴이 종료되면 쇼다운 상태로 변경되어야 한다.
    public void PlayerStand()
    {
        if (currentState != BlackjackState.PlayerTurn)
        {
            Debug.Log("[BlackjackManager] : 스탠드할 수 있는 상태가 아닙니다.");
            return;
        }

        if (isHit == true)
        {
            Debug.Log("[BlackjackManager] : 아직 히트중입니다.");
            return;
        }

        ChangeState(BlackjackState.DealerTurn);
        StartCoroutine(PlayerStandCo());

        #region(코루틴 적용 이전)
        //if (dealerAI != null)
        //{

        //    dealerAI.DealerTurn(currentState);

        //}

        //ChangeState(BlackjackState.Showdown);

        //JudgeWinner();
        #endregion

    }

    private IEnumerator PlayerStandCo()
    {
        if(dealerAI != null)
        {
            //딜러의 public 코루틴을 실행하고, 그것이 끝날 때까지 기다린다.
            yield return StartCoroutine(dealerAI.DealerTurnCo(currentState));
        }

        ChangeState(BlackjackState.Showdown);
        yield return wait;

        JudgeWinner();
    }

    public void Betting(int bettingGold)
    {
        if(gameManager == null || gameManager.State == null)
        {
            Debug.Log("[BlackjackManager] : 게임매니저 참조가 null이거나 RunState 객체가 없습니다.");
            return;
        }

        if(currentState != BlackjackState.None)
        {
            Debug.Log("[BlackjackManager] : 배팅은 시작 전에만 할 수 있습니다");
            return;
        }
        
        //1. 플레이어 재화 매니저를 호출하여 재화를 일정 부분 차감한다. 차감에 실패하면 return한다.
        if(!gameManager.TrySpendGold(bettingGold))
        {
            Debug.Log("[BlackjackManager] : 재화가 부족하여 배팅이 불가합니다.");
            return;
        }


        //2. 차감한 금액만큼 더한다.
        this.bettingGold = this.bettingGold + bettingGold;
        Debug.Log($"[BlackjackManager] : 배팅성공, 현재 소지금 :{gameManager.State.Gold}");
        BettingChanged?.Invoke(this.bettingGold);

    
    }


    //베팅해둔 금액을 낮출 메서드
    public void DecreaseBetting(int bettingGold)
    {
        if (bettingGold <= 0)
        {
            Debug.Log("[BlackjackManager] : 감소할 금액은 양수여야 합니다.");
            return;
        }

        if (gameManager == null || gameManager.State == null)
        {
            Debug.Log("[BlackjackManager] : 게임매니저 참조가 null이거나 RunState 객체가 없습니다.");
            return;
        }

        //현재 해둔 배팅 금액보다 더 큰 값으로 감소하려고 시도하면
        if (this.bettingGold < bettingGold)
        {
            Debug.Log("[BlackjackManager] : 현재 베팅한 금액 이하로 내릴 수 없습니다.");
            return;
        }

        if (currentState != BlackjackState.None)
        {
            Debug.Log("[BlackjackManager] : 배팅은 시작 전에만 할 수 있습니다");
            return;
        }

        if (!gameManager.State.TryGrantGold(bettingGold))
        {
            Debug.Log("[BlackjackManager] : 재화 반환에 실패했습니다.");
            return;
        }

        this.bettingGold -= bettingGold;
        Debug.Log($"[BlackjackManager] : 반환성공, 현재 소지금 :{gameManager.State.Gold}");
        BettingChanged?.Invoke(this.bettingGold);

    }

    //딜러의 행동이 완료된 뒤 실행되며, 플레이어의 패와 딜러의 패를 비교해서 승자를 가리는 메서드
    private void JudgeWinner()
    {
        Hand playerHand = deckManager.PlayerHand;
        Hand dealerHand = deckManager.DealerHand;

        BlackjackResult result;

        if (playerHand.IsBust)
        {
            result = BlackjackResult.DealerWin;
        }
        else if (dealerHand.IsBust)
        {
            result = BlackjackResult.PlayerWin;
        }
        else if (playerHand.IsBlackjack || playerHand.IsFiveCardCharlie)
        {
            if (dealerHand.IsBlackjack)
            {
                result = BlackjackResult.Draw;
            }
            else
            {
                result = BlackjackResult.PSpecialWin;
            }
        }
        else if (dealerHand.IsBlackjack || dealerHand.IsFiveCardCharlie)
        {
            result = BlackjackResult.DSpecialWin;
        }
        else if (playerHand.CurrentSum > dealerHand.CurrentSum)
        {
            result = BlackjackResult.PlayerWin;
        }
        else if (playerHand.CurrentSum < dealerHand.CurrentSum)
        {
            result = BlackjackResult.DealerWin;
        }
        else
        {
            result = BlackjackResult.Draw;
        }

        #region(승패판정(old))
        //// 1. 양쪽 모두 버스트
        //if (playerHand.IsBust && dealerHand.IsBust)
        //{
        //    result = BlackjackResult.Draw;
        //}
        //// 2. 플레이어만 버스트
        //else if (playerHand.IsBust)
        //{
        //    result = BlackjackResult.DealerWin;
        //}
        //// 3. 딜러만 버스트
        //else if (dealerHand.IsBust)
        //{
        //    result = BlackjackResult.PlayerWin;
        //}
        //// 4. 양쪽 모두 블랙잭
        //else if (playerHand.IsBlackjack && dealerHand.IsBlackjack)
        //{
        //    result = BlackjackResult.Draw;
        //}
        //// 5. 플레이어만 블랙잭
        //else if (playerHand.IsBlackjack)
        //{
        //    result = BlackjackResult.PlayerWin;
        //}
        //// 6. 딜러만 블랙잭
        //else if (dealerHand.IsBlackjack)
        //{
        //    result = BlackjackResult.DealerWin;
        //}
        //// 7. 일반 합계 비교
        //else if (playerHand.CurrentSum > dealerHand.CurrentSum)
        //{
        //    result = BlackjackResult.PlayerWin;
        //}
        //else if (playerHand.CurrentSum < dealerHand.CurrentSum)
        //{
        //    result = BlackjackResult.DealerWin;
        //}
        //else
        //{
        //    result = BlackjackResult.Draw;
        //}
        #endregion


        FinishGame(result);
    }

    //블랙잭 결과를 처리한다.
    //배팅 골드 지급은 이 메서드가 호출한다.
    //switch문을 빠져나간 이후에 bettingGold가 정리되어야 한다.
    private void FinishGame(BlackjackResult result)
    {
        int reward;

        switch (result)
        {
            case BlackjackResult.PlayerWin:
                Debug.Log("플레이어 일반 승리");
                reward = bettingGold * 2;
                break;
            case BlackjackResult.DealerWin:
                Debug.Log("딜러 일반 승리");
                reward = 0;
                break;
            case BlackjackResult.Draw:
                Debug.Log("무승부");
                reward = bettingGold;
                break;
            case BlackjackResult.PSpecialWin:
                Debug.Log("플레이어 특수 승리");
                reward = bettingGold * 2;
                break;
            case BlackjackResult.DSpecialWin:
                Debug.Log("딜러 특수 승리");
                reward = 0;
                break;                
            default:
                reward = bettingGold;
                break;
        }

        //결과에 따른 골드 지급
        if(gameManager != null && gameManager.State != null )
        {
            gameManager.State.TryGrantGold(reward, Math.Min(bettingGold, reward));
            Debug.Log($"[BlackjackManager] : 1회 종료. 현재 소지금 :{gameManager.State.Gold}");
        }

                              


        ChangeResult(result);
        //ReturnAllCard();
        ChangeState(BlackjackState.Result);
    }

    //모든 카드를 덱으로 되돌리고, 덱을 1회 셔플하며, 상태를 None으로 바꿔 정리함
    public void ConfirmResult()
    {
        isHit = false;
        ReturnAllCard();
        deckManager.ShuffleDeck();
        bettingGold = 0;
        ChangeResult(BlackjackResult.None);
        ChangeState(BlackjackState.None);
        BettingChanged?.Invoke(bettingGold);

    }


    //TODO : 덱에 카드가 부족할 경우 어떻게 처리할 것인지?
    //최소 10장 이상은 카드를 남길 수 있도록?
    //딜러에게 추가되는 패 중 하나는 false로 하여, 가려진 상태로 추가된다.
    private bool CanInitialHit()
    {
        if (deckManager == null || deckManager.Deck == null || deckManager.Deck.CardCount < 4)
        {
            Debug.Log("[BlackjackManager] : 카드가 부족하거나, 덱이 올바르게 설정되지 않아 시작할 수 없습니다.");
            return false;
        }

        return true;

    }

    
    //양쪽 패의 카드를 전부 덱으로 반환함.
    //블랙잭을 시작할 때, 종료할 때 모두 호출하여 반환처리되지 않는 카드가 없도록 할 것
    //순차적으로 반환하는 효과를 주기 위해서는 코루틴 사용을 고려한다.
    private void ReturnAllCard()
    {
        int cardNumber = 0;

        while(deckManager.PlayerHand.CardCount >0)
        {
            deckManager.ReturnCardToDeck(deckManager.PlayerHand);
            cardNumber++;
        }

        while(deckManager.DealerHand.CardCount >0)
        {
            deckManager.ReturnCardToDeck(deckManager.DealerHand);
            cardNumber++;
        }


        if(cardNumber > 0)
        {
            Debug.Log($"[BlackjackManager] : 반환한 카드 수 {cardNumber}");
        }
    }


    //최초 히트된 패를 확인하여, 플레이어의 패가 블랙잭일 경우 바로 승리할 수 있도록
    private void CheckInitialBlackjack()
    {
        if (deckManager.PlayerHand.IsBlackjack)
        {
            //자동 스탠드
            PlayerStand();            
        }
        else
        {
            ChangeState(BlackjackState.PlayerTurn);
        }
    }

    //상태에 따른 이벤트를 발행하는 메서드
    private void ChangeState(BlackjackState nextState)
    {
        if (currentState == nextState) return;

        currentState = nextState;

        //이벤트 호출
        BlackjackStateChanged?.Invoke(currentState);

    }

    private void ChangeResult(BlackjackResult result)
    {
        if (currentResult == result) return;

        currentResult = result;

        BlackjackResultEvent?.Invoke(result);
    }


    #region(최종 빌드 시 지울 것)
    //테스트를 위한 RunState 초기화 메서드.
    //Blackjack 작업 씬에서만 이용하고, 최종 빌드에선 지우도록 한다.
    [ContextMenu("Text_CreateRunState")]
    private void Test_CreateRunState()
    {
        if(gameManager.State == null)
        {
            Debug.Log("[BlackjackManager] : 테스트용 RunState 객체를 생성합니다.");
            gameManager.TryStartRun(10, 2000);
        }
        else
        {
            Debug.Log("[BlackjackManager] : 이미 RunState 객체가 있습니다.");
            return;
        }
    }
    #endregion

}
