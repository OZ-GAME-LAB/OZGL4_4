using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UnitCharacter : MonoBehaviour
{
    private const int CharacterSortingOrder = 3;
    private const float SlideSeconds = 0.35f;
    public const float CorpseSeconds = 1.2f; // 쓰러지기 시작해서 몸이 사라질 때까지
    private const float MinSlideDistanceSqr = 0.01f;
    private const int StartingWaitingCapacity = 4;

    private struct WaitingMotion
    {
        public UnitMotion Motion;
        public float Left;
    }

    private readonly List<WaitingMotion> waitingMotions = new List<WaitingMotion>(StartingWaitingCapacity);

    private UnitHitFlash hitFlash;
    private UnitMotionAnimator animator;
    private UnitMotionAnimator shownPrefab;
    private UnitMotion loopMotion = UnitMotion.Idle;
    private float corpseLeft = -1f;
    private float slideLeft;
    private Vector3 slideFrom;
    private bool isPaused;

    public event Action CorpseFinished;

    public bool IsEmpty { get { return animator == null; } }
    public float WalkSecondsLeft { get { return slideLeft; } }
    public bool IsBusy
    {
        get
        {
            if (animator == null || !isActiveAndEnabled)
            {
                return false;
            }

            bool isWaiting = waitingMotions.Count > 0 || slideLeft > 0f;
            return isWaiting || IsShowingDeath || animator.IsBusy;
        }
    }

    public bool IsShowingDeath { get { return corpseLeft >= 0f; } }

    public static UnitCharacter Create(Transform parent)
    {
        UnitCharacter character = new GameObject("Character").AddComponent<UnitCharacter>();
        character.transform.SetParent(parent, false);
        character.hitFlash = character.gameObject.AddComponent<UnitHitFlash>();
        return character;
    }

    public void Show(UnitMotionAnimator prefab, bool isFacingLeft)
    {
        if (prefab == shownPrefab)
        {
            return;
        }

        if (animator != null)
        {
            Destroy(animator.gameObject);
            animator = null;
        }

        shownPrefab = prefab;
        if (prefab == null)
        {
            return;
        }

        animator = Instantiate(prefab, transform, false);
        animator.transform.localPosition = Vector3.zero;
        if (isFacingLeft)
        {
            animator.LookLeft();
        }
        else
        {
            animator.LookRight();
        }

        if (!animator.TryGetComponent(out SortingGroup group))
        {
            group = animator.gameObject.AddComponent<SortingGroup>();
        }

        group.sortingOrder = CharacterSortingOrder;
        hitFlash.SetBody(animator.Body, animator.Shadow);
    }

    public void SetLoop(UnitMotion motion)
    {
        loopMotion = motion;
        if (animator != null && slideLeft <= 0f)
        {
            animator.Play(motion);
        }
    }

    public void SetStopped(bool isStopped)
    {
        if (animator != null)
        {
            animator.SetStopped(isStopped);
        }
    }

    // 멈춘 동안은 기다리던 동작의 시간도 가지 않는다.
    public void SetPaused(bool paused)
    {
        isPaused = paused;
        if (animator != null)
        {
            animator.SetPaused(paused);
        }
    }

    public void Flash(Material material, float seconds)
    {
        hitFlash.Play(material, seconds);
    }

    public void PlayLater(UnitMotion motion, float delay)
    {
        if (animator == null)
        {
            return;
        }

        if (motion == UnitMotion.Death)
        {
            corpseLeft = delay + CorpseSeconds;
        }

        if (delay <= 0f)
        {
            animator.Play(motion);
            return;
        }

        waitingMotions.Add(new WaitingMotion { Motion = motion, Left = delay });
    }

    public void Preview(UnitMotion motion)
    {
        corpseLeft = -1f;
        if (animator != null)
        {
            animator.Revive();
            animator.Play(motion);
        }
    }

    public void WalkFrom(Vector3 previousPosition)
    {
        Vector3 distance = previousPosition - transform.position;
        if (animator == null || distance.sqrMagnitude < MinSlideDistanceSqr)
        {
            return;
        }

        slideFrom = transform.InverseTransformVector(distance);
        slideLeft = SlideSeconds;
        animator.transform.localPosition = slideFrom;
        animator.Play(UnitMotion.Move);
    }

    private void Update()
    {
        if (animator == null || isPaused)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        UpdateSlide(deltaTime);
        UpdateWaitingMotions(deltaTime);
        UpdateCorpse(deltaTime);
    }

    private void UpdateSlide(float deltaTime)
    {
        if (slideLeft <= 0f)
        {
            return;
        }

        slideLeft = Mathf.Max(0f, slideLeft - deltaTime);
        animator.transform.localPosition = slideFrom * (slideLeft / SlideSeconds);
        if (slideLeft <= 0f)
        {
            animator.Play(loopMotion);
        }
    }

    private void UpdateWaitingMotions(float deltaTime)
    {
        int i = 0;
        while (i < waitingMotions.Count)
        {
            WaitingMotion waiting = waitingMotions[i];
            waiting.Left -= deltaTime;
            if (waiting.Left > 0f)
            {
                waitingMotions[i] = waiting;
                i++;
                continue;
            }

            waitingMotions.RemoveAt(i);
            animator.Play(waiting.Motion);
        }
    }

    private void UpdateCorpse(float deltaTime)
    {
        if (corpseLeft < 0f)
        {
            return;
        }

        corpseLeft -= deltaTime;
        if (corpseLeft < 0f)
        {
            CorpseFinished?.Invoke();
        }
    }
}
