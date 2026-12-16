using TMPro;
using UnityEngine;

public class BlackjackDebugPanel : MonoBehaviour
{
    [Header("블랙잭 상태")]
    [SerializeField] private TMP_Text blackjackStateText;

    private void Start()
    {
        if(BlackjackManager.Instance != null)
        {
            BlackjackManager.Instance.BlackjackStateChanged += ShowInfo;
            ShowInfo(BlackjackState.None);
        }
    }

    private void OnDestroy()
    {
        BlackjackManager.Instance.BlackjackStateChanged -= ShowInfo;
    }

    //블랙잭 상태를 표시함
    private void ShowInfo(BlackjackState blackjackState)
    {
        blackjackStateText.text = "State : " + blackjackState.ToString();
    }
}
