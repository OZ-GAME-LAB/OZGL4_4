using TMPro;
using UnityEngine;

public class BlackjackNonePanel : MonoBehaviour
{
    [SerializeField] private TMP_Text currentGoldText;
    [SerializeField] private TMP_Text currentBetText;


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
}
