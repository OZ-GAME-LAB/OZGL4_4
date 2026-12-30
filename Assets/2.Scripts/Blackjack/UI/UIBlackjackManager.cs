using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;


//TODO : 패널이 사라질 때도 연출이 필요할 수 있음.
//TODO : 버튼들을 RectTransform으로 등록하지 말고 ButtonEffector로 등록할 것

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

    [Header("블랙잭 관련 패널")] //각 패널의 Hide 메서드를 이용해서 꺼질 때 연출을 넣을 수 있도록
    [SerializeField] private BlackjackNonePanel nonePanel;
    [SerializeField] private BlackjackPlayerTurnPanel playerTurnPanel;    
    [SerializeField] private BlackjackResultPanel resultPanel;
    [SerializeField] private RectTransform playPanel;

    [Header("카드 원본 이미지")]
    [SerializeField] private List<Sprite> cardImages;

    [Header("파티클 출현 범위")]
    [SerializeField] private int particleX = 4;
    [SerializeField] private int particleY = 2;
    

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
            BlackjackManager.Instance.BlackjackStateChanged += TogglePanelsOnState;

            //이벤트 구독 시점이 늦을 수 있으므로 강제실행
            TogglePanelsOnState(BlackjackState.None);
        }
        else
        {
            Debug.Log("[UIBlackjackManager] : BlackjackManager의 인스턴스를 찾을 수 없습니다.");
            enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.DeckManager.OnHandChanged -= CreateCard;
            BlackjackManager.Instance.BlackjackStateChanged -= ClearField;
            BlackjackManager.Instance.DeckManager.OnHandRevealed -= OpenCard;
            BlackjackManager.Instance.BlackjackStateChanged -= TogglePanelsOnState;
        }
    }


    //이벤트를 통해, BlackjackManager의 상태에 따라 필요한 버튼만 켜두게 하는 메서드
    //현재 플레이 패널은 SetAllPanel이 아닌 여기에서만 제어되고 있음에 유의
    private void TogglePanelsOnState(BlackjackState state)
    {
        SetAllPanels(false);


        switch (state)
        {
            case BlackjackState.None:
                nonePanel.gameObject.SetActive(true);
                playPanel.gameObject.SetActive(false);
                break;  
            case BlackjackState.Preparation:
                playPanel.gameObject.SetActive(true);
                break;
            case BlackjackState.PlayerTurn:
                playerTurnPanel.gameObject.SetActive(true);
                break;
            case BlackjackState.DealerTurn:
                break;
            case BlackjackState.Showdown:
                break;
            case BlackjackState.Result:
                resultPanel.gameObject.SetActive(true);
                HandleParticlesOnResult();
                break;
            default:
                break;
        }
    }




    //모든 패널들을 켜두거나 끌 메서드
    public void SetAllPanels(bool toggle)
    {
        nonePanel.gameObject.SetActive(toggle);
        playerTurnPanel.gameObject.SetActive(toggle);
        resultPanel.gameObject.SetActive(toggle);

    }

    private void HandleParticlesOnResult()
    {
        BlackjackResult result = BlackjackManager.Instance.CurrentResult;

        if(ResultEffector.Instance == null)
        {
            Debug.Log("[UIBlackjackManager] : ResultEffector가 없습니다.");
            return;
        }


        if (result == BlackjackResult.PlayerWin || result == BlackjackResult.PSpecialWin)
        {
            for (int i = 0; i <= BlackjackManager.Instance.BettingGold; i += 5)
            {
                int rand1 = Random.Range(-particleX, particleX+1);
                int rand2 = Random.Range(-particleY, particleY+3);

                ResultEffector.Instance.PlayBlackjackWinParticle(new Vector3(rand1, rand2, 0));
            }
        }
        else if (result == BlackjackResult.DealerWin || result == BlackjackResult.DSpecialWin)
        {
            for (int i = 0; i <= BlackjackManager.Instance.BettingGold; i += 5)
            {
                int rand1 = Random.Range(-particleX, particleX+1);
                int rand2 = Random.Range(-particleY, particleY+3);

                ResultEffector.Instance.PlayBlackjackLoseParticle(new Vector3(rand1, rand2, 0));
            }
        }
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

        CardVisualizer copiedPrefab = Instantiate(cardVisualizer, deckPos);
        copiedPrefab.Initialize(cardInstance);
        RectTransform cardRect = copiedPrefab.GetComponent<RectTransform>();

        //덱 위치에서 생성하고 root로 부모를 이동하되 위치를 유지한다.
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.SetParent(deckPos.root, true);

        Debug.Log("[UIBlackjackManager] : 생성 및 초기화를 완료했습니다.");

        if (hand == BlackjackManager.Instance.DeckManager.PlayerHand)
        {
            //이동 메서드
            playerHandList.Add(copiedPrefab.gameObject);
            //copiedPrefab.transform.SetParent(playerHandPos.transform, false);
            //TeleportCardFromDeckToHand(playerHandPos, copiedPrefab, playerHandList);
            MoveCardToHand(playerHandPos, cardRect, playerHandList);


        }
        else if(hand == BlackjackManager.Instance.DeckManager.DealerHand)
        {
            //이동 메서드
            dealerHandList.Add(copiedPrefab.gameObject);
            //copiedPrefab.transform.SetParent(dealerHandPos.transform, false);
            //TeleportCardFromDeckToHand(dealerHandPos, copiedPrefab, dealerHandList);
            MoveCardToHand(dealerHandPos, cardRect, dealerHandList);



        }
        else
        {
            Debug.Log($"[UIDeckManager] : 올바르지 않은 hand로 카드를 추가 시도했습니다.");
            Destroy(copiedPrefab);
            return;
        }
    }

    //카드를 지정한 부모에게 텔레포트시키는 테스트용 메서드
    //현 시점에서는 RectTransform을 매개변수로 받을 필요까진 없다. 왜냐하면 이미 부모로 설정해두기 때문이다.
    private void TeleportCardFromDeckToHand(RectTransform handRect, CardVisualizer card, List<GameObject> targetHandList)
    {
        RectTransform cardRect;

        if(!card.TryGetComponent<RectTransform>(out cardRect))
        {
            return;
        }

        cardRect.anchoredPosition = new Vector2((targetHandList.Count-2) * 150, 0);

    }

    private void MoveCardToHand(RectTransform handRect, RectTransform cardRect, List<GameObject> targetHandList)
    {
        if(cardRect == null)
        {
            Debug.Log("[UIBlackjackManager] CardRect가 null이므로 이동이 불가합니다.");
            return;
        }

        //연출에 필요한 위치값을 계산한다.
        //배치해둔 딜러 패, 플레이어 패 오브젝트의 Pivot에 따라 위치가 달라질 수 있음에 유의한다.
        Vector2 targetPos = new Vector2((targetHandList.Count - 2) * 150, handRect.rect.height * (0.5f - handRect.pivot.y)
);

        //목표 좌표를 월드 좌표로 변환
        Vector3 targetWorldPos = handRect.TransformPoint(targetPos);

        Vector3 risePos = cardRect.position + new Vector3(0, 150, 0);

        Sequence seq = DOTween.Sequence();

        seq.Append(cardRect.DOMove(risePos, 0.2f)).SetEase(Ease.OutQuad);

        seq.Append(cardRect.DOMove(targetWorldPos, 0.35f)).SetEase(Ease.OutCubic);

        seq.OnComplete(() =>
        {
            cardRect.SetParent(handRect, true);
            //cardRect.anchoredPosition = targetPos;
        });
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
            
            if(visualizer != null && visualizer.CardInstance == card)
            {
                visualizer.FlipCard();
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
