using System;
using UnityEngine;

/// <summary>
/// 유닛 네모 위에 체력바, 쉴드바, 공격력을 그리는 확인용 뷰. 뷰모델이 바뀜을 알리면 다시 그린다.
/// 진짜 화면을 만들면 지운다.
/// </summary>
public class UnitHudView
{
    // 유닛 네모 안쪽 좌표(네모 크기 = 1) 기준
    private const float BarWidth = 1f;
    private const float BarHeight = 0.12f;
    private const float BarY = 0.6f;
    private const float ShieldBarHeight = 0.05f;
    private const float ShieldBarY = BarY - (BarHeight + ShieldBarHeight) * 0.5f;
    private const float AttackTextY = 0.82f;

    private static readonly Color barBackColor = new Color(0.15f, 0.15f, 0.15f);
    private static readonly Color healthyColor = new Color(0.35f, 0.9f, 0.35f);
    private static readonly Color hurtColor = new Color(1f, 0.85f, 0.2f);
    private static readonly Color dangerColor = new Color(1f, 0.25f, 0.2f);
    private static readonly Color shieldColor = new Color(0.45f, 0.8f, 1f);

    private readonly SpriteRenderer healthFill;
    private readonly SpriteRenderer shieldFill;
    private readonly TextMesh healthText;
    private readonly TextMesh attackText;
    private readonly Action redrawHandler; // 구독·해제에 같은 대리자를 쓰려고 한 번만 만든다.

    private BattleUnitViewModel model;

    // 마지막으로 그린 값. 같으면 글자를 다시 만들지 않는다.
    private int shownHealth = -1;
    private int shownMaxHealth = -1;
    private int shownShield = -1;
    private int shownAttack = -1;

    public UnitHudView(DummyShapes shapes, Transform unitBox)
    {
        shapes.CreateBox(unitBox, new Vector3(0f, BarY, 0f), barBackColor, new Vector2(BarWidth, BarHeight), 3);
        healthFill = shapes.CreateBox(unitBox, new Vector3(0f, BarY, 0f), healthyColor, new Vector2(BarWidth, BarHeight), 4);
        shieldFill = shapes.CreateBox(unitBox, new Vector3(0f, ShieldBarY, 0f), shieldColor, new Vector2(BarWidth, ShieldBarHeight), 4);
        healthText = shapes.CreateText(unitBox, new Vector3(0f, BarY, 0f), 0.022f, Color.white, 5);
        attackText = shapes.CreateText(unitBox, new Vector3(0f, AttackTextY, 0f), 0.03f, Color.white, 5);
        redrawHandler = Redraw;
    }

    public void Bind(BattleUnitViewModel newModel)
    {
        Unbind();
        model = newModel;
        if (model == null)
        {
            return;
        }

        model.Changed += redrawHandler;
        shownHealth = shownMaxHealth = shownShield = shownAttack = -1; // 새 유닛이면 전부 다시 그린다.
        Redraw();
    }

    public void Unbind()
    {
        if (model != null)
        {
            model.Changed -= redrawHandler;
            model = null;
        }
    }

    private void Redraw()
    {
        if (model.CurrentHealth != shownHealth || model.MaxHealth != shownMaxHealth)
        {
            shownHealth = model.CurrentHealth;
            shownMaxHealth = model.MaxHealth;
            float ratio = model.HealthRatio;
            SetFill(healthFill, ratio, BarHeight);
            healthFill.color = ratio > 0.5f ? healthyColor : (ratio > 0.25f ? hurtColor : dangerColor);
            healthText.text = $"{shownHealth}/{shownMaxHealth}";
        }

        if (model.Shield != shownShield)
        {
            shownShield = model.Shield;
            float shieldRatio = model.MaxHealth > 0 ? Mathf.Clamp01((float)shownShield / model.MaxHealth) : 0f;
            shieldFill.gameObject.SetActive(shownShield > 0);
            SetFill(shieldFill, shieldRatio, ShieldBarHeight);
        }

        if (model.Attack != shownAttack)
        {
            shownAttack = model.Attack;
            attackText.text = $"공격 {shownAttack}";
        }
    }

    // 왼쪽 끝을 고정하고 오른쪽으로 줄어들게 한다.
    private static void SetFill(SpriteRenderer fill, float ratio, float height)
    {
        Transform fillTransform = fill.transform;
        fillTransform.localScale = new Vector3(BarWidth * ratio, height, 1f);
        Vector3 position = fillTransform.localPosition;
        position.x = -BarWidth * (1f - ratio) * 0.5f;
        fillTransform.localPosition = position;
    }
}
