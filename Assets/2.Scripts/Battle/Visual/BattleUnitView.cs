using UnityEngine;

public class BattleUnitView : MonoBehaviour
{
    private UnitCharacter character;
    private UnitStatusView statusView;
    private UnitBodyFx bodyFx;
    private BattleUnit unit;
    private BattleUnitViewModel model;
    private bool needsBodyFxRefresh;

    public UnitCharacter Character { get { return character; } }
    public BattleUnit Unit { get { return unit; } }
    public BattleUnitViewModel Model { get { return model; } }

    // 맞는 순간을 기다리느라 바뀐 값을 아직 안 보여 주고 있으면 true
    public bool IsStatusHeld { get { return statusView != null && statusView.IsHeld; } }

    public static BattleUnitView Create(Transform parent, Vector3 localFootPosition, UnitStatusView statusPrefab)
    {
        BattleUnitView view = new GameObject("UnitView").AddComponent<BattleUnitView>();
        view.transform.SetParent(parent, false);
        view.transform.localPosition = localFootPosition;
        view.character = UnitCharacter.Create(view.transform);
        view.character.CorpseFinished += view.Hide;
        view.bodyFx = UnitBodyFx.Create(view.transform);
        if (statusPrefab != null)
        {
            view.statusView = Instantiate(statusPrefab, view.transform, false);
        }

        return view;
    }

    public void Bind(BattleUnit newUnit, UnitMotionAnimator bodyPrefab)
    {
        if (newUnit == null)
        {
            Debug.LogError("묶을 유닛이 없음(null)", this);
            return;
        }

        if (newUnit == unit)
        {
            return;
        }

        Unbind();
        unit = newUnit;
        model = new BattleUnitViewModel(newUnit);
        name = $"UnitView_{newUnit.Team}_{newUnit.Data.UnitTypeId}";
        if (statusView != null)
        {
            statusView.Bind(model);
        }

        character.Show(bodyPrefab, newUnit.Team == BattleTeam.Enemy);
        model.Changed += OnModelChanged;
        OnModelChanged();
    }

    public void WalkTo(Vector3 footPosition)
    {
        Vector3 previous = transform.position;
        transform.position = footPosition;
        character.WalkFrom(previous);
    }

    public void Unbind()
    {
        if (statusView != null)
        {
            statusView.Unbind();
        }

        if (model != null)
        {
            model.Changed -= OnModelChanged;
            model.Dispose();
            model = null;
        }

        unit = null;
        needsBodyFxRefresh = false;
        if (bodyFx != null)
        {
            bodyFx.Clear();
        }
    }

    public void SetSelection(UnitSelectionMark mark)
    {
        if (statusView != null)
        {
            statusView.SetSelection(mark);
        }
    }

    public void ShowExpectedDamage(int damage)
    {
        if (statusView != null)
        {
            statusView.ShowExpectedDamage(damage);
        }
    }

    public void HideExpectedDamage()
    {
        if (statusView != null)
        {
            statusView.HideExpectedDamage();
        }
    }

    public void HoldStatus()
    {
        if (statusView != null)
        {
            statusView.Hold();
        }
    }

    public void ReleaseStatus()
    {
        if (statusView != null)
        {
            statusView.Release();
        }
    }

    private void OnModelChanged()
    {
        character.SetLoop(model.LoopMotion);
        needsBodyFxRefresh = true;
    }

    // 상태는 스킬을 쓰는 순간 걸리지만, 몸 효과는 맞는 순간에 맞춰 띄운다.
    private void LateUpdate()
    {
        if (!needsBodyFxRefresh || IsStatusHeld)
        {
            return;
        }

        needsBodyFxRefresh = false;
        StatusEffect effect = model.IsDead ? null : model.BodyEffect;
        character.SetStopped(effect != null && effect.StopsMotion);
        bodyFx.Show(effect);
    }

    private void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (character != null)
        {
            character.CorpseFinished -= Hide;
        }

        Unbind();
    }
}
