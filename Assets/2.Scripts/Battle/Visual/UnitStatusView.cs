using System;
using TMPro;
using UnityEngine;

public class UnitStatusView : MonoBehaviour
{
    [Serializable]
    private struct StatusIcon
    {
        public UnitStatusKind kind;
        public Sprite sprite;
    }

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

    [Header("버프·디버프 줄")]
    [SerializeField] private StatusIcon[] statusIcons;
    [SerializeField] private SpriteRenderer[] statusSlots;
    [SerializeField] private TMP_Text[] statusTexts;

    private const int NotDrawn = int.MinValue; // 아직 안 그림. 어떤 값이 와도 새로 그린다.
    private const int Hidden = -1; // 마법 칸을 숨긴 상태

    private BattleUnitViewModel model;
    private Action redrawHandler;

    private UnitSelectionMark shownMark = UnitSelectionMark.None;
    private int shownHealth = NotDrawn;
    private int shownMaxHealth = NotDrawn;
    private int shownShield = NotDrawn;
    private int shownAttack = NotDrawn;
    private int shownMagicAttack = NotDrawn;
    private int shownStatusCount = NotDrawn;
    private readonly UnitStatusEntry[] statuses = new UnitStatusEntry[BattleUnitViewModel.MaxStatuses];
    private readonly UnitStatusEntry[] shownStatuses = new UnitStatusEntry[BattleUnitViewModel.MaxStatuses];
    private int heartRows;
    private float heartRowHeight;

    private void Awake()
    {
        Prepare();
    }

    // 꺼진 부모 아래에서 만들면 Awake보다 Bind가 먼저 올 수 있어서 둘 다 부른다.
    private void Prepare()
    {
        if (redrawHandler != null)
        {
            return;
        }

        redrawHandler = Redraw;
        selectionRing.gameObject.SetActive(false);
        shieldRoot.SetActive(false);
        magicRoot.SetActive(false);
        if (statusSlots.Length != BattleUnitViewModel.MaxStatuses || statusTexts.Length != statusSlots.Length)
        {
            Debug.LogError($"버프 칸 수가 {BattleUnitViewModel.MaxStatuses}개가 아님: 그림 {statusSlots.Length}, 숫자 {statusTexts.Length}", this);
        }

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

        model.Changed += redrawHandler;
        shownHealth = shownMaxHealth = shownShield = shownAttack = shownMagicAttack = shownStatusCount = NotDrawn;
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

    private void Redraw()
    {
        SetHealth(model.CurrentHealth, model.MaxHealth);
        SetShield(model.Shield);
        SetAttack(model.Attack);
        SetMagicAttack(model.UsesMagicAttack, model.MagicAttack);
        SetStatuses(model.GetStatuses(statuses));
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

    private void SetAttack(int attack)
    {
        if (attack == shownAttack)
        {
            return;
        }

        shownAttack = attack;
        SetBadge(attackText, attackPlate, attack);
    }

    private void SetMagicAttack(bool isShown, int magicAttack)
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

    private void SetStatuses(int count)
    {
        if (count == shownStatusCount && IsSameAsShown(count))
        {
            return;
        }

        shownStatusCount = count;
        for (int i = 0; i < statusSlots.Length; i++)
        {
            bool isShown = i < count;
            statusSlots[i].gameObject.SetActive(isShown);
            if (!isShown)
            {
                continue;
            }

            UnitStatusEntry status = statuses[i];
            shownStatuses[i] = status;
            statusSlots[i].sprite = GetStatusSprite(status.Kind);
            statusTexts[i].SetText("{0}", status.Rounds);
        }
    }

    private bool IsSameAsShown(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (statuses[i].Kind != shownStatuses[i].Kind || statuses[i].Rounds != shownStatuses[i].Rounds)
            {
                return false;
            }
        }

        return true;
    }

    private Sprite GetStatusSprite(UnitStatusKind kind)
    {
        for (int i = 0; i < statusIcons.Length; i++)
        {
            if (statusIcons[i].kind == kind)
            {
                return statusIcons[i].sprite;
            }
        }

        Debug.LogError($"상태 아이콘이 없는 종류: {kind}", this);
        return null;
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
