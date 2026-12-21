using System;
using System.Text;
using UnityEngine;

/// <summary>
/// 마우스를 올린 유닛 옆에 띄우는 상세 스탯 판. 판 하나를 옮겨 가며 같이 쓴다.
/// 보이는 동안 유닛 값이 바뀌면 바로 다시 그린다. 진짜 화면을 만들면 지운다.
/// </summary>
public class UnitStatPanelView
{
    private const float Width = 1.9f;
    private const float Height = 2.5f;
    private const float Gap = 0.15f;        // 유닛 네모와 판 사이
    private const float Padding = 0.15f;

    private static readonly Color backColor = new Color(0.08f, 0.1f, 0.14f, 0.92f);

    private readonly Transform root;
    private readonly TextMesh text;
    private readonly Camera viewCamera;
    private readonly Action redrawHandler; // 구독·해제에 같은 대리자를 쓰려고 한 번만 만든다.
    private readonly StringBuilder builder = new StringBuilder();

    private BattleUnitViewModel model;

    public UnitStatPanelView(DummyShapes shapes, Transform parent, Camera viewCamera)
    {
        root = new GameObject("StatPanel").transform;
        root.SetParent(parent, false);
        shapes.CreateBox(root, Vector3.zero, backColor, new Vector2(Width, Height), 6);

        text = shapes.CreateText(root, new Vector3(-Width * 0.5f + Padding, Height * 0.5f - Padding, 0f), 0.034f, Color.white, 7);
        text.anchor = TextAnchor.UpperLeft;
        text.alignment = TextAlignment.Left;

        this.viewCamera = viewCamera;
        redrawHandler = Redraw;
        root.gameObject.SetActive(false);
    }

    public bool IsShowing(BattleUnitViewModel candidate)
    {
        return model != null && model == candidate;
    }

    // unitCenter: 유닛 네모 가운데, unitHalfWidth: 네모 너비의 절반(월드 단위)
    public void Show(BattleUnitViewModel newModel, Vector3 unitCenter, float unitHalfWidth)
    {
        if (model != newModel)
        {
            Hide();
            model = newModel;
            model.Changed += redrawHandler;
        }

        root.position = GetPanelPosition(unitCenter, unitHalfWidth);
        root.gameObject.SetActive(true);
        Redraw();
    }

    public void Hide()
    {
        if (model != null)
        {
            model.Changed -= redrawHandler;
            model = null;
        }

        root.gameObject.SetActive(false);
    }

    private void Redraw()
    {
        builder.Clear();
        builder.Append(model.DisplayName).Append('\n');
        builder.Append("체력 ").Append(model.CurrentHealth).Append(" / ").Append(model.MaxHealth).Append('\n');
        builder.Append("쉴드 ").Append(model.Shield).Append('\n');
        builder.Append("공격 ").Append(model.Attack).Append('\n');
        builder.Append("마법 공격 ").Append(model.MagicAttack).Append('\n');
        builder.Append("방어 ").Append(model.Defense).Append('\n');
        builder.Append("속도 ").Append(model.Speed).Append('\n');
        builder.Append("치명 확률 ").Append(model.CritChance).Append("%\n");
        builder.Append("치명 피해 ").Append(model.CritDamage).Append("%\n");
        builder.Append("스킬 위력 ").Append(model.SkillPower).Append("%\n");

        if (!model.HasSkill)
        {
            builder.Append("스킬 없음");
        }
        else if (model.IsSkillReady)
        {
            builder.Append("스킬 준비됨");
        }
        else
        {
            builder.Append("스킬 쿨타임 ").Append(model.SkillCooldown);
        }

        text.text = builder.ToString();
    }

    // 유닛 오른쪽에 띄운다. 화면 오른쪽 밖으로 나가면 왼쪽에, 위아래는 화면 안으로 당긴다.
    private Vector3 GetPanelPosition(Vector3 unitCenter, float unitHalfWidth)
    {
        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;
        Vector3 cameraCenter = viewCamera.transform.position;

        float offset = unitHalfWidth + Gap + Width * 0.5f;
        float x = unitCenter.x + offset;
        if (x + Width * 0.5f > cameraCenter.x + halfWidth)
        {
            x = unitCenter.x - offset;
        }

        float minY = cameraCenter.y - halfHeight + Height * 0.5f;
        float maxY = cameraCenter.y + halfHeight - Height * 0.5f;
        float y = Mathf.Clamp(unitCenter.y, minY, maxY);
        return new Vector3(x, y, unitCenter.z);
    }
}
