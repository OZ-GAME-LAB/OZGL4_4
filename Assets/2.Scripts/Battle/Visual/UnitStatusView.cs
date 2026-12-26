using System;
using TMPro;
using UnityEngine;

public class UnitStatusView : MonoBehaviour
{
    [Header("선택 고리")]
    [SerializeField] private SpriteRenderer selectionRing;
    [SerializeField] private Color allyRingColor = new Color(0.35f, 1f, 0.45f);
    [SerializeField] private Color enemyRingColor = new Color(1f, 0.3f, 0.25f);
    [SerializeField] private Color absorbRingColor = new Color(0.8f, 0.45f, 1f);

    [Header("체력 하트")]
    [SerializeField] private SpriteRenderer heartFull;
    [SerializeField] private Transform heartFillMask;
    [SerializeField] private TMP_Text healthText;

    [Header("쉴드 방패")]
    [SerializeField] private GameObject shieldRoot;
    [SerializeField] private TMP_Text shieldText;

    [Header("공격력")]
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private Transform attackPlate;
    [SerializeField] private GameObject magicRoot;
    [SerializeField] private TMP_Text magicText;
    [SerializeField] private Transform magicPlate;
    [SerializeField] private float plateDigitWidth = 0.05f;
    [SerializeField] private float platePadding = 0.02f;
    [SerializeField] private SpriteRenderer attackArrow;
    [SerializeField] private SpriteRenderer magicArrow;
    [SerializeField] private Sprite upArrow;
    [SerializeField] private Sprite downArrow;

    [Header("버프·디버프 줄")]
    [SerializeField] private UnitStatusRow buffs;
    [SerializeField] private UnitStatusRow debuffs;

    private const int NotShown = int.MinValue; // 아직 안 그림. 어떤 값이 와도 새로 그린다.
    private const int Hidden = -1; // 마법 칸을 숨긴 상태

    private BattleUnitViewModel model;
    private Action changedHandler;
    private bool isDirty;
    private int holdCount;

    private UnitSelectionMark shownMark = UnitSelectionMark.None;
    private int shownHealth = NotShown;
    private int shownMaxHealth = NotShown;
    private int shownShield = NotShown;
    private int shownAttack = NotShown;
    private int shownMagicAttack = NotShown;
    private int heartRows;
    private float heartRowHeight;

    private void Awake()
    {
        Prepare();
    }

    // 꺼진 부모 아래에서 만들면 Awake보다 Bind가 먼저 올 수 있어서 둘 다 부른다.
    private void Prepare()
    {
        if (changedHandler != null)
        {
            return;
        }

        changedHandler = MarkDirty;
        selectionRing.gameObject.SetActive(false);
        shieldRoot.SetActive(false);
        magicRoot.SetActive(false);
        attackArrow.gameObject.SetActive(false);
        magicArrow.gameObject.SetActive(false);

        Sprite heart = heartFull.sprite;
        heartRows = Mathf.RoundToInt(heart.rect.height);
        heartRowHeight = heart.bounds.size.y / heartRows;
    }

    private void OnDestroy()
    {
        Unbind();
    }

    public void Bind(BattleUnitViewModel newModel)
    {
        Prepare();
        Unbind();
        model = newModel;
        if (model == null)
        {
            return;
        }

        model.Changed += changedHandler;
        holdCount = 0;
        shownHealth = shownMaxHealth = shownShield = shownAttack = shownMagicAttack = NotShown;
        buffs.Reset(this);
        debuffs.Reset(this);
        Refresh();
    }

    public void Unbind()
    {
        if (model != null)
        {
            model.Changed -= changedHandler;
            model = null;
        }
    }

    // 맞는 순간까지 바뀐 값을 보여 주지 않는다. Hold한 만큼 Release를 부른다.
    public void Hold()
    {
        holdCount++;
    }

    public void Release()
    {
        holdCount = Mathf.Max(0, holdCount - 1);
    }

