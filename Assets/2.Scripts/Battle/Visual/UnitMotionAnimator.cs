using System;
using UnityEngine;

/// <summary>
/// 유닛 프리팹의 몸 동작을 튼다. 전투 규칙은 모르고, 언제 무엇을 틀지는 부르는 쪽이 정한다.
/// 유닛마다 다른 그림은 애니메이터의 Animator Override Controller로 갈아 끼운다.
/// </summary>
public class UnitMotionAnimator : MonoBehaviour
{
    private const int BaseLayer = 0;

    // 순서가 UnitMotion 값과 같아서 (int)motion으로 찾는다.
    private static readonly int[] stateHashes = Array.ConvertAll(Enum.GetNames(typeof(UnitMotion)), Animator.StringToHash);

    [SerializeField] private Animator animator;
    [Tooltip("좌우로 뒤집을 그림의 부모. 체력바 같은 글자는 이 밖에 둔다.")]
    [SerializeField] private Transform body;
    [Tooltip("그림이 원래 오른쪽을 보고 있으면 켠다.")]
    [SerializeField] private bool artFacesRight;

    private UnitMotion loopMotion = UnitMotion.Idle; // 한 번짜리 동작이 끝나면 돌아갈 동작
    private UnitMotion currentMotion = UnitMotion.Idle;
    private bool isBusy;
    private bool hasJustStarted; // 애니메이터는 Play를 부른 다음 프레임에야 새 동작의 시간을 알려 준다.
    private bool isDead;

    public UnitMotion CurrentMotion { get { return currentMotion; } }

    // 한 번짜리 동작(공격·스킬·피격·죽음)이 아직 끝나지 않았으면 true. 화면은 이것을 보고 다음 연출을 기다린다.
    public bool IsBusy { get { return isBusy; } }

    // 오브젝트를 껐다 켜면 애니메이터가 처음 상태로 돌아가므로 알고 있던 동작으로 다시 맞춘다.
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

    // 꺼진 동안에는 Update가 돌지 않아 동작이 끝난 것을 알 수 없으므로, 기다리는 화면이 멈추지 않게 미리 푼다.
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

    /// <summary>
    /// 반복 동작은 다음 동작이 올 때까지 이어지고, 한 번짜리 동작은 끝나면 마지막 반복 동작으로 돌아간다.
    /// 한 번짜리 동작 중에 온 반복 동작은 그 동작이 끝난 뒤에 튼다. 죽은 뒤에는 Revive 전까지 받지 않는다.
    /// </summary>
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

    // 죽은 유닛의 프리팹을 다른 유닛에게 다시 쓸 때 부른다.
    public void Revive()
    {
        isDead = false;
        isBusy = false;
        loopMotion = UnitMotion.Idle;
        StartState(UnitMotion.Idle, 0f);
    }

    public void LookRight(bool isRight)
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

    private void StartState(UnitMotion motion, float normalizedTime)
    {
        currentMotion = motion;
        if (!isActiveAndEnabled)
        {
            return; // 꺼진 애니메이터는 재생할 수 없다. 다시 켜지면 OnEnable이 반복 동작이나 죽은 모습으로 맞춘다.
        }

        animator.Play(stateHashes[(int)motion], BaseLayer, normalizedTime);
    }
}
