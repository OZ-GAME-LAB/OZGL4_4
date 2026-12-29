using UnityEngine;

public class BattleSpeedControl : MonoBehaviour
{
    private const float NormalSpeed = 1f;

    [SerializeField] private BattleHudButton button;
    [Tooltip("누를 때마다 차례로 바뀌는 배속. 첫 값으로 시작")]
    [SerializeField] private int[] speeds = { 1, 2 };

    private int speedIndex;

    // 전투 버튼 묶음 안에 있어서 전투 중에만 켜진다. 꺼질 때 되돌리지 않으면 블랙잭까지 빨라진다.
    private void OnEnable()
    {
        if (button == null || speeds.Length == 0)
        {
            Debug.LogError("배속 버튼이나 배속 값이 비어 있어서 배속을 바꿀 수 없음", this);
            return;
        }

        button.Clicked += OnClicked;
        Apply();
    }

    private void OnDisable()
    {
        Time.timeScale = NormalSpeed;
        if (button != null)
        {
            button.Clicked -= OnClicked;
        }
    }

    private void OnClicked(BattleHudButton clicked)
    {
        speedIndex = (speedIndex + 1) % speeds.Length;
        Apply();
    }

    private void Apply()
    {
        int speed = speeds[speedIndex];
        Time.timeScale = speed;
        button.SetLabel("x{0}", speed);
        button.Show(true, speedIndex > 0);
    }
}
