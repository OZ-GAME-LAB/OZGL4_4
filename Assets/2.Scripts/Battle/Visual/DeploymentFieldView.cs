using System.Collections.Generic;
using UnityEngine;

public class DeploymentFieldView : MonoBehaviour
{
    private const float LiftedZ = -1f; // 들고 있는 유닛을 다른 유닛보다 앞에 그린다.

    [Tooltip("씬에 있는 BattleManager")]
    [SerializeField] private BattleManager battle;
    [SerializeField] private BattleGridView allyGrid;
    [SerializeField] private BattleGridView enemyGrid;
    [Tooltip("발밑·머리 위 표시")]
    [SerializeField] private UnitStatusView statusPrefab;
    [Tooltip("칸 가운데에서 발까지")]
    [SerializeField] private Vector2 footOffset = new Vector2(0f, -0.27f);
    [Min(0.1f)]
    [SerializeField] private float unitScale = 0.9f;

    [Header("보유 유닛 줄")]
    [Tooltip("유닛 사이 간격. 받침대 폭을 넘치면 좁힌다")]
    [Min(0.1f)]
    [SerializeField] private float rosterSpacing = 1.2f;
    [Tooltip("간격이 이보다 좁아지면 유닛도 그만큼 작게 그린다")]
    [Min(0.1f)]
    [SerializeField] private float fullSizeSpacing = 1.05f;

    private readonly List<BattleUnitView> allyViews = new List<BattleUnitView>();
    private readonly List<BattleUnitView> enemyViews = new List<BattleUnitView>();
    private BattleDeployment deployment; // 배치 중이 아니면 null
    private BattleUnit liftedUnit;       // 마우스로 들고 있는 유닛
    private Vector2 rosterCenter;
    private float rosterWidth = 6f;
    private Vector3 placedFieldPosition; // 보유 유닛 줄을 맞춘 순간의 판 자리

    private void OnEnable()
    {
        if (battle == null || allyGrid == null || enemyGrid == null)
        {
            Debug.LogError("BattleManager나 판이 빠져 있어 배치 화면을 띄우지 않음", this);
            return;
        }

        battle.DeploymentStarted += ShowDeployment;
        battle.BattleStarted += Clear;
        battle.BattleCleared += Clear;
        if (battle.Deployment != null && battle.Flow == null)
        {
            ShowDeployment(); // 꺼져 있는 동안 시작한 배치
        }
    }

    private void OnDisable()
    {
        if (battle != null)
        {
            battle.DeploymentStarted -= ShowDeployment;
            battle.BattleStarted -= Clear;
            battle.BattleCleared -= Clear;
        }

        Clear();
    }

    // 그 자리에 서 있는 아군·적. 들고 있는 유닛은 뺀다.
    public bool TryGetViewAt(Vector2 worldPoint, out BattleUnitView view)
    {
        view = null;
        if (deployment == null)
        {
            return false;
        }

        BattleUnit unit;
        if (allyGrid.TryGetCell(worldPoint, out GridPosition cell))
        {
            unit = deployment.Grid.GetUnit(cell);
        }
        else if (enemyGrid.TryGetCell(worldPoint, out cell))
        {
            unit = battle.Enemies.Grid.GetUnit(cell);
        }
        else
        {
            unit = FindRosterUnit(worldPoint);
        }

        return unit != null && unit != liftedUnit && TryGetView(unit, out view);
    }

    public bool TryGetAllyView(string unitId, out BattleUnitView view)
    {
        for (int i = 0; i < allyViews.Count; i++)
        {
            if (allyViews[i].Unit.Id == unitId)
            {
                view = allyViews[i];
                return true;
            }
        }

        view = null;
        return false;
    }

    public void Lift(BattleUnit unit)
    {
        liftedUnit = unit;
        for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
        {
            MarkIfPlaceable(new GridPosition(GridLine.Front, lane));
            MarkIfPlaceable(new GridPosition(GridLine.Back, lane));
        }
    }

    // worldPoint: 유닛의 가운데
    public void MoveLifted(Vector2 worldPoint)
    {
        if (liftedUnit != null && TryGetView(liftedUnit, out BattleUnitView view))
        {
            Vector2 foot = worldPoint + footOffset;
            view.transform.position = new Vector3(foot.x, foot.y, LiftedZ);
        }
    }

    // 들고 있던 유닛을 지금 배치에 맞는 자리로 보낸다.
    public void PutDown()
    {
        if (liftedUnit == null)
        {
            return;
        }

        liftedUnit = null;
        ClearMarks();
        Refresh();
    }

    // 받침대나 판이 움직였을 때만 보유 유닛 줄을 다시 세운다.
    public void PlaceRoster(Vector2 worldCenter, float worldWidth)
    {
        if (worldCenter == rosterCenter && worldWidth == rosterWidth && transform.position == placedFieldPosition)
        {
            return;
        }

        rosterCenter = worldCenter;
        rosterWidth = worldWidth;
        placedFieldPosition = transform.position;
        if (deployment == null)
        {
            return;
        }

        float spacing = GetRosterSpacing();
        float scale = GetRosterScale(spacing);
        int rosterIndex = 0;
        for (int i = 0; i < deployment.Units.Count; i++)
        {
            BattleUnit unit = deployment.Units[i];
            if (deployment.Grid.TryGetPosition(unit, out _))
            {
                continue;
            }

            if (unit != liftedUnit && TryGetView(unit, out BattleUnitView view))
            {
                view.transform.position = GetFootPosition(GetRosterPosition(rosterIndex, spacing));
                view.transform.localScale = Vector3.one * scale;
            }

            rosterIndex++;
        }
    }

