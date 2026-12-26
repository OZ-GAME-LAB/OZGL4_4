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

    // 맞는 순간에 숫자를 띄우고 체력 표시를 바꾼다.
    private struct PendingHit
    {
        public float Left;
        public BattleUnitView Target;
        public int Amount;
        public FloatingNumberKind Kind;
    }

    [Tooltip("맞을 때마다 띄울 공통 효과")]
    [SerializeField] private FxSheet hitSheet;
    [Tooltip("직업별 기본 공격 연출")]
    [SerializeField] private UnitAttackFxTable fxTable;
    [Tooltip("피해·쉴드 숫자")]
    [SerializeField] private FloatingNumber numberPrefab;

    private readonly Dictionary<BattleUnit, BattleUnitView> views = new Dictionary<BattleUnit, BattleUnitView>();
    private readonly List<PendingFx> pendingFx = new List<PendingFx>(StartingFxCapacity);
    private readonly List<PendingHit> pendingHits = new List<PendingHit>(StartingFxCapacity);
    private FxPool fxPool;
    private FloatingNumberPool numberPool;

    // 이미 뜬 숫자가 사라지는 것은 기다리지 않는다.
    public bool HasPendingFx { get { return pendingFx.Count > 0 || pendingHits.Count > 0; } }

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

        if (numberPrefab == null)
        {
            Debug.LogWarning("숫자 프리팹이 비어 있어서 피해 숫자가 안 나온다", this);
        }
        else
        {
            numberPool = FloatingNumberPool.Create(transform, numberPrefab);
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

    // 전투 화면을 치울 때 아직 안 나온 효과와 떠 있는 숫자를 없앤다.
    public void Clear()
    {
        pendingFx.Clear();
        for (int i = 0; i < pendingHits.Count; i++)
        {
            ReleaseStatus(pendingHits[i].Target);
        }

        pendingHits.Clear();
        if (numberPool != null)
        {
            numberPool.StopAll();
        }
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
            bool isShield = result.Kind == AttackResultKind.Shield;
            if ((!isHurt && !isShield) || !TryGetView(result.Target, out BattleUnitView targetView))
            {
                continue;
            }

            float delay = startDelay + (isCounter ? hitDelay + CounterGap : hitDelay);
            QueueHit(result, targetView, delay);
            if (isShield)
            {
                continue;
            }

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
        PlayDueFx(deltaTime);
        PlayDueHits(deltaTime);
    }

    private void PlayDueFx(float deltaTime)
    {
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

    private void PlayDueHits(float deltaTime)
    {
        for (int i = pendingHits.Count - 1; i >= 0; i--)
        {
            PendingHit hit = pendingHits[i];
            hit.Left -= deltaTime;
            if (hit.Left > 0f)
            {
                pendingHits[i] = hit;
                continue;
            }

            pendingHits.RemoveAt(i);
            ShowHit(hit);
        }
    }

    private void ShowHit(PendingHit hit)
    {
        if (hit.Target == null)
        {
            return; // 기다리는 동안 사라진 유닛
        }

        hit.Target.ReleaseStatus();
        if (numberPool != null)
        {
            numberPool.Play(hit.Amount, hit.Kind, hit.Target.transform.position);
        }
    }

    private static void ReleaseStatus(BattleUnitView view)
    {
        if (view != null)
        {
            view.ReleaseStatus();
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

    private void QueueHit(AttackResult result, BattleUnitView target, float delay)
    {
        FloatingNumberKind kind = FloatingNumberKind.Damage;
        if (result.Kind == AttackResultKind.Shield)
        {
            kind = FloatingNumberKind.Shield;
        }
        else if (result.IsCritical)
        {
            kind = FloatingNumberKind.Critical;
        }

        target.HoldStatus();
        pendingHits.Add(new PendingHit { Left = delay, Target = target, Amount = result.Amount, Kind = kind });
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
