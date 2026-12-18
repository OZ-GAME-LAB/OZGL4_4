using TMPro;
using UnityEngine;


//블랙잭 결과 시 출력되며 해당 결과의 승패 결과, 지급할 유닛, 승패에 따른 유닛 버프/ 디버프, 베팅으로 얻은 골드 등을 출력한다.
public class BlackjackResultPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text blackjackResultText;


    private void Start()
    {
        BlackjackManager.Instance.BlackjackResultEvent += ShowResult;
    }

    public void ShowResult(BlackjackResult result)
    {
        if(result == BlackjackResult.None)
        {
            return;
        }

        gameObject.SetActive(true);
        blackjackResultText.text = result.ToString();
    }

    public void OnclickedConfirmButton()
    {
        BlackjackManager.Instance.ConfirmResult();
        ClearResult();
        gameObject.SetActive(false);
    }

    public void ClearResult()
    {
        blackjackResultText.text = "";
    }



}
