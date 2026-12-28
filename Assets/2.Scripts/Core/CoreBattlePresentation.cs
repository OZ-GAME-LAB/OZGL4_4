using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class CoreBattlePresentation : IDisposable
{
    private const float MoveDuration = 0.23f;
    private const float ImpactDelay = 0.16f;
    private const float ReactionHold = 0.24f;
    private const float MotionTimeout = 1.5f;

    private sealed class UnitView
    {
        internal readonly Transform Root;
        internal readonly UnitMotionAnimator Motion;
        internal readonly UnitStatusView Hud;
        internal readonly BattleUnitViewModel Model;
        internal GridPosition From;
        internal GridPosition Position;
        internal float MoveStarted;
        internal float HideAfterDeath;

        internal UnitView(Transform root, UnitMotionAnimator motion, UnitStatusView hud, BattleUnit unit, GridPosition position)
        {
            Root = root;
            Motion = motion;
            Hud = hud;
            Model = new BattleUnitViewModel(unit);
            Hud.Bind(Model);
            From = Position = position;
        }
    }

    private readonly Dictionary<BattleUnit, UnitView> views = new();
    private readonly List<AttackResult> reactions = new();
    private readonly Camera camera;
    private readonly float depth;
    private readonly GameObject root;
    private readonly BattleGrid allies;
    private readonly BattleGrid enemies;
    private readonly CoreSoundEffects sounds;
    private UnitView queuedActor;
    private UnitView attackingView;
    private UnitMotion queuedMotion;
    private float attackAt;
    private float impactAt;
    private float holdUntil;
    private float animationTimeout;

    internal CoreBattlePresentation(Transform parent, Camera camera, float depth, BattleDeployment deployment,
        EnemyParty enemyParty, Func<BattleUnit, GameObject> defaultPrefabFor, UnitStatusView hudPrefab,
        CoreSoundEffects sounds)
    {
        this.camera = camera;
        this.depth = depth;
        this.sounds = sounds;
        allies = deployment.Grid;
        enemies = enemyParty.Grid;
        root = new GameObject("Core battle units");
        root.transform.SetParent(parent, false);
        AddTeam(deployment.DeployedUnits, allies, defaultPrefabFor, hudPrefab);
        AddTeam(enemyParty.Units, enemies, defaultPrefabFor, hudPrefab, enemyParty);
    }

    internal bool IsBusy
    {
        get
        {
            float now = Time.unscaledTime;
            if (now < holdUntil || queuedActor != null || reactions.Count > 0) return true;
            if (now >= animationTimeout) return false;

            foreach (UnitView view in views.Values)
            {
                if (view.Motion.IsBusy) return true;
            }
            return false;
        }
    }

    private void AddTeam(IReadOnlyList<BattleUnit> units, BattleGrid grid, Func<BattleUnit, GameObject> defaultPrefabFor,
        UnitStatusView hudPrefab, EnemyParty enemyParty = null)
    {
        foreach (BattleUnit unit in units)
        {
            if (!grid.TryGetPosition(unit, out GridPosition position)) continue;

            GameObject prefab = defaultPrefabFor(unit);
            bool tintDefaultBody = enemyParty != null;
            if (enemyParty != null && enemyParty.TryGetBody(unit, out UnitMotionAnimator enemyBody))
            {
                prefab = enemyBody.gameObject;
                tintDefaultBody = false;
            }

            var group = new GameObject($"{unit.Team} · {unit.Data.DisplayName}");
            group.transform.SetParent(root.transform, false);
            GameObject body = UnityEngine.Object.Instantiate(prefab, group.transform, false);
            UnitMotionAnimator motion = body.GetComponentInChildren<UnitMotionAnimator>();
            Animator animator = body.GetComponentInChildren<Animator>();
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (unit.Team == BattleTeam.Enemy)
            {
                motion.LookLeft();
            }
            else
            {
                motion.LookRight();
            }
            if (tintDefaultBody)
            {
                foreach (SpriteRenderer sprite in body.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sprite.color *= new Color(1f, 0.72f, 0.68f);
                }
            }

            UnitStatusView hud = UnityEngine.Object.Instantiate(hudPrefab, group.transform, false);
            hud.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            views.Add(unit, new UnitView(group.transform, motion, hud, unit, position));
        }
    }

    internal void AnimateMovement()
    {
        float now = Time.unscaledTime;
        foreach (var (unit, view) in views)
        {
            BattleGrid grid = unit.Team == BattleTeam.Ally ? allies : enemies;
            if (!grid.TryGetPosition(unit, out GridPosition position) || view.Position == position) continue;

            view.From = view.Position;
            view.Position = position;
            view.MoveStarted = now;
            view.Motion.Play(UnitMotion.Move);
            holdUntil = now + MoveDuration;
        }
    }

    internal void AnimateAction(BattleUnit actor, UnitMotion motion, IReadOnlyList<AttackResult> results)
    {
        if (!views.TryGetValue(actor, out UnitView view)) return;

        float now = Time.unscaledTime;
        queuedActor = attackingView = view;
        queuedMotion = motion;
        attackAt = view.From == view.Position ? now : Mathf.Max(now, view.MoveStarted + MoveDuration);
        impactAt = attackAt + ImpactDelay;
        holdUntil = impactAt + ReactionHold;
        animationTimeout = impactAt + MotionTimeout;
        reactions.Clear();
        foreach (AttackResult result in results)
        {
            if (result.Kind is AttackResultKind.Damage or AttackResultKind.Counter)
            {
                reactions.Add(result);
            }
        }
        PlayScheduledMotions(now);
    }

    private void PlayScheduledMotions(float now)
    {
        if (queuedActor != null && now >= attackAt)
        {
            queuedActor.Motion.Play(queuedMotion);
            if (queuedMotion == UnitMotion.Attack || reactions.Count > 0) sounds?.Play(CoreSound.Attack);
            queuedActor = null;
        }
        if (now < impactAt) return;

        bool playedReaction = false;
        for (int i = reactions.Count - 1; i >= 0; i--)
        {
            BattleUnit target = reactions[i].Target;
            if (views.TryGetValue(target, out UnitView defender))
            {
                // Let the attack show before a counter can replace its animation.
                if (defender == attackingView && defender.Motion.IsBusy && now < animationTimeout) continue;

                defender.Motion.Play(target.IsDead ? UnitMotion.Death : UnitMotion.Hit);
                playedReaction = true;
                if (target.IsDead) defender.HideAfterDeath = now + MotionTimeout;
                if (defender == attackingView) animationTimeout = now + MotionTimeout;
                holdUntil = Mathf.Max(holdUntil, now + ReactionHold);
            }
            reactions.RemoveAt(i);
        }
        if (playedReaction) sounds?.Play(CoreSound.Impact);
    }

    internal void Update(Rect allyArea, Rect enemyArea, BattleUnit selected, bool visible)
    {
        if (root.activeSelf != visible) root.SetActive(visible);
        if (!visible) return;

        float now = Time.unscaledTime;
        float unitsPerPixel = 2f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight);
        foreach (var (unit, view) in views)
        {
            if (!view.Root.gameObject.activeSelf) continue;
            if (view.HideAfterDeath > 0f && (!view.Motion.IsBusy || now >= view.HideAfterDeath))
            {
                view.Root.gameObject.SetActive(false);
                continue;
            }

            Rect area = unit.Team == BattleTeam.Ally ? allyArea : enemyArea;
            Rect cell = CellFor(area, unit.Team, view.Position);
            Vector2 foot = Foot(cell);
            if (view.From != view.Position)
            {
                float progress = Mathf.Clamp01((now - view.MoveStarted) / MoveDuration);
                foot = Vector2.Lerp(Foot(CellFor(area, unit.Team, view.From)), foot, Mathf.SmoothStep(0f, 1f, progress));
                if (progress >= 1f)
                {
                    view.From = view.Position;
                    view.Motion.Play(UnitMotion.Idle);
                }
            }

            float pixels = Mathf.Max(10f, Mathf.Min(cell.width * 0.68f, cell.height - 24f));
            view.Root.localScale = Vector3.one * (pixels * unitsPerPixel / 1.6f);
            view.Root.position = camera.ScreenToWorldPoint(new Vector3(foot.x, Screen.height - foot.y,
                depth - view.Position.Lane * 0.02f));
            view.Hud.SetSelection(unit == selected && !unit.IsDead
                ? (unit.Team == BattleTeam.Ally ? UnitSelectionMark.Ally : UnitSelectionMark.Enemy)
                : UnitSelectionMark.None);
        }
        PlayScheduledMotions(now);
    }

    private static Vector2 Foot(Rect cell) => new(cell.center.x, cell.yMax - 27f);

    private static Rect CellFor(Rect area, BattleTeam team, GridPosition position)
    {
        int column = team == BattleTeam.Ally ? BattleGrid.LineCount - 1 - (int)position.Line : (int)position.Line;
        return CellBounds(area, column, position.Lane);
    }

    internal static Rect CellBounds(Rect area, int column, int lane)
    {
        float columnWidth = (area.width - 24f) / BattleGrid.LineCount;
        float rowHeight = (area.height - 57f) / BattleGrid.LaneCount;
        return new Rect(area.x + 8f + column * (columnWidth + 8f), area.y + 49f + lane * rowHeight,
            columnWidth, rowHeight - 4f);
    }

    public void Dispose()
    {
        foreach (UnitView view in views.Values)
        {
            if (view.Hud != null) view.Hud.Unbind();
            view.Model.Dispose();
        }
        if (root != null)
        {
            root.SetActive(false);
            UnityEngine.Object.Destroy(root);
        }
    }
}
