using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//원본 SO를 보유하며, 덱을 초기화한 다음, 관리하는 클래스
//원본 SO 리스트는 보다 상위의 클래스로 옮겨 관리하는 것을 고려한다.

//공통으로 사용하는 덱 클래스, 플레이어와 딜러의 패 클래스를 알고 있으며, 덱 클래스에서 카드를 뽑아와 핸드에 추가하는 기능까지 담당한다.

//[12/11] 딜러와 플레이어는 같은 덱을 공유하게끔 변경함
public class DeckManager : MonoBehaviour
{
    [Header("원본 카드 데이터")]
    [SerializeField] private List<CardDataSO> originalCards = new List<CardDataSO>();

    [Header("현재 덱")]
    [SerializeField] private DeckBase deck;

    [Header("딜러의 패")]
    [SerializeField] private Hand dealerHand;

    [Header("플레이어의 패")]
    [SerializeField] private Hand playerHand;
    private bool isInitialized;


    [Header("디버그용 카드 추가")]
    [SerializeField] private CardDataSO debugCard;
    [SerializeField] private bool debugCardOpened = true;


    //패와 카드 인스턴스로 발행하는 이벤트들

    //1. 패에 카드가 추가됐을 때 발행하는 이벤트
    public event Action<Hand, CardInstance> OnHandChanged;

    //2. 패에 카드가 공개됐을 때 발행하는 이벤트
    public event Action<Hand, CardInstance> OnHandRevealed;


    public DeckBase Deck => deck;
    public Hand DealerHand => dealerHand;
    public Hand PlayerHand => playerHand;
    


    private void Start()
    {
        InitializeDeck();        
    }


    //기본 카드 데이터로 신규 덱을 생성한다.
    //세이브 & 로드 기능이 구현될 경우, 다른 메서드를 통해 저장해뒀던 덱을 불러오고, 이 메서드는 실행되지 않게끔 관리한다.
    //예 ) 로드 메서드에서 덱을 복원하고, isInitialized = true;로 전환.
    public void InitializeDeck()
    {
        if (originalCards == null || originalCards.Count == 0)
        {
            Debug.Log("[DeckManager] : 덱 초기화 실패 - 원본 없음");
            return;
        }

        if (deck == null)
        {
            Debug.Log("[DeckManager] : 덱 초기화 실패 - Deck이 null");
            return;
        }

        //TODO : 이미 초기화된 경우 초기화하지 않도록 할 방법 고려
        if (isInitialized == true)
        {
            Debug.Log("[DeckManager] : 덱 초기화 실패 - 이미 초기화됨");
            return;
        }

        for (int i = 0; i <originalCards.Count; i++)
        {
            CardInstance cardInstance = new CardInstance(originalCards[i]);
            deck.AddCard(cardInstance);
        }

        isInitialized = true;
        Debug.Log("[DeckManager] : 덱 초기화 완료");
    }


    //덱에서 카드 한장을 뽑아 해당되는 패에 추가하는 메서드.
    //딜러와 플레이어 둘 다 공유할 수 있는 메서드로 쓰기 위해 매개변수를 받는다.
    //매개변수는 DeckManager의 프로퍼티이다.
    //BlackjackManager 등의 클래스에서 확인하기 위해 반환값을 갖는다.

    public CardInstance Hit(Hand hand, bool isOpened = true)
    {
        if (hand == null)
        {
            Debug.Log("[DeckManager] : 카드 히트 실패 - Hand가 null입니다.");
            return null;
        }

        //1. 카드 인스턴스를 덱에서 추출
        CardInstance drawnCard = deck.DrawCard();

        if (drawnCard == null)
        {
            return null;
        }

        drawnCard.isOpened = isOpened;

        //디버그용으로 누가 무엇을 뽑았는지 출력함.
        string handName = "";

        if (hand == playerHand)
            handName = "플레이어";
        else if (hand == dealerHand)
            handName = "딜러";
        else
            handName = "알 수 없는 대상";

        string cardName = isOpened ? drawnCard.Data.CardID : "?";

        Debug.Log($"[DeckManager] : {handName}가 {cardName}를 뽑았습니다.");



        //2. 매개변수에 해당하는 패에 추가
        hand.AddCardToHand(drawnCard);

        //3. 특정 패에 특정 카드가 추가되었다는 이벤트 발행
        OnHandChanged?.Invoke(hand, drawnCard);

        return drawnCard;
    }

    //Hand 클래스가 보유한 카드를 덱으로 돌림
    //패에서 카드를 반환할 때에는 어떤 카드를 반환했는지 BlackjackManager가 알 필요가 없으므로 반환값이 없다.
    public void ReturnCardToDeck(Hand hand)
    {
        if (hand == null)
        {
            Debug.Log("[DeckManager] : 카드 반환 실패 - Hand가 null입니다.");
            return;
        }

        CardInstance returningCard = hand.ReturnCard();

        if (returningCard == null)
        {
            return;
        }

        //딜러의 카드가 덱으로 돌아갈 때 공개 상태로 돌아갈 수 있도록
        returningCard.RevealCard();
        deck.AddCard(returningCard);
    }

    public void ShuffleDeck()
    {
        deck.ShuffleDeck();
    }

    //매개변수의 패를 공개하며, 각종 처리를 담당할 메서드.
    public void ProcessCardReveal(Hand hand)
    {
        if(hand == null)
        {
            return;
        }

        //이번에 새로 공개된 카드를 저장해둘 리스트
        List<CardInstance> newlyRevealed = new List<CardInstance>();

        //패를 순회하며 미공개카드가 있다면 리스트에 저장
        foreach(CardInstance card in hand.Hands)
        {
            if(!card.isOpened)
            {
                newlyRevealed.Add(card);
            }

        }

        //공개 후 계산 반영
        hand.RevealAllCard();
        hand.RefreshCalculation();

        //리스트를 순회하며 이벤트 발행.
        //만약 미공개카드를 여러 개 받을 수 있다고 가정하면 여기서 코루틴 처리를 한다. 매개변수로 newlyRevealed 넘겨주면 될 것 같음.
        foreach(CardInstance card in newlyRevealed)
        {
            OnHandRevealed?.Invoke(hand, card);
        }

    }





    #region(카드 관련디버그 메서드들)
    [ContextMenu("Debug/HandRefresh_Dealer")]
    private void RefreshCalculation_Dealer()
    {
        dealerHand.RefreshCalculation();
    }

    [ContextMenu("Debug/HandRefresh_Player")]
    private void RefreshCalculation_Player()
    {
        playerHand.RefreshCalculation();
    }

    [ContextMenu("Debug/AddCardToPlayer")]
    private void DebugAddCardToPlayer()
    {
        if (debugCard == null)
        {
            Debug.Log("[DeckManager] : 디버그 카드가 지정되지 않았습니다.");
            return;
        }

        CardInstance cardInstance = new CardInstance(debugCard, debugCardOpened);
        playerHand.AddCardToHand(cardInstance);

        Debug.Log($"[DeckManager] : 플레이어에게 디버그 카드 추가 - {debugCard.CardID}");
    }

    [ContextMenu("Debug/AddCardToDealer")]
    private void DebugAddCardToDealer()
    {
        if (debugCard == null)
        {
            Debug.Log("[DeckManager] : 디버그 카드가 지정되지 않았습니다.");
            return;
        }

        CardInstance cardInstance = new CardInstance(debugCard, debugCardOpened);
        dealerHand.AddCardToHand(cardInstance);

        Debug.Log($"[DeckManager] : 딜러에게 디버그 카드 추가 - {debugCard.CardID}");
    }
    #endregion

}
