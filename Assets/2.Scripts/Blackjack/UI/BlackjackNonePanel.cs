using TMPro;
using UnityEngine;

public class BlackjackNonePanel : MonoBehaviour
{
    [SerializeField] private TMP_Text currentGoldText;
    [SerializeField] private TMP_Text currentBetText;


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

    public void DisplayBettingGold(int bettingGold)
    {
        if (currentBetText == null)
        {
            Debug.Log("[BlackjackNonePanel] : 배팅골드 표시를 위한 텍스트 필드가 없습니다.");
            return;
        }

        currentBetText.text = "CurrentBet : " + bettingGold;
    }
}
