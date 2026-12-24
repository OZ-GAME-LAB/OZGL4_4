using System.Collections.Generic;
using UnityEngine;

public class BattleActionDirector : MonoBehaviour
{
    private const float CounterGap = 0.6f; // 공격이 맞고 나서 반격이 맞을 때까지(초)
    private const int StartingFxCapacity = 8;

    private struct PendingFx
    {
        public float Left;
        public Vector3 Position;
        public bool FaceLeft;
        public FxSheet Sheet;
    }

    [Tooltip("맞을 때마다 띄울 공통 효과")]
    [SerializeField] private FxSheet hitSheet;
    [Tooltip("직업별 기본 공격 연출")]
    [SerializeField] private UnitAttackFxTable fxTable;

    private readonly Dictionary<BattleUnit, BattleUnitView> views = new Dictionary<BattleUnit, BattleUnitView>();
    private readonly List<PendingFx> pendingFx = new List<PendingFx>(StartingFxCapacity);
    private FxPool fxPool;

    public bool HasPendingFx { get { return pendingFx.Count > 0; } }

    private void Awake()
    {
        fxPool = new GameObject("FxPool").AddComponent<FxPool>();
        fxPool.transform.SetParent(transform, false);
        if (hitSheet == null)
        {
            Debug.LogWarning("타격 효과가 비어 있어서 맞아도 효과가 안 나온다", this);
        }

        if (fxTable == null)
        {
            Debug.LogWarning("공격 연출표가 비어 있어서 기본 공격이 맞는 순간을 못 맞추고 잔상이 안 나온다", this);
        }
    }

    // 흡수로 유닛이 바뀌면 Unregister → Bind → Register 순서로 부른다.
    public void Register(BattleUnitView view)
    {
        if (view == null || view.Unit == null)
        {
            Debug.LogError("유닛이 묶이지 않은 화면은 등록할 수 없음", this);
            return;
        }

        views[view.Unit] = view;
    }

    public void Unregister(BattleUnitView view)
    {
        if (view == null || view.Unit == null)
        {
            return;
        }

        if (views.TryGetValue(view.Unit, out BattleUnitView registered) && registered == view)
        {
            views.Remove(view.Unit);
        }
    }

    public void PlayAttack(BattleUnit attacker, IReadOnlyList<AttackResult> results)
    {
        ActionFx fx = null;
        if (attacker != null && fxTable != null)
        {
            fxTable.TryGetFx(attacker.Data.UnitTypeId, out fx);
        }

        PlayAction(attacker, UnitMotion.Attack, fx, results);
    }

    public void PlaySkill(BattleUnit caster, BattleSkill skill, IReadOnlyList<AttackResult> results)
    {
        if (skill == null)
        {
            Debug.LogError("연출할 스킬이 없음(null)", this);
            return;
        }

        PlayAction(caster, UnitMotion.Skill, skill.Fx, results);
    }

    private void PlayAction(BattleUnit actor, UnitMotion motion, ActionFx fx, IReadOnlyList<AttackResult> results)
    {
        if (!TryGetView(actor, out BattleUnitView actorView))
        {
            return;
        }

        float startDelay = actorView.Character.WalkSecondsLeft;
        actorView.Character.PlayLater(motion, startDelay);
        bool hasFx = fx != null && !actorView.Character.IsEmpty;
        float hitDelay = hasFx ? fx.HitDelay : 0f;
        for (int i = 0; i < results.Count; i++)
        {
            AttackResult result = results[i];
            bool isCounter = result.Kind == AttackResultKind.Counter;
            bool isHurt = result.Kind == AttackResultKind.Damage || isCounter;
            if (!isHurt || !TryGetView(result.Target, out BattleUnitView targetView))
            {
                continue;
            }

            float delay = startDelay + (isCounter ? hitDelay + CounterGap : hitDelay);
            targetView.Character.PlayLater(result.Target.IsDead ? UnitMotion.Death : UnitMotion.Hit, delay);
            QueueFx(hitSheet, targetView.transform.position, result.Target.Team == BattleTeam.Ally, delay);
            if (hasFx && !isCounter)
            {
                QueueTargetFx(fx, targetView, actor.Team == BattleTeam.Enemy, delay);
            }
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        for (int i = pendingFx.Count - 1; i >= 0; i--)
        {
            PendingFx fx = pendingFx[i];
            fx.Left -= deltaTime;
            if (fx.Left > 0f)
            {
                pendingFx[i] = fx;
                continue;
            }

            fxPool.Play(fx.Sheet, fx.Position, fx.FaceLeft);
            pendingFx.RemoveAt(i);
        }
    }

    private bool TryGetView(BattleUnit unit, out BattleUnitView view)
    {
        view = null;
        if (unit != null)
        {
            views.TryGetValue(unit, out view);
        }

        if (view != null && view.Unit == unit)
        {
            return true;
        }

        Debug.LogError($"등록되지 않은 유닛이라 연출을 건너뜀: {unit?.Team} ID {unit?.Id}", this);
        view = null;
        return false;
    }

    private void QueueTargetFx(ActionFx fx, BattleUnitView target, bool faceLeft, float hitDelay)
    {
        if (fx.TargetFx == null)
        {
            return;
        }

        Vector2 offset = fx.TargetFxOffset;
        if (faceLeft)
        {
            offset.x = -offset.x;
        }

        QueueFx(fx.TargetFx, target.transform.position + (Vector3)offset, faceLeft, Mathf.Max(0f, hitDelay - fx.TargetFxLead));
    }

    private void QueueFx(FxSheet sheet, Vector3 position, bool faceLeft, float delay)
    {
        if (sheet == null)
        {
            return;
        }

        pendingFx.Add(new PendingFx { Left = delay, Position = position, FaceLeft = faceLeft, Sheet = sheet });
    }
}
