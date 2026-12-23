using UnityEngine;

[CreateAssetMenu(fileName = "ActionFx", menuName = "Battle/Fx/Action Fx")]
public class ActionFx : ScriptableObject
{
    [Tooltip("동작 시작부터 맞는 순간까지(초)")]
    [Min(0f)]
    [SerializeField] private float hitDelay;
    [Tooltip("맞는 유닛 자리에 띄울 효과")]
    [SerializeField] private FxSheet targetFx;
    [Tooltip("맞는 순간보다 먼저 시작할 시간(초)")]
    [Min(0f)]
    [SerializeField] private float targetFxLead;
    [Tooltip("맞는 유닛 발 기준 위치 (오른쪽을 볼 때)")]
    [SerializeField] private Vector2 targetFxOffset;

    public float HitDelay { get { return hitDelay; } }
    public FxSheet TargetFx { get { return targetFx; } }
    public float TargetFxLead { get { return targetFxLead; } }
    public Vector2 TargetFxOffset { get { return targetFxOffset; } }
}
