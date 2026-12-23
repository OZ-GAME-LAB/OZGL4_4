using System;
using UnityEngine;
using UnityEngine.Rendering;

public class UnitCharacter : MonoBehaviour
{
    private const int CharacterSortingOrder = 3;
    private const float SlideSeconds = 0.35f;
    private const float CorpseSeconds = 1.2f;
    private const float MinSlideDistanceSqr = 0.01f;

    private UnitMotionAnimator animator;
    private UnitMotionAnimator shownPrefab;
    private UnitMotion loopMotion = UnitMotion.Idle;
    private UnitMotion waitingMotion;
    private float waitingLeft = -1f;
    private float corpseLeft = -1f;
    private float slideLeft;
    private Vector3 slideFrom;

    public event Action CorpseFinished;

    public bool IsEmpty { get { return animator == null; } }
    public bool IsShowingDeath { get { return corpseLeft >= 0f; } }

    public static UnitCharacter Create(Transform parent)
    {
        UnitCharacter character = new GameObject("Character").AddComponent<UnitCharacter>();
        character.transform.SetParent(parent, false);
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
    }

    public void SetLoop(UnitMotion motion)
    {
        loopMotion = motion;
        if (animator != null && slideLeft <= 0f)
        {
            animator.Play(motion);
        }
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
            animator.Play(motion); // 예약 칸이 하나라서, 바로 틀 동작까지 적으면 뒤따르는 반격 피격이 덮어쓴다.
            return;
        }

        waitingMotion = motion;
        waitingLeft = delay;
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
        if (animator == null)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        UpdateSlide(deltaTime);
        UpdateWaitingMotion(deltaTime);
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

    private void UpdateWaitingMotion(float deltaTime)
    {
        if (waitingLeft < 0f)
        {
            return;
        }

        waitingLeft -= deltaTime;
        if (waitingLeft < 0f)
        {
            animator.Play(waitingMotion);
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
