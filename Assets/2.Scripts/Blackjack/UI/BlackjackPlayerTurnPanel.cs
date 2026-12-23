using TMPro;
using UnityEngine;


//현재 딜러의 패와 플레이어의 패 패널은 따로 기능분화하는 편이 좋을 것 같다.
public class BlackjackPlayerTurnPanel : MonoBehaviour
{
    public void OnClickedHitButton()
    {
        BlackjackManager.Instance.PlayerHit();
    }

    public void OnClickedStandButton()
    {
        BlackjackManager.Instance.PlayerStand();
    }
}
