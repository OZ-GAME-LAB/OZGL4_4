using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 확인용 화면에서 유닛 하나를 대신하는 네모. 이름 글자, 체력바(UnitHudView), 뷰모델을 묶어 둔다.
/// 흡수로 유닛 객체가 바뀌면 SetUnit이 뷰모델을 새로 만든다. 진짜 화면을 만들면 지운다.
/// </summary>
public class UnitMarker : IDisposable
{
    public const float Size = 0.9f;

    private const float BodyY = -0.42f;        // 네모 안에서 발이 놓일 높이
    private const float BoxAlphaWithBody = 0.35f;
    private const float SlideSeconds = 0.35f;
    private const float CorpseSeconds = 1.2f; // 쓰러진 모습을 보여 주고 숨길 때까지

    private readonly SpriteRenderer box;
    private readonly TextMesh label;
    private readonly UnitHudView hud;

    private BattleUnit unit;
    private BattleUnitViewModel model;

    private UnitMotionAnimator body; // 프리팹이 없는 유닛(몬스터)은 null이고 네모로 보인다.
    private UnitMotionAnimator bodyPrefab;
    private UnitMotion loopMotion = UnitMotion.Idle;
    private UnitMotion waitingMotion;
    private float waitingLeft = -1f; // 0 이상이면 waitingMotion을 기다리는 중
    private float hideLeft = -1f;    // 0 이상이면 쓰러진 모습을 보여 주는 중
    private float slideLeft;
    private Vector3 slideFrom;

    public UnitMarker(DummyShapes shapes, Transform parent, Color color)
    {
        box = shapes.CreateBox(parent, Vector3.zero, color, new Vector2(Size, Size), 2);
        label = shapes.CreateText(box.transform, Vector3.zero, 0.04f, Color.white, 3);
        hud = new UnitHudView(shapes, box.transform);
    }

    public BattleUnit Unit { get { return unit; } }
    public BattleUnitViewModel Model { get { return model; } }
    public bool HasBody { get { return body != null; } }
    public bool IsShowingDeath { get { return hideLeft >= 0f; } }
    public bool IsVisible { get { return box.gameObject.activeSelf; } }

    public Vector3 Position
    {
        get { return box.transform.position; }
        set { box.transform.position = value; }
    }

    // 같은 유닛이면 아무것도 하지 않는다. 다른 유닛이면 옛 뷰모델을 버리고 새로 연결한다.
    // newBodyPrefab: 유닛 그림. 없으면 네모와 이름으로 보여 준다.
    public void SetUnit(BattleUnit newUnit, UnitMotionAnimator newBodyPrefab)
    {
        if (newUnit == unit)
        {
            return;
        }

        Dispose();
        unit = newUnit;
        model = new BattleUnitViewModel(newUnit);
        box.name = $"{newUnit.Team}_{newUnit.Data.UnitTypeId}";
        label.text = model.DisplayName.Replace(' ', '\n'); // "고블린 방패병"처럼 긴 이름은 두 줄로 네모 안에 넣는다.
        hud.Bind(model);
        SetBody(newBodyPrefab);
    }

    // 계속 틀어 둘 동작(대기·반격 자세·승리)
    public void SetLoop(UnitMotion motion)
    {
        loopMotion = motion;
        if (body != null && slideLeft <= 0f)
        {
            body.Play(motion);
        }
    }

    // 때리는 동작과 맞는 동작의 박자를 맞추려고 잠깐 기다렸다가 튼다.
    public void PlayLater(UnitMotion motion, float delay)
    {
        if (body == null)
        {
            return;
        }

        if (motion == UnitMotion.Death)
        {
            hideLeft = delay + CorpseSeconds;
        }

        if (delay <= 0f)
        {
            body.Play(motion); // 예약 칸이 하나라서, 바로 틀 동작까지 적으면 뒤따르는 반격 피격이 덮어쓴다.
            return;
        }

        waitingMotion = motion;
        waitingLeft = delay;
    }

    // 동작 보기용. 쓰러진 뒤에도 다른 동작을 볼 수 있게 먼저 일으킨다.
    public void Preview(UnitMotion motion)
    {
        if (body != null)
        {
            body.Revive();
            body.Play(motion);
        }
    }

    // 네모는 바로 옮기고 그림만 옛 자리에서 걸어오게 한다.
    public void WalkTo(Vector3 target)
    {
        Vector3 distance = box.transform.position - target;
        box.transform.position = target;
        if (body == null || distance.sqrMagnitude < 0.01f)
        {
            return;
        }

        slideFrom = distance / Size; // 네모 안쪽 좌표로 바꾼 값
        slideLeft = SlideSeconds;
        body.Play(UnitMotion.Move);
    }

    public void Tick(float deltaTime)
    {
        if (body == null)
        {
            return;
        }

        if (slideLeft > 0f)
        {
            slideLeft = Mathf.Max(0f, slideLeft - deltaTime);
            body.transform.localPosition = new Vector3(0f, BodyY, 0f) + slideFrom * (slideLeft / SlideSeconds);
            if (slideLeft <= 0f)
            {
                body.Play(loopMotion);
            }
        }

        if (waitingLeft >= 0f)
        {
            waitingLeft -= deltaTime;
            if (waitingLeft < 0f)
            {
                body.Play(waitingMotion);
            }
        }

        if (hideLeft >= 0f)
        {
            hideLeft -= deltaTime;
            if (hideLeft < 0f)
            {
                SetVisible(false);
            }
        }
    }

    public void SetColor(Color color)
    {
        if (body != null)
        {
            color.a = BoxAlphaWithBody; // 그림이 잘 보이게 네모는 바닥 표시로만 쓴다.
        }

        box.color = color;
    }

    public void SetVisible(bool isVisible)
    {
        box.gameObject.SetActive(isVisible);
    }

    private void SetBody(UnitMotionAnimator newBodyPrefab)
    {
        if (newBodyPrefab == bodyPrefab)
        {
            return;
        }

        if (body != null)
        {
            UnityEngine.Object.Destroy(body.gameObject);
            body = null;
        }

        bodyPrefab = newBodyPrefab;
        label.gameObject.SetActive(newBodyPrefab == null);
        if (newBodyPrefab == null)
        {
            return;
        }

        body = UnityEngine.Object.Instantiate(newBodyPrefab, box.transform, false);
        body.transform.localPosition = new Vector3(0f, BodyY, 0f);
        body.LookRight(true);

        // 여러 조각으로 된 그림을 한 장처럼 묶어서 체력바보다 뒤에 그린다.
        if (!body.TryGetComponent(out SortingGroup group))
        {
            group = body.gameObject.AddComponent<SortingGroup>();
        }

        group.sortingOrder = 3;
    }

    // 뷰모델 구독만 푼다. 네모는 남는다.
    public void Dispose()
    {
        hud.Unbind();
        if (model != null)
        {
            model.Dispose();
            model = null;
        }

        unit = null;
    }

    // 구독을 풀고 네모도 지운다.
    public void Destroy()
    {
        Dispose();
        box.gameObject.SetActive(false); // Destroy는 프레임 끝에 지우므로 먼저 숨긴다.
        UnityEngine.Object.Destroy(box.gameObject);
    }
}
