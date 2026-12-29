using UnityEngine;

//카드의 원본 설계도
[CreateAssetMenu(fileName = "CardData", menuName = "GameData/New Card Data")]
public class CardDataSO : ScriptableObject
{
    [Header("카드ID = 문양_숫자 순")]
    [SerializeField] private string cardID;
    [Header("카드 문양")]
    [SerializeField] private Suit suit;
    [Header("카드 번호")]
    [SerializeField] private Rank rank;
    [Header("카드 앞면 이미지")]
    [SerializeField] private Sprite cardFront;



    public string CardID => cardID;
    public Suit Suit => suit;
    public Rank Rank => rank;
    public Sprite CardFront => cardFront;


    //10, J, Queen, King 모두 10을 반환하고, A만 11을 반환하게 하는 메서드
    //즉, 조건이 설정되지 않았을 때의 기본값.
    public int GetBaseValue()
    {
        if (rank == Rank.Ace) return 11;

        if (rank >= Rank.Ten) return 10;
        
        return (int)rank;
    }

}