using UnityEngine;

//블랙잭을 관리하는 매니저
//전역에서 접근 가능하게 설계됨
//추후 GameManager 클래스를 경유하여 전역으로 접근하게 될 때는 해제할 것
public class BlackjackManager : MonoBehaviour
{
    public static BlackjackManager Instance {get; private set;}

    [SerializeField] private DeckManager deckManager;



    //public Deck => deckManager;

    private void Awake()
    {
        Instance = this;
    }

    public void StartBlackjack()
    {
        //if(Player.chip <= 0)
        //{
        //    Debug.Log("플레이어의 칩이 부족하여 실행 불가");
        //    return;
        //}



    }

}
