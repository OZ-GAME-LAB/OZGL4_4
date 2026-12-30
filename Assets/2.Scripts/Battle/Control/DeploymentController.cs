using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DeploymentController : MonoBehaviour
{
    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private DeploymentFieldView fieldView;
    [SerializeField] private BattleFieldPlacement placement;
    [SerializeField] private BattleGridView allyGrid;
    [Tooltip("전장을 비추는 카메라")]
    [SerializeField] private Camera worldCamera;

    [Header("겹쳐 들고 고리가 다 찬 뒤 놓으면 흡수")]
    [Tooltip("겹친 뒤 고리가 차기 시작할 때까지")]
    [Min(0f)]
    [SerializeField] private float absorbDelay = 0.3f;
    [Tooltip("고리가 다 찰 때까지")]
    [Min(0.1f)]
    [SerializeField] private float absorbFillTime = 0.7f;
    [SerializeField] private AbsorbCard absorbCard;

    private BattleUnit heldUnit;
    private Vector2 heldPoint;
    private BattleUnitView hoveredView; // 마우스를 올린 유닛. 끄는 동안에는 null
    private BattleUnitView absorbTarget; // 들고 있는 유닛과 겹친 아군
    private float absorbElapsed;

    public event Action HoverChanged;

    public Camera WorldCamera { get { return worldCamera; } }
    public BattleFieldPlacement Placement { get { return placement; } }

    public BattleUnitView HoveredView { get { return hoveredView; } }

    public BattleUnitView AbsorbTarget { get { return absorbTarget; } }
    public float AbsorbProgress { get { return absorbTarget == null ? 0f : Mathf.Clamp01((absorbElapsed - absorbDelay) / absorbFillTime); } }
    public bool IsAbsorbReady { get { return absorbTarget != null && absorbElapsed >= absorbDelay + absorbFillTime; } }

    private void Awake()
    {
        if (!HasAllReferences())
        {
            Debug.LogError("BattleManager·배치 화면·판·판 자리 맞춤·카메라·흡수 카드 중에 빠진 것이 있어 배치를 조작할 수 없음", this);
            enabled = false;
        }
    }

    private bool HasAllReferences()
    {
        bool hasField = fieldView != null && placement != null && allyGrid != null;
        return hasField && battle != null && worldCamera != null && absorbCard != null;
    }

    private void OnDisable()
    {
        heldUnit = null;
        absorbTarget = null;
        SetHovered(null);
        if (fieldView != null)
        {
            fieldView.PutDown();
        }
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        bool isDeploying = battle.Deployment != null && battle.Flow == null;
        if (!isDeploying || mouse == null)
        {
            Release();
            SetHovered(null);
            return;
        }

        Vector2 point = worldCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        if (heldUnit == null)
        {
            UpdateHover(point);
            if (hoveredView != null && mouse.leftButton.wasPressedThisFrame)
            {
                TryHold(hoveredView.Unit);
            }

            return;
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            Release();
        }
        else if (mouse.leftButton.isPressed)
        {
            heldPoint = point;
            fieldView.MoveLifted(point);
            UpdateAbsorb(point);
        }
        else if (IsAbsorbReady && FindAbsorbTarget(point) == absorbTarget)
        {
            Absorb();
        }
        else
        {
            Drop(point);
            Release();
        }
    }

    private void UpdateHover(Vector2 point)
    {
        bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (isOverUi || !fieldView.TryGetViewAt(point, out BattleUnitView view))
        {
            view = null;
        }

        SetHovered(view);
    }

    private void TryHold(BattleUnit unit)
    {
        if (unit.Team == BattleTeam.Ally)
        {
            heldUnit = unit;
            SetHovered(null);
            fieldView.Lift(unit);
        }
    }

    private void Release()
    {
        if (heldUnit != null)
        {
            heldUnit = null;
            absorbTarget = null;
            fieldView.PutDown();
        }
    }

    private void UpdateAbsorb(Vector2 point)
    {
        BattleUnitView target = FindAbsorbTarget(point);
        if (target != absorbTarget)
        {
            absorbTarget = target;
            absorbElapsed = 0f;
        }
        else if (target != null)
        {
            absorbElapsed += Time.deltaTime;
        }
    }

    private BattleUnitView FindAbsorbTarget(Vector2 point)
    {
        if (!battle.CanAbsorb || !fieldView.TryGetViewAt(point, out BattleUnitView view))
        {
            return null;
        }

        return view.Unit.Team == BattleTeam.Ally ? view : null;
    }

    private void Absorb()
    {
        BattleUnit target = absorbTarget.Unit;
        BattleUnit material = heldUnit;
        Vector2 from = heldPoint;
        Release();
        if (!battle.TryAbsorb(target, material))
        {
            return;
        }

        // 흡수하면 대상 유닛과 화면이 새로 만들어져서 ID로 다시 찾는다.
        if (battle.TryGetTraits(material, out UnitTraits traits) && fieldView.TryGetAllyView(target.Id, out BattleUnitView view))
        {
            absorbCard.Play(traits.AbsorbCard, from, view);
        }
    }

    private void Drop(Vector2 point)
    {
        BattleDeployment deployment = battle.Deployment;
        if (!allyGrid.TryGetCell(point, out GridPosition cell))
        {
            deployment.Remove(heldUnit); // 놓지 않은 유닛이면 아무 일도 없다.
        }
        else if (deployment.Grid.GetUnit(cell) != heldUnit && !deployment.Place(heldUnit, cell))
        {
            deployment.Replace(heldUnit, cell);
        }
    }

    private void SetHovered(BattleUnitView view)
    {
        // 이미 지워진 화면도 null로 바뀐 것을 알려야 해서 유니티의 == 를 쓰지 않는다.
        if (ReferenceEquals(view, hoveredView))
        {
            return;
        }

        hoveredView = view;
        HoverChanged?.Invoke();
    }
}
