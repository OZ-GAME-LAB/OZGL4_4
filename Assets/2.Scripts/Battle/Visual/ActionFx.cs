using UnityEngine;

[CreateAssetMenu(fileName = "ActionFx", menuName = "Battle/Fx/Action Fx")]
public class ActionFx : ScriptableObject
{
    [Tooltip("쓰는 유닛의 동작")]
    [SerializeField] private UnitMotion motion = UnitMotion.Attack;
    [Tooltip("동작 시작부터 맞는 순간까지(초). 투사체가 있으면 쏘는 순간까지")]
    [Min(0f)]
    [SerializeField] private float hitDelay;
    [Tooltip("여러 대상이 차례로 맞는 간격(초)")]
    [Min(0f)]
    [SerializeField] private float targetInterval;
    [Tooltip("적어도 이만큼은 다음 차례를 기다림(초)")]
    [Min(0f)]
    [SerializeField] private float minSeconds;

    [Header("쓰는 유닛 효과")]
    [SerializeField] private FxSheet casterFx;
    [Tooltip("동작 시작부터 효과가 뜰 때까지(초)")]
    [Min(0f)]
    [SerializeField] private float casterFxDelay;
    [Tooltip("쓰는 유닛 발 기준 위치 (오른쪽을 볼 때)")]
    [SerializeField] private Vector2 casterFxOffset;

    [Header("맞는 유닛 효과")]
    [Tooltip("맞는 유닛 자리에 띄울 효과")]
    [SerializeField] private FxSheet targetFx;
    [Tooltip("맞는 순간보다 먼저 시작할 시간(초)")]
    [Min(0f)]
    [SerializeField] private float targetFxLead;
    [Tooltip("맞는 유닛 발 기준 위치 (오른쪽을 볼 때)")]
    [SerializeField] private Vector2 targetFxOffset;
    [Tooltip("켜면 공통 타격 불꽃을 띄우지 않음")]
    [SerializeField] private bool hidesHitSpark;
    [Tooltip("맞는 순간 유닛들이 멈칫하는 시간(초). 대상이 여럿이면 첫 대상 때만")]
    [Min(0f)]
    [SerializeField] private float hitStopSeconds;
    [Tooltip("맞는 순간 화면이 흔들리는 세기(월드 단위). 0이면 안 흔들림. 대상이 여럿이면 첫 대상 때만")]
    [Min(0f)]
    [SerializeField] private float shakeStrength;

    [Header("투사체")]
    [Tooltip("날아가는 효과. 비우면 투사체 없음")]
    [SerializeField] private FxSheet projectile;
    [Tooltip("초당 거리")]
    [Min(0.1f)]
    [SerializeField] private float projectileSpeed = 16f;
    [Tooltip("쏘는 유닛 발 기준 출발 위치 (오른쪽을 볼 때)")]
    [SerializeField] private Vector2 launchOffset;
    [Tooltip("맞는 유닛 발에서 맞는 곳까지 높이")]
    [SerializeField] private float hitHeight;
    [Tooltip("마지막 대상을 지나 더 날아가는 거리")]
    [Min(0f)]
    [SerializeField] private float flyPastDistance;

    public UnitMotion Motion { get { return motion; } }
    public float HitDelay { get { return hitDelay; } }
    public float TargetInterval { get { return targetInterval; } }
    public float MinSeconds { get { return minSeconds; } }
    public FxSheet CasterFx { get { return casterFx; } }
    public float CasterFxDelay { get { return casterFxDelay; } }
    public Vector2 CasterFxOffset { get { return casterFxOffset; } }
    public FxSheet TargetFx { get { return targetFx; } }
    public float TargetFxLead { get { return targetFxLead; } }
    public Vector2 TargetFxOffset { get { return targetFxOffset; } }
    public bool HidesHitSpark { get { return hidesHitSpark; } }
    public float HitStopSeconds { get { return hitStopSeconds; } }
    public float ShakeStrength { get { return shakeStrength; } }
    public FxSheet Projectile { get { return projectile; } }
    public float ProjectileSpeed { get { return projectileSpeed; } }
    public Vector2 LaunchOffset { get { return launchOffset; } }
    public float HitHeight { get { return hitHeight; } }
    public float FlyPastDistance { get { return flyPastDistance; } }
}
