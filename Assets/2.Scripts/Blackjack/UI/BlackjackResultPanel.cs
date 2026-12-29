using TMPro;
using UnityEngine;


//블랙잭 결과 시 출력되며 해당 결과의 승패 결과, 지급할 유닛, 승패에 따른 유닛 버프/ 디버프, 베팅으로 얻은 골드 등을 출력한다.
public class BlackjackResultPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text blackjackResultText;

    [Header("임시 : 플레이어가 뽑은 카드 표시")]
    [SerializeField] private TMP_Text blackjackDrewText;


    private void OnEnable()
    {
        ShowBlackjackResult();
    }

    private void OnDisable()
    {
        ClearResult();
    }

    //public void ShowResult(BlackjackResult result)
    //{
    //    if (blackjackResultText == null || blackjackDrewText == null)
    //    {
    //        Debug.Log("[BlackjackResultPanel] : 표시할 출력부 중 하나 이상에 문제가 있습니다.");
    //        return;
    //    }

    //    if (result == BlackjackResult.None)
    //    {
    //        return;
    //    }

    //    gameObject.SetActive(true);
    //    blackjackResultText.text = result.ToString();


    //    //플레이어가 뽑았던 카드들을 표시한다.
    //    //현 시점에서는 텍스트로만 구현되어있지만, 비슷한 방식으로 초상화 프리팹 등을 만들어 띄우도록 한다.
    //    string text = "You Drew : ";

    //    for (int i = 0; i < BlackjackManager.Instance.DeckManager.PlayerHand.CardCount; i++)
    //    {
    //        text = text + BlackjackManager.Instance.DeckManager.PlayerHand.Hands[i].Data.CardID + "\n";
    //    }

    //    blackjackDrewText.text = text;
    //}

    public void ShowBlackjackResult()
    {
        if (blackjackResultText == null || blackjackDrewText == null)
        {
            Debug.Log("[BlackjackResultPanel] : 표시할 출력부 중 하나 이상에 문제가 있습니다.");
            return;
        }

        if(BlackjackManager.Instance == null)
        {
            return;
        }

        blackjackResultText.text = BlackjackManager.Instance.CurrentResult.ToString();

        //플레이어가 뽑았던 카드들을 표시한다.
        //현 시점에서는 텍스트로만 구현되어있지만, 비슷한 방식으로 초상화 프리팹 등을 만들어 띄우도록 한다.
        string text = "You Drew : ";

        for (int i = 0; i < BlackjackManager.Instance.DeckManager.PlayerHand.CardCount; i++)
        {
            text = text + BlackjackManager.Instance.DeckManager.PlayerHand.Hands[i].Data.CardID + "\n";
        }

        blackjackDrewText.text = text;
    }

    public void OnclickedConfirmButton()
    {
        BlackjackManager.Instance.ConfirmResult();
        ClearResult();
        gameObject.SetActive(false);
    }

    public void ClearResult()
    {
        if(blackjackResultText == null || blackjackDrewText == null)
        {
            Debug.Log("[BlackjackResultPanel] : 표시할 출력부 중 하나 이상에 문제가 있습니다.");
            return;
        }

        blackjackResultText.text = "";
        blackjackDrewText.text = "";
    }
}