    private void ShowDeployment()
    {
        Clear();
        deployment = battle.Deployment;
        deployment.Changed += Refresh;
        IReadOnlyList<BattleUnit> enemies = battle.Enemies.Units;
        for (int i = 0; i < enemies.Count; i++)
        {
            battle.Enemies.Grid.TryGetPosition(enemies[i], out GridPosition cell);
            enemyViews.Add(CreateView(enemies[i], GetFootPosition(enemyGrid.GetCellPosition(cell)), unitScale));
        }

        Refresh();
    }

    private void Clear()
    {
        if (deployment == null)
        {
            return;
        }

        if (liftedUnit != null)
        {
            liftedUnit = null;
            ClearMarks();
        }

        deployment.Changed -= Refresh;
        deployment = null;
        RemoveAll(allyViews);
        RemoveAll(enemyViews);
    }

    // 배치가 바뀔 때만 부른다. 흡수로 유닛이 없어지거나 바뀔 수도 있다.
    private void Refresh()
    {
        RemoveMissingAllies();
        float spacing = GetRosterSpacing();
        float rosterScale = GetRosterScale(spacing);
        int rosterIndex = 0;
        for (int i = 0; i < deployment.Units.Count; i++)
        {
            BattleUnit unit = deployment.Units[i];
            if (deployment.Grid.TryGetPosition(unit, out GridPosition cell))
            {
                MoveTo(unit, allyGrid.GetCellPosition(cell), unitScale);
            }
            else
            {
                MoveTo(unit, GetRosterPosition(rosterIndex, spacing), rosterScale);
                rosterIndex++;
            }
        }
    }

    private void MoveTo(BattleUnit unit, Vector3 center, float scale)
    {
        if (unit == liftedUnit)
        {
            return;
        }

        Vector3 foot = GetFootPosition(center);
        if (TryGetView(unit, out BattleUnitView view))
        {
            view.transform.localScale = Vector3.one * scale;
            view.WalkTo(foot);
            return;
        }

        allyViews.Add(CreateView(unit, foot, scale));
    }

    private BattleUnitView CreateView(BattleUnit unit, Vector3 foot, float scale)
    {
        battle.TryGetBody(unit, out UnitMotionAnimator body);
        BattleUnitView view = BattleUnitView.Create(transform, Vector3.zero, statusPrefab);
        view.transform.position = foot;
        view.transform.localScale = Vector3.one * scale;
        view.Bind(unit, body);
        return view;
    }

    private void RemoveMissingAllies()
    {
        for (int i = allyViews.Count - 1; i >= 0; i--)
        {
            if (!IsOwned(allyViews[i].Unit))
            {
                Remove(allyViews[i]);
                allyViews.RemoveAt(i);
            }
        }
    }

    private bool IsOwned(BattleUnit unit)
    {
        for (int i = 0; i < deployment.Units.Count; i++)
        {
            if (deployment.Units[i] == unit)
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGetView(BattleUnit unit, out BattleUnitView view)
    {
        List<BattleUnitView> views = unit.Team == BattleTeam.Ally ? allyViews : enemyViews;
        for (int i = 0; i < views.Count; i++)
        {
            if (views[i].Unit == unit)
            {
                view = views[i];
                return true;
            }
        }

        view = null;
        return false;
    }

    private BattleUnit FindRosterUnit(Vector2 worldPoint)
    {
        float spacing = GetRosterSpacing();
        float halfSize = Mathf.Min(spacing, fullSizeSpacing) * 0.5f;
        int rosterIndex = 0;
        for (int i = 0; i < deployment.Units.Count; i++)
        {
            BattleUnit unit = deployment.Units[i];
            if (deployment.Grid.TryGetPosition(unit, out _))
            {
                continue;
            }

            Vector2 offset = worldPoint - (Vector2)GetRosterPosition(rosterIndex, spacing);
            if (Mathf.Abs(offset.x) <= halfSize && Mathf.Abs(offset.y) <= halfSize)
            {
                return unit;
            }

            rosterIndex++;
        }

        return null;
    }

    private int GetWaitingCount()
    {
        return deployment.Units.Count - deployment.DeployedUnits.Count;
    }

    private float GetRosterSpacing()
    {
        return Mathf.Min(rosterSpacing, rosterWidth / Mathf.Max(1, GetWaitingCount()));
    }

    private float GetRosterScale(float spacing)
    {
        return unitScale * Mathf.Min(1f, spacing / fullSizeSpacing);
    }

    private Vector3 GetRosterPosition(int index, float spacing)
    {
        float fromCenter = index - (GetWaitingCount() - 1) * 0.5f;
        return new Vector3(rosterCenter.x + fromCenter * spacing, rosterCenter.y, 0f);
    }

    private Vector3 GetFootPosition(Vector3 center)
    {
        return center + (Vector3)footOffset;
    }

    private void MarkIfPlaceable(GridPosition cell)
    {
        if (deployment.CanPlace(liftedUnit, cell) || deployment.CanReplace(liftedUnit, cell))
        {
            allyGrid.SetMark(cell, BattleCellMark.Selectable);
        }
    }

    private void ClearMarks()
    {
        for (int lane = 0; lane < BattleGrid.LaneCount; lane++)
        {
            allyGrid.SetMark(new GridPosition(GridLine.Front, lane), BattleCellMark.None);
            allyGrid.SetMark(new GridPosition(GridLine.Back, lane), BattleCellMark.None);
        }
    }

    private static void RemoveAll(List<BattleUnitView> views)
    {
        for (int i = 0; i < views.Count; i++)
        {
            Remove(views[i]);
        }

        views.Clear();
    }

    // Destroy는 프레임 끝에 지우므로 먼저 숨긴다. 씬이 닫힐 때는 이미 없을 수 있다.
    private static void Remove(BattleUnitView view)
    {
        if (view != null)
        {
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }
    }
}
