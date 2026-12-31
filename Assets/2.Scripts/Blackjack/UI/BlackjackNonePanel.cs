using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlackjackNonePanel : MonoBehaviour
{
    [SerializeField] private TMP_Text currentGoldText;
    [SerializeField] private TMP_Text currentBetText;
    [SerializeField] private PanelEffector effector;

    [Header("칩 이미지들")]
    [SerializeField] private GameObject[] chips;


    [Header("칩 생성 위치")]
    [SerializeField] private RectTransform[] chipPositions;

    [Header("칩 설정")]
    [SerializeField] private Vector2 chipSize = new Vector2(60, 60);
    [SerializeField] private float chipStackSpacing = 8f;


    public PanelEffector Effector => effector;

    private void Awake()
    {
        if (effector == null)
        {
            effector = GetComponent<PanelEffector>();
        }
    }


    private void Start()
    {
        if(BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.BettingChanged += DisplayBettingGold;
            DisplayBettingGold(0);
        }
    }

    private void OnDestroy()
    {
        if (BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.BettingChanged -= DisplayBettingGold;
        }
    }



    public void OnClickedBettingButton(int bettingGold)
    {
        BlackjackManager.Instance.Betting(bettingGold);
    }

    public void OnClickedDecresaseBetButton(int bettingGold)
    {
        BlackjackManager.Instance.DecreaseBetting(bettingGold);
    }

    public void OnClickedStartBlackjackButton()
    {
        BlackjackManager.Instance.StartBlackjack();
    }

    //왜 이전 배팅 금액이 남아있지?
    public void DisplayBettingGold(int bettingGold)
    {
        if (currentBetText == null)
        {
            Debug.Log("[BlackjackNonePanel] : 배팅골드 표시를 위한 텍스트 필드가 없습니다.");
            return;
        }

        if (CanPlaceChip())
        {
            // 기존 칩 제거
            ClearChips(chipPositions[0]);
            ClearChips(chipPositions[1]);
            ClearChips(chipPositions[2]);

            if (bettingGold <= 0)
                return;

            // 칩 개수 계산
            int chip3Count = bettingGold / 100;
            int remainingGold = bettingGold % 100;

            int chip2Count = remainingGold / 50;
            remainingGold %= 50;

            int chip1Count = remainingGold / 5;

            // 칩 생성
            CreateChips(chips[0], chipPositions[0], chip1Count);
            CreateChips(chips[1], chipPositions[1], chip2Count);
            CreateChips(chips[2], chipPositions[2], chip3Count);
        }

        currentBetText.text = "CurrentBet : " + bettingGold;
    }

    private void CreateChips(GameObject image, RectTransform parent, int count)
    {
        if (image == null || parent == null)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject chipObject = Instantiate(image, parent);

            RectTransform rect = chipObject.GetComponent<RectTransform>();


            rect.sizeDelta = chipSize;
            rect.anchoredPosition = new Vector2(0, i * chipStackSpacing);


            //image.preserveAspect = true;
        }
    }

    private void ClearChips(RectTransform parent)
    {
        if (parent == null)
            return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private bool CanPlaceChip()
    {
        if (chips == null || chipPositions == null || chips.Length != chipPositions.Length)
        {
            Debug.Log("[BlackjackNonePanel] : 칩 이미지와 생성 위치 배열의 크기가 일치하지 않습니다.");
            return false;
        }

        for (int i = 0; i < chips.Length; i++)
        {
            if (chips[i] == null || chipPositions[i] == null)
            {
                Debug.Log($"[BlackjackNonePanel] : {i}번 칩 이미지 또는 생성 위치가 설정되지 않았습니다.");
                return false;
            }
        }

        return true;
    }
}
