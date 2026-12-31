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

    [Header("체력바")]
    [Tooltip("왼쪽 끝이 기준인 1픽셀 폭 그림. 가로로 늘려서 채운다")]
    [SerializeField] private SpriteRenderer healthFill;
    [Tooltip("가득 찼을 때의 폭")]
    [Min(1)]
    [SerializeField] private int fillPixels = 40;
    [SerializeField] private Sprite healthSprite;
    [Tooltip("쉴드가 있는 동안 쓰는 그림")]
    [SerializeField] private Sprite shieldedSprite;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private HealthLossBar healthLoss = new HealthLossBar();
    [Tooltip("예상 피해로 쓰러질 때 체력 자리에 쓰는 글자")]
    [SerializeField] private string lethalText = "KO";
    [SerializeField] private Color lethalTextColor = new Color(1f, 0.85f, 0.25f);

    [Header("쉴드")]
    [SerializeField] private GameObject shieldRoot;
    [SerializeField] private TMP_Text shieldText;

    [Header("버프·디버프 줄")]
    [SerializeField] private UnitStatusRow buffs;
    [SerializeField] private UnitStatusRow debuffs;

    private const int NotShown = int.MinValue; // 아직 안 그림. 어떤 값이 와도 새로 그린다.

    private BattleUnitViewModel model;
    private Action changedHandler;
    private bool isDirty;
    private int holdCount;

    private UnitSelectionMark shownMark = UnitSelectionMark.None;
    private int shownHealth = NotShown;
    private int shownMaxHealth = NotShown;
    private int shownShield = NotShown;
    private Color healthTextColor;
    private bool isExpectingDamage;

    public bool IsHeld { get { return holdCount > 0; } }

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
        healthTextColor = healthText.color;
        healthLoss.Hide();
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
        isExpectingDamage = false;
        healthText.color = healthTextColor;
        healthLoss.Hide();
        shownHealth = shownMaxHealth = shownShield = NotShown;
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

    // damage: 방어까지 계산한 피해. 쉴드는 여기서 뺀다.
    public void ShowExpectedDamage(int damage)
    {
        if (model == null)
        {
            return;
        }

        isExpectingDamage = true;
        int current = model.CurrentHealth;
        int remaining = Mathf.Max(current - Mathf.Max(damage - model.Shield, 0), 0);
        healthLoss.ShowExpected(GetFilledPixels(remaining, model.MaxHealth), GetFilledPixels(current, model.MaxHealth));
        if (remaining == 0)
        {
            healthText.SetText(lethalText);
            healthText.color = lethalTextColor;
            return;
        }

        healthText.SetText("{0}>{1}", current, remaining);
        healthText.color = healthTextColor;
    }

    public void HideExpectedDamage()
    {
        if (!isExpectingDamage)
        {
            return;
        }

        isExpectingDamage = false;
        healthLoss.HideExpected();
        healthText.color = healthTextColor;
        healthText.SetText("{0}/{1}", shownHealth, shownMaxHealth);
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

        healthLoss.Tick(Time.deltaTime);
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
        buffs.Refresh(model, false);
        debuffs.Refresh(model, true);
    }

    private void SetHealth(int current, int max)
    {
        if (current == shownHealth && max == shownMaxHealth)
        {
            return;
        }

        int previousPixels = shownHealth == NotShown ? 0 : GetFilledPixels(shownHealth, shownMaxHealth);
        int currentPixels = GetFilledPixels(current, max);
        shownHealth = current;
        shownMaxHealth = max;
        healthText.SetText("{0}/{1}", current, max);

        Vector3 scale = healthFill.transform.localScale;
        scale.x = currentPixels;
        healthFill.transform.localScale = scale;
        if (previousPixels > currentPixels)
        {
            healthLoss.BeginTrail(previousPixels, currentPixels);
        }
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
        healthFill.sprite = isShown ? shieldedSprite : healthSprite;
        if (isShown)
        {
            shieldText.SetText("{0}", amount);
        }
    }

    // 살아 있으면 1픽셀은 남겨서 거의 빈 막대와 죽은 막대를 구분한다.
    private int GetFilledPixels(int current, int max)
    {
        if (current <= 0 || max <= 0)
        {
            return 0;
        }

        int pixels = Mathf.RoundToInt(fillPixels * Mathf.Clamp01((float)current / max));
        return Mathf.Max(1, pixels);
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
