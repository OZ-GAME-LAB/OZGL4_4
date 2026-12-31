using UnityEngine;

/// <summary>
/// 유닛 몸 동작을 튼다. 언제 무엇을 틀지는 부르는 쪽이 정한다.
/// </summary>
public class UnitMotionAnimator : MonoBehaviour
{
    private const int BaseLayer = 0;

    [SerializeField] private Animator animator;
    [Tooltip("좌우로 뒤집을 그림의 부모")]
    [SerializeField] private Transform body;
    [SerializeField] private bool artFacesRight;
    [Tooltip("맞을 때 번쩍이지 않을 발밑 그림자")]
    [SerializeField] private SpriteRenderer shadow;

    private UnitMotion loopMotion = UnitMotion.Idle; // 한 번짜리 동작이 끝나면 돌아갈 동작
    private UnitMotion currentMotion = UnitMotion.Idle;
    private bool isBusy;
    private bool hasJustStarted; // Play 직후 한 프레임은 이전 동작의 시간이 읽힌다.
    private bool isDead;
    private bool isStopped; // 얼었을 때처럼 반복 동작을 멈춰 둔다.
    private bool isPaused; // 맞는 순간처럼 어떤 동작이든 잠깐 멈춰 둔다.

    public Transform Body { get { return body; } }
    public SpriteRenderer Shadow { get { return shadow; } }
    public UnitMotion CurrentMotion { get { return currentMotion; } }

    // 한 번짜리 동작이 아직 끝나지 않았으면 true
    public bool IsBusy { get { return isBusy; } }

    // 껐다 켜면 애니메이터가 처음 상태로 돌아가서 다시 맞춘다.
    private void OnEnable()
    {
        isBusy = false;
        if (isDead)
        {
            StartState(UnitMotion.Death, 1f);
            return;
        }

        StartState(loopMotion, 0f);
    }

    // 꺼진 동안은 Update가 돌지 않으므로 기다리는 쪽이 멈추지 않게 푼다.
    private void OnDisable()
    {
        isBusy = false;
    }

    private void Update()
    {
        if (!isBusy)
        {
            return;
        }

        if (hasJustStarted)
        {
            hasJustStarted = false;
            return;
        }

        if (animator.GetCurrentAnimatorStateInfo(BaseLayer).normalizedTime < 1f)
        {
            return;
        }

        isBusy = false;
        if (!isDead)
        {
            StartState(loopMotion, 0f);
        }
    }

    // 한 번짜리 동작 중에 온 반복 동작은 끝난 뒤에 튼다. 죽은 뒤에는 Revive 전까지 무시한다.
    public void Play(UnitMotion motion)
    {
        if (isDead)
        {
            return;
        }

        if (IsLoop(motion))
        {
            PlayLoop(motion);
            return;
        }

        isDead = motion == UnitMotion.Death;
        isBusy = isActiveAndEnabled;
        hasJustStarted = true;
        StartState(motion, 0f);
    }

    // 맞는 동작 같은 한 번짜리는 끝까지 튼 뒤에 멈춘다. 끝나기를 기다리는 쪽이 막히지 않게 한다.
    public void SetStopped(bool stopped)
    {
        isStopped = stopped;
        ApplySpeed();
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        ApplySpeed();
    }

    public void Revive()
    {
        isDead = false;
        isBusy = false;
        loopMotion = UnitMotion.Idle;
        StartState(UnitMotion.Idle, 0f);
    }

    public void LookRight()
    {
        Look(true);
    }

    public void LookLeft()
    {
        Look(false);
    }

    private void Look(bool isRight)
    {
        Vector3 scale = body.localScale;
        float width = Mathf.Abs(scale.x);
        scale.x = isRight == artFacesRight ? width : -width;
        body.localScale = scale;
    }

    private static bool IsLoop(UnitMotion motion)
    {
        return motion == UnitMotion.Idle
            || motion == UnitMotion.Move
            || motion == UnitMotion.Stance
            || motion == UnitMotion.Victory;
    }

    private void PlayLoop(UnitMotion motion)
    {
        bool isAlreadyPlaying = motion == currentMotion;
        loopMotion = motion;
        if (!isBusy && !isAlreadyPlaying)
        {
            StartState(motion, 0f);
        }
    }

    private void ApplySpeed()
    {
        bool isHeld = isPaused || (isStopped && IsLoop(currentMotion));
        animator.speed = isHeld ? 0f : 1f;
    }

    private void StartState(UnitMotion motion, float normalizedTime)
    {
        currentMotion = motion;
        ApplySpeed();
        if (!isActiveAndEnabled)
        {
            return; // 다시 켜지면 OnEnable이 맞춘다.
        }

        animator.Play(UnitMotionHash.GetMotion(motion), BaseLayer, normalizedTime);
    }
}
