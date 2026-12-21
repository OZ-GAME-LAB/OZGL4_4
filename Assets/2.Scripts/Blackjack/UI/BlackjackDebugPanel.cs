using TMPro;
using UnityEngine;

public class BlackjackDebugPanel : MonoBehaviour
{
    [Header("블랙잭 상태")]
    [SerializeField] private TMP_Text blackjackStateText;
    [Header("블랙잭 결과")]
    [SerializeField] private TMP_Text blackjackResultText;
    [Header("현재 소지금")]
    [SerializeField] private TMP_Text currentGoldText;

    private void Start()
    {


        if(BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.BlackjackStateChanged += ShowInfo;
            BlackjackManager.Instance.BlackjackResultEvent += ShowBlackjackResult;
            ShowInfo(BlackjackState.None);
            ShowBlackjackResult(BlackjackResult.None);
        }
    }

    private void OnDestroy()
    {
        BlackjackManager.Instance.BlackjackStateChanged -= ShowInfo;
        BlackjackManager.Instance.BlackjackResultEvent -= ShowBlackjackResult;
    }

    //블랙잭 상태를 표시함
    private void ShowInfo(BlackjackState blackjackState)
    {
        if(blackjackStateText == null)
        {
            return;
        }


        blackjackStateText.text = "State : " + blackjackState.ToString();
    }

    //블랙잭 결과를 표시함
    private void ShowBlackjackResult(BlackjackResult result)
    {
        if(blackjackResultText == null)
        {
            return;
        }


        if(result == BlackjackResult.None)
        {
            blackjackResultText.text = "";
        }
        else
        {
            blackjackResultText.text = result.ToString();
        }

    }

}
