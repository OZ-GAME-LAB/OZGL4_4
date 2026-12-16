using UnityEngine;

public class UIBlackjackManager : MonoBehaviour
{
    [Header("카드 프리팹 원본")]
    [SerializeField] private CardVisualizer cardVisualizer;

    [Header("패")]
    [SerializeField] private RectTransform playerHand;
    [SerializeField] private RectTransform dealerHand;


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
}
