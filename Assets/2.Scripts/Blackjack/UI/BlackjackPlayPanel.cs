using TMPro;
using UnityEngine;

//패의 숫자를 참고해 텍스트를 갱신함
public class BlackjackPlayPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text dealerSumtext;
    [SerializeField] private TMP_Text playerSumtext;




    void Start()
    {
        if(BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.DeckManager.OnHandChanged += RefreshPlayerSumText;
            BlackjackManager.Instance.DeckManager.OnHandChanged += RefreshDealerSumText;
            BlackjackManager.Instance.DeckManager.OnHandRevealed += RefreshDealerSumText;

            RefreshPlayerSumText(null, null);
            RefreshDealerSumText(null, null);
        }
    }

    private void OnDisable()
    {
        if (playerSumtext != null)
            playerSumtext.text = "Sum : 0";

        if (dealerSumtext != null)
            dealerSumtext.text = "Sum : 0";
    }

    private void OnDestroy()
    {
        if (BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.DeckManager.OnHandChanged -= RefreshPlayerSumText;
            BlackjackManager.Instance.DeckManager.OnHandChanged -= RefreshDealerSumText;
            BlackjackManager.Instance.DeckManager.OnHandRevealed -= RefreshDealerSumText;

        }
    }


    public void RefreshPlayerSumText(Hand hand, CardInstance cardInstance)
    {
        if(hand == null || cardInstance == null)
        {
            playerSumtext.text = "Sum : 0";
            return;
        }

        if (hand == BlackjackManager.Instance.DeckManager.DealerHand)
        {
            return;
        }

        if (playerSumtext == null)
        {
            return;
        }

        playerSumtext.text = "Sum : " + hand.CurrentSum.ToString();
    }

    public void RefreshDealerSumText(Hand hand, CardInstance cardInstance)
    {
        if (hand == null || cardInstance == null)
        {
            playerSumtext.text = "Sum : 0";
            return;
        }

        if (hand == BlackjackManager.Instance.DeckManager.PlayerHand || hand == null)
        {
            return;
        }

        if (dealerSumtext == null)
        {
            return;
        }

        dealerSumtext.text = "Sum : " + hand.CurrentSum.ToString();

        if(cardInstance.isOpened == false)
        {
            dealerSumtext.text += "?";
        }
    }

}
