using System.Collections.Generic;
using UnityEngine;




public class UIBlackjackManager : MonoBehaviour
{
    [Header("카드 프리팹 원본")]
    [SerializeField] private CardVisualizer cardVisualizer;

    [Header("덱, 패 위치")]
    [SerializeField] private RectTransform deckPos;
    [SerializeField] private RectTransform playerHandPos;
    [SerializeField] private RectTransform dealerHandPos;

    [Header("플레이어의 패 리스트")]
    [SerializeField] private List<GameObject> playerHandList;

    [Header("딜러의 패 리스트")]
    [SerializeField] private List<GameObject> dealerHandList;

    [Header("블랙잭 관련 버튼들")]
    [SerializeField] private RectTransform startButton;
    [SerializeField] private RectTransform hitButton;
    [SerializeField] private RectTransform standButton;
    [SerializeField] private RectTransform toBlackjackButton;
    [SerializeField] private RectTransform bet10Button;
    [SerializeField] private RectTransform bet100Button;


    //시퀀스 캐싱
    private void Awake()
    {
        
    }


    //이벤트 구독
    private void Start()
    {
        if (BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.DeckManager.OnHandChanged += CreateCard;
            BlackjackManager.Instance.BlackjackStateChanged += ClearField;
            BlackjackManager.Instance.DeckManager.OnHandRevealed += OpenCard;
            BlackjackManager.Instance.BlackjackStateChanged += ToggleButtonsOnState;

            //이벤트 구독 시점이 늦을 수 있으므로 강제실행
            ToggleButtonsOnState(BlackjackState.None);
        }
        else
        {
            Debug.Log("[UIBlackjackManager] : BlackjackManager의 인스턴스를 찾을 수 없습니다.");
            enabled = false;
        }        
    }

    private void OnDestroy()
    {
        if(BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.DeckManager.OnHandChanged -= CreateCard;
            BlackjackManager.Instance.BlackjackStateChanged -= ClearField;
            BlackjackManager.Instance.DeckManager.OnHandRevealed -= OpenCard;
            BlackjackManager.Instance.BlackjackStateChanged -= ToggleButtonsOnState;
        } 
    }

    public void OnClickedStartBlackjackButton()
    {
        BlackjackManager.Instance.StartBlackjack();
    }

    public void OnClickedHitButton()
    {
        BlackjackManager.Instance.PlayerHit();
    }

    public void OnClickedStandButton()
    {
        BlackjackManager.Instance.PlayerStand();
    }

    public void OnClickedBettingButton(int bettingGold)
    {
        BlackjackManager.Instance.Betting(bettingGold);
    }

    public void OnClickedToBlackjackButton()
    {
        BlackjackManager.Instance.StartBet();
    }



    //이벤트를 통해, BlackjackManager의 상태에 따라 필요한 버튼만 켜두게 하는 메서드
    private void ToggleButtonsOnState(BlackjackState state)
    {
        SetAllButtons(false);


        switch (state)
        {
            case BlackjackState.None:
                toBlackjackButton.gameObject.SetActive(true);
                break;
            case BlackjackState.Bet:
                bet10Button.gameObject.SetActive(true);
                bet100Button.gameObject.SetActive(true);
                startButton.gameObject.SetActive(true);
                break;
            case BlackjackState.Preparation:
                break;
            case BlackjackState.PlayerTurn:
                hitButton.gameObject.SetActive(true);
                standButton.gameObject.SetActive(true);
                break;
            case BlackjackState.DealerTurn:
                break;
            case BlackjackState.Showdown:
                break;
            case BlackjackState.Result:
                break;
            default:
                break;
        }
    }


    //모든 버튼들을 켜고 끌 메서드
    private void SetAllButtons(bool toggle)
    {
        startButton.gameObject.SetActive(toggle);
        hitButton.gameObject.SetActive(toggle);
        standButton.gameObject.SetActive(toggle);
        toBlackjackButton.gameObject.SetActive(toggle);
        bet10Button.gameObject.SetActive(toggle);
        bet100Button.gameObject.SetActive(toggle);
    }






    //DeckManager의 이벤트를 구독하여, 발행됐을 때 카드를 만들고 해당 위치로 이동시킬? 메서드
    private void CreateCard(Hand hand, CardInstance cardInstance)
    {
        Debug.Log("[UIBlackjackManager] : 카드 프리팹 생성을 시도합니다.");

        if (deckPos == null || playerHandPos == null || dealerHandPos == null)
        {
            Debug.Log("[UIBlackjackManager] : 카드 프리팹 생성 및 이동을 위한 위치가 비어있습니다");
            return;
        }

        CardVisualizer copiedPrefab = Instantiate(cardVisualizer, deckPos.anchoredPosition, Quaternion.identity);
        copiedPrefab.Initialize(cardInstance);

        Debug.Log("[UIBlackjackManager] : 생성 및 초기화를 완료했습니다.");

        if (hand == BlackjackManager.Instance.DeckManager.PlayerHand)
        {
            //이동 메서드
            playerHandList.Add(copiedPrefab.gameObject);
            copiedPrefab.transform.SetParent(playerHandPos.transform, false);
            MoveCardToHand(playerHandPos, copiedPrefab, playerHandList);


            
        }
        else if(hand == BlackjackManager.Instance.DeckManager.DealerHand)
        {
            //이동 메서드
            dealerHandList.Add(copiedPrefab.gameObject);
            copiedPrefab.transform.SetParent(dealerHandPos.transform, false);
            MoveCardToHand(dealerHandPos, copiedPrefab, dealerHandList);

            
        }
        else
        {
            Debug.Log($"[UIDeckManager] : 올바르지 않은 hand로 카드를 추가 시도했습니다.");
            Destroy(copiedPrefab);
            return;
        }
    }

    //카드를 지정한 부모에게 이동시키는 메서드
    //현 시점에서는 RectTransform을 매개변수로 받을 필요까진 없다. 왜냐하면 이미 부모로 설정해두기 때문이다.
    private void MoveCardToHand(RectTransform handRect, CardVisualizer card, List<GameObject> targetHandList)
    {
        RectTransform cardRect;

        if(!card.TryGetComponent<RectTransform>(out cardRect))
        {
            return;
        }

        cardRect.anchoredPosition = new Vector2((targetHandList.Count-2) * 150, 0);

    }

    //덱매니저의 카드 공개 이벤트를 수신할 메서드
    private void OpenCard(Hand hand, CardInstance card)
    {
        List<GameObject> targetHand;

        if(hand == BlackjackManager.Instance.DeckManager.DealerHand)
        {
            targetHand = dealerHandList;
        }
        else if (hand == BlackjackManager.Instance.DeckManager.PlayerHand)
        {
            targetHand = playerHandList;
        }
        else
        {
            Debug.Log("[UIBlackjackManager] : 잘못된 Hand 클래스를 전달받았습니다.");
            return;
        }

        for (int i = 0; i < targetHand.Count; i++)
        {
            CardVisualizer visualizer = targetHand[i].GetComponent<CardVisualizer>();
            
            if(visualizer != null && visualizer.CardInstance != null)
            {
                visualizer.RefreshCardText();
            }
        }
    }


    private void ClearField(BlackjackState state)
    {
        if (state == BlackjackState.None)
        { 
            for (int i = 0; i < playerHandList.Count; i++)
            {
                Destroy(playerHandList[i]);
            }

            playerHandList.Clear();

            for (int i = 0; i < dealerHandList.Count; i++)
            {
                Destroy(dealerHandList[i]);
            }

            dealerHandList.Clear();

        }
    }

    


}
