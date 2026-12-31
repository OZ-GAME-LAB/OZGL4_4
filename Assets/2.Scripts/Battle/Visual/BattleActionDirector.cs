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

    private struct PendingShot
    {
        public float Left;
        public FxSheet Sheet;
        public Vector3 From;
        public Vector3 To;
        public float Seconds;
    }

    // 투사체 하나가 맞힐 대상들. 가운데를 겨눠 가장 먼 대상까지 난다.
    private struct ShotAim
    {
        private Vector3 hitPointSum;

        public Vector3 From;
        public int TargetCount { get; private set; }
        public float FarthestDistance { get; private set; }
        public Vector3 Center { get { return hitPointSum / TargetCount; } }

        // 출발점에서 대상까지 거리를 돌려준다.
        public float AddTarget(Vector3 hitPoint)
        {
            float distance = Vector3.Distance(From, hitPoint);
            FarthestDistance = Mathf.Max(FarthestDistance, distance);
            hitPointSum += hitPoint;
            TargetCount++;
            return distance;
        }
    }

    // 숨겨 둔 유닛을 보여 줄 때
    private struct PendingReveal
    {
        public float Left;
        public BattleUnitView Target;
    }

    // 맞는 순간의 세기
    private struct HitImpact
    {
        public float StopSeconds;
        public float ShakeStrength;
    }

    // 맞는 순간에 숫자를 띄우고 체력 표시를 바꾼다.
    private struct PendingHit
    {
        public float Left;
        public BattleUnitView Target;
        public bool IsDismissal; // 맞지 않고 치워지는 유닛이라 체력 표시만 바꾼다.
        public int Amount;
        public FloatingNumberKind Kind;
        public HitImpact Impact;
    }

    [Tooltip("맞을 때마다 띄울 공통 효과")]
    [SerializeField] private FxSheet hitSheet;
    [Tooltip("치명타일 때 공통 효과 대신 띄울 효과")]
    [SerializeField] private FxSheet criticalSheet;
    [Tooltip("아군이 쓰러져 사라질 때")]
    [SerializeField] private FxSheet allyDefeatSheet;
    [Tooltip("적이 쓰러져 사라질 때")]
    [SerializeField] private FxSheet enemyDefeatSheet;
    [Tooltip("직업별 기본 공격 연출")]
    [SerializeField] private UnitAttackFxTable fxTable;
    [Tooltip("피해·쉴드 숫자")]
    [SerializeField] private FloatingNumber numberPrefab;

    [Header("맞는 순간")]
    [Tooltip("맞은 유닛을 잠깐 덮는 재질")]
    [SerializeField] private Material flashMaterial;
    [Min(0f)]
    [SerializeField] private float flashSeconds = 0.09f;
    [Tooltip("치명타일 때 더 멈칫하는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float criticalStopSeconds = 0.06f;
    [SerializeField] private BattleCameraShake cameraShake;
    [Tooltip("치명타일 때 화면이 적어도 이만큼 흔들린다(월드 단위)")]
    [Min(0f)]
    [SerializeField] private float criticalShakeStrength = 0.13f;

    private readonly Dictionary<BattleUnit, BattleUnitView> views = new Dictionary<BattleUnit, BattleUnitView>();
    private readonly List<PendingFx> pendingFx = new List<PendingFx>(StartingFxCapacity);
    private readonly List<PendingShot> pendingShots = new List<PendingShot>(StartingFxCapacity);
    private readonly List<PendingHit> pendingHits = new List<PendingHit>(StartingFxCapacity);
    private readonly List<PendingReveal> pendingReveals = new List<PendingReveal>();
    private float minSecondsLeft;
    private float hitStopLeft;
    private FxPool fxPool;
    private FloatingNumberPool numberPool;

    // 이미 뜬 숫자가 사라지는 것은 기다리지 않는다.
    public bool HasPendingFx
    {
        get
        {
            bool isWaitingForFx = minSecondsLeft > 0f || hitStopLeft > 0f || pendingFx.Count > 0 || pendingShots.Count > 0;
            return isWaitingForFx || pendingHits.Count > 0 || pendingReveals.Count > 0;
        }
    }

    private void Awake()
    {
        fxPool = new GameObject("FxPool").AddComponent<FxPool>();
        fxPool.transform.SetParent(transform, false);
        if (hitSheet == null)
        {
            Debug.LogWarning("타격 효과가 비어 있어서 맞아도 효과가 안 나온다", this);
        }

        if (criticalSheet == null || allyDefeatSheet == null || enemyDefeatSheet == null)
        {
            Debug.LogWarning("치명타·쓰러짐 효과 중에 빈 칸이 있어서 그 효과가 안 나온다", this);
        }

        if (fxTable == null)
        {
            Debug.LogWarning("공격 연출표가 비어 있어서 기본 공격이 맞는 순간을 못 맞추고 잔상이 안 나온다", this);
        }

        if (flashMaterial == null)
        {
            Debug.LogWarning("번쩍임 재질이 비어 있어서 맞아도 몸이 번쩍이지 않는다", this);
        }

        if (cameraShake == null)
        {
            Debug.LogWarning("화면 흔들림이 비어 있어서 세게 맞아도 화면이 흔들리지 않는다", this);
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

    // 전투 화면을 치울 때 기다리는 것과 떠 있는 것을 모두 없앤다.
    public void Clear()
    {
        minSecondsLeft = 0f;
        EndHitStop();
        if (cameraShake != null)
        {
            cameraShake.Stop();
        }

        pendingFx.Clear();
        pendingShots.Clear();
        pendingReveals.Clear();
        if (fxPool != null)
        {
            fxPool.StopAll();
        }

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

    // 연출이 비어 있으면 기본 동작만 튼다.
    private void PlayAction(BattleUnit actor, UnitMotion defaultMotion, ActionFx fx, IReadOnlyList<AttackResult> results)
    {
        if (!TryGetView(actor, out BattleUnitView actorView))
        {
            return;
        }

        bool isFacingLeft = actor.Team == BattleTeam.Enemy;
        float startDelay = actorView.Character.WalkSecondsLeft;
        actorView.Character.PlayLater(fx != null ? fx.Motion : defaultMotion, startDelay);
        if (fx == null || actorView.Character.IsEmpty)
        {
            QueueResults(results, null, default, isFacingLeft, startDelay);
            return;
        }

        minSecondsLeft = Mathf.Max(minSecondsLeft, startDelay + fx.MinSeconds);
        QueueFx(fx.CasterFx, GetFxPosition(actorView, fx.CasterFxOffset, isFacingLeft), isFacingLeft, startDelay + fx.CasterFxDelay);
        ShotAim aim = new ShotAim { From = GetFxPosition(actorView, fx.LaunchOffset, isFacingLeft) };
        QueueResults(results, fx, aim, isFacingLeft, startDelay + fx.HitDelay);
    }

    // actionDelay: 맞는 순간까지. 투사체가 있으면 쏘는 순간까지
    private void QueueResults(IReadOnlyList<AttackResult> results, ActionFx fx, ShotAim aim, bool isFacingLeft, float actionDelay)
    {
        float hitDelay = actionDelay;
        int targetCount = 0;
        for (int i = 0; i < results.Count; i++)
        {
            AttackResult result = results[i];
            if (!IsShownResult(result.Kind) || !TryGetView(result.Target, out BattleUnitView targetView))
            {
                continue;
            }

            if (result.Kind == AttackResultKind.Dismissed)
            {
                targetView.HoldStatus();
                pendingHits.Add(new PendingHit { Left = hitDelay, Target = targetView, IsDismissal = true });
                PlayDeath(targetView, hitDelay);
                continue;
            }

            if (result.Kind == AttackResultKind.Summoned)
            {
                pendingReveals.Add(new PendingReveal { Left = hitDelay, Target = targetView });
                if (fx != null)
                {
                    QueueTargetFx(fx, targetView, isFacingLeft, hitDelay);
                }

                continue;
            }

            if (result.Kind == AttackResultKind.Counter)
            {
                QueueResult(result, targetView, null, isFacingLeft, hitDelay + CounterGap, default); // 반격은 공통 불꽃만
                continue;
            }

            HitImpact impact = default;
            if (fx != null)
            {
                if (targetCount == 0)
                {
                    impact = new HitImpact { StopSeconds = fx.HitStopSeconds, ShakeStrength = fx.ShakeStrength };
                }

                hitDelay = actionDelay + fx.TargetInterval * targetCount;
                targetCount++;
                if (fx.Projectile != null)
                {
                    hitDelay += aim.AddTarget(targetView.transform.position + Vector3.up * fx.HitHeight) / fx.ProjectileSpeed;
                }
            }

            QueueResult(result, targetView, fx, isFacingLeft, hitDelay, impact);
        }

        if (aim.TargetCount > 0)
        {
            QueueShot(fx, aim, actionDelay);
        }
    }

    private void QueueResult(AttackResult result, BattleUnitView target, ActionFx fx, bool isFacingLeft, float delay, HitImpact impact)
    {
        QueueHit(result, target, delay, impact);
        if (fx != null)
        {
            QueueTargetFx(fx, target, isFacingLeft, delay);
        }

        if (result.Kind == AttackResultKind.Shield)
        {
            return;
        }

        if (result.Target.IsDead)
        {
            PlayDeath(target, delay);
        }
        else
        {
            target.Character.PlayLater(UnitMotion.Hit, delay);
        }

        if (fx == null || !fx.HidesHitSpark)
        {
            QueueFx(result.IsCritical ? criticalSheet : hitSheet, target.transform.position, result.Target.Team == BattleTeam.Ally, delay);
        }
    }

    // 몸이 갑자기 없어지지 않게, 사라지는 순간에 효과로 덮는다.
    private void PlayDeath(BattleUnitView target, float delay)
    {
        target.Character.PlayLater(UnitMotion.Death, delay);
        FxSheet sheet = target.Unit.Team == BattleTeam.Ally ? allyDefeatSheet : enemyDefeatSheet;
        QueueFx(sheet, target.transform.position, false, delay + UnitCharacter.CorpseSeconds);
    }

    private static bool IsShownResult(AttackResultKind kind)
    {
        return kind != AttackResultKind.Stance && kind != AttackResultKind.StatusApplied;
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (hitStopLeft > 0f)
        {
            hitStopLeft -= deltaTime;
            if (hitStopLeft > 0f)
            {
                return;
            }

            EndHitStop();
        }

        minSecondsLeft = Mathf.Max(0f, minSecondsLeft - deltaTime);
        PlayDueFx(deltaTime);
        LaunchDueShots(deltaTime);
        PlayDueHits(deltaTime);
        RevealDueUnits(deltaTime);
    }

    private void RevealDueUnits(float deltaTime)
    {
        for (int i = pendingReveals.Count - 1; i >= 0; i--)
        {
            PendingReveal reveal = pendingReveals[i];
            reveal.Left -= deltaTime;
            if (reveal.Left > 0f)
            {
                pendingReveals[i] = reveal;
                continue;
            }

            pendingReveals.RemoveAt(i);
            if (reveal.Target != null)
            {
                reveal.Target.gameObject.SetActive(true);
                reveal.Target.Character.PlayLater(UnitMotion.Appear, 0f);
            }
        }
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

    private void LaunchDueShots(float deltaTime)
    {
        for (int i = pendingShots.Count - 1; i >= 0; i--)
        {
            PendingShot shot = pendingShots[i];
            shot.Left -= deltaTime;
            if (shot.Left > 0f)
            {
                pendingShots[i] = shot;
                continue;
            }

            fxPool.Launch(shot.Sheet, shot.From, shot.To, shot.Seconds);
            pendingShots.RemoveAt(i);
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
        if (hit.IsDismissal)
        {
            return;
        }

        BeginHitStop(hit.Impact.StopSeconds);
        if (cameraShake != null)
        {
            cameraShake.Play(hit.Impact.ShakeStrength);
        }

        if (hit.Kind != FloatingNumberKind.Shield && flashMaterial != null)
        {
            hit.Target.Character.Flash(flashMaterial, flashSeconds);
        }

        if (numberPool != null)
        {
            numberPool.Play(hit.Amount, hit.Kind, hit.Target.transform.position);
        }
    }

    // 게임 시간 배율은 배속 버튼이 쓰므로, 유닛들과 이 지휘만 멈춘다. 떠 있는 효과와 숫자는 계속 움직인다.
    private void BeginHitStop(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        hitStopLeft = Mathf.Max(hitStopLeft, seconds);
        SetCharactersPaused(true);
    }

    private void EndHitStop()
    {
        hitStopLeft = 0f;
        SetCharactersPaused(false);
    }

    private void SetCharactersPaused(bool isPaused)
    {
        foreach (BattleUnitView view in views.Values)
        {
            if (view != null && view.Character != null)
            {
                view.Character.SetPaused(isPaused);
            }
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

        QueueFx(fx.TargetFx, GetFxPosition(target, fx.TargetFxOffset, faceLeft), faceLeft, Mathf.Max(0f, hitDelay - fx.TargetFxLead));
    }

    private void QueueShot(ActionFx fx, ShotAim aim, float delay)
    {
        float distance = aim.FarthestDistance + fx.FlyPastDistance;
        pendingShots.Add(new PendingShot
        {
            Left = delay,
            Sheet = fx.Projectile,
            From = aim.From,
            To = aim.From + (aim.Center - aim.From).normalized * distance,
            Seconds = distance / fx.ProjectileSpeed
        });
    }

    private static Vector3 GetFxPosition(BattleUnitView view, Vector2 offset, bool faceLeft)
    {
        if (faceLeft)
        {
            offset.x = -offset.x;
        }

        return view.transform.position + (Vector3)offset;
    }

    private void QueueHit(AttackResult result, BattleUnitView target, float delay, HitImpact impact)
    {
        FloatingNumberKind kind = FloatingNumberKind.Damage;
        if (result.Kind == AttackResultKind.Shield)
        {
            kind = FloatingNumberKind.Shield;
        }
        else if (result.IsCritical)
        {
            kind = FloatingNumberKind.Critical;
            impact.StopSeconds += criticalStopSeconds;
            impact.ShakeStrength = Mathf.Max(impact.ShakeStrength, criticalShakeStrength);
        }

        target.HoldStatus();
        pendingHits.Add(new PendingHit { Left = delay, Target = target, Amount = result.Amount, Kind = kind, Impact = impact });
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
