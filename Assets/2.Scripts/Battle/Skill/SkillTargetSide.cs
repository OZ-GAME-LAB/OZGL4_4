// 스킬이 겨누는 편
public enum SkillTargetSide
{
    Opponent = 0, // 상대 판. 가운데 칸을 고른다
    Own = 1, // 우리 판. 가운데 칸은 늘 시전자 자신의 칸
    OwnCell = 2, // 우리 판. 가운데 칸을 고른다
}
