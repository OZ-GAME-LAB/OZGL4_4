using UnityEngine;

//실제 게임에서 사용되는 카드
//인챈트 등 특수 효과는 SO가 아닌 여기에 추가한다.
[System.Serializable]
public class CardInstance
{

    [field:SerializeField] public CardDataSO Data { get; private set; }


    //비공개상태일 시 false
    public bool isOpened;

    //생성자의 기본값은 true.
    //덮어둔 채로 패에 추가하길 원한다면 생성자에서 false를 넘긴다.
    public CardInstance(CardDataSO data, bool isOpened = true)
    {
        Data = data;
        this.isOpened = isOpened;

    }

    public void RevealCard()
    {
        isOpened = true;
    }  
}