    public void SetSelection(UnitSelectionMark mark)
    {
        Prepare();
        if (mark == shownMark)
        {
            return;
        }

        shownMark = mark;
        bool isShown = mark != UnitSelectionMark.None;
        selectionRing.gameObject.SetActive(isShown);
        if (isShown)
        {
            selectionRing.color = GetRingColor(mark);
        }
    }

    // 값은 연출 예약보다 먼저 바뀌므로, 그 프레임의 예약이 다 끝난 뒤에 그린다.
    private void LateUpdate()
    {
        if (isDirty && holdCount == 0 && model != null)
        {
            Refresh();
        }
    }

    private void MarkDirty()
    {
        isDirty = true;
    }

    private void Refresh()
    {
        isDirty = false;
        SetHealth(model.CurrentHealth, model.MaxHealth);
        SetShield(model.Shield);
        SetAttack(model.Attack, model.AttackTrend);
        SetMagicAttack(model.UsesMagicAttack, model.MagicAttack, model.MagicAttackTrend);
        buffs.Refresh(model, false);
        debuffs.Refresh(model, true);
    }

    private void SetHealth(int current, int max)
    {
        if (current == shownHealth && max == shownMaxHealth)
        {
            return;
        }

        shownHealth = current;
        shownMaxHealth = max;
        healthText.SetText("{0}", current);

        int rows = GetFilledRows(current, max);
        Vector3 scale = heartFillMask.localScale;
        scale.y = rows * heartRowHeight;
        heartFillMask.localScale = scale;
    }

    private void SetShield(int amount)
    {
        if (amount == shownShield)
        {
            return;
        }

        shownShield = amount;
        bool isShown = amount > 0;
        shieldRoot.SetActive(isShown);
        if (isShown)
        {
            shieldText.SetText("{0}", amount);
        }
    }

    private void SetAttack(int attack, int trend)
    {
        if (attack == shownAttack)
        {
            return;
        }

        shownAttack = attack;
        SetBadge(attackText, attackPlate, attack);
        SetArrow(attackArrow, trend);
    }

    private void SetMagicAttack(bool isShown, int magicAttack, int trend)
    {
        int shown = isShown ? magicAttack : Hidden;
        if (shown == shownMagicAttack)
        {
            return;
        }

        shownMagicAttack = shown;
        magicRoot.SetActive(isShown);
        if (isShown)
        {
            SetBadge(magicText, magicPlate, magicAttack);
            SetArrow(magicArrow, trend);
        }
    }

    private void SetArrow(SpriteRenderer arrow, int trend)
    {
        bool isShown = trend != 0;
        arrow.gameObject.SetActive(isShown);
        if (isShown)
        {
            arrow.sprite = trend > 0 ? upArrow : downArrow;
        }
    }

    private void SetBadge(TMP_Text text, Transform plate, int value)
    {
        text.SetText("{0}", value);
        float width = CountDigits(value) * plateDigitWidth + platePadding;
        Vector3 scale = plate.localScale;
        scale.x = width;
        plate.localScale = scale;
        Vector3 position = plate.localPosition;
        position.x = -width * 0.5f;
        plate.localPosition = position;
    }

    private static int CountDigits(int value)
    {
        int digits = 1;
        while (value >= 10)
        {
            value /= 10;
            digits++;
        }

        return digits;
    }

    // 살아 있으면 한 줄은 남겨서 거의 빈 하트와 죽은 하트를 구분한다.
    private int GetFilledRows(int current, int max)
    {
        if (current <= 0 || max <= 0)
        {
            return 0;
        }

        int rows = Mathf.RoundToInt(heartRows * Mathf.Clamp01((float)current / max));
        return Mathf.Max(1, rows);
    }

    private Color GetRingColor(UnitSelectionMark mark)
    {
        switch (mark)
        {
            case UnitSelectionMark.Ally:
                return allyRingColor;
            case UnitSelectionMark.Enemy:
                return enemyRingColor;
            case UnitSelectionMark.Absorb:
                return absorbRingColor;
            default:
                Debug.LogError($"고리 색이 없는 표시: {mark}", this);
                return Color.white;
        }
    }
}
