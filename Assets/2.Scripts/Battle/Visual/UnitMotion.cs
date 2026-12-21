/// <summary>
/// 유닛이 한 번에 하나만 하는 몸 동작. 아군과 몬스터가 같이 쓴다.
/// 이름은 애니메이터(UnitMotion.controller)의 상태 이름과 똑같아야 한다.
/// 쉴드·내 차례 표시처럼 동작 위에 겹쳐 보이는 것은 여기에 넣지 않는다.
/// </summary>
public enum UnitMotion
{
    Idle = 0,    // 대기 (반복)
    Move = 1,    // 이동 (반복)
    Stance = 2,  // 자세 유지 (반복, 예: 반격 자세)
    Victory = 3, // 승리 (반복)
    Attack = 4,  // 공격 (한 번)
    Skill = 5,   // 스킬 (한 번)
    Hit = 6,     // 피격 (한 번)
    Death = 7,   // 죽음 (한 번, 마지막 모습으로 멈춤)
}
