using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BattleHudButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("None이면 턴 종료처럼 행동을 고르지 않는 버튼")]
    [SerializeField] private PlayerAction action;
    [Tooltip("누르는 것과 같은 단축키. None이면 없음")]
    [SerializeField] private Key hotkey;
    [SerializeField] private Button button;
    [Tooltip("바뀌는 글자. 없으면 비움")]
    [SerializeField] private TMP_Text label;
    [Tooltip("바뀌는 그림. 없으면 비움")]
    [SerializeField] private Image icon;
    [Tooltip("고른 동안만 켜는 표시")]
    [SerializeField] private GameObject selectedMark;
    [Tooltip("누를 수 없을 때 어둡게 칠할 그림·글자")]
    [SerializeField] private Graphic[] dimmedGraphics;
    [SerializeField] private Color disabledColor = Color.gray;

    private int enabledFrame;
    private bool isHotkeyPaused;

    public event Action<BattleHudButton> Clicked;
    public event Action<BattleHudButton> PointerEntered;
    public event Action<BattleHudButton> PointerExited;

    public PlayerAction Action { get { return action; } }

    private void OnEnable()
    {
        button.onClick.AddListener(OnClick);
        enabledFrame = Time.frameCount;
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(OnClick);
    }

    private void Update()
    {
        // 버튼을 띄운 바로 그 키 입력(전투 시작 Space 등)에 이어서 눌리지 않게 한다.
        if (hotkey == Key.None || isHotkeyPaused || !button.interactable || Time.frameCount == enabledFrame)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[hotkey].wasPressedThisFrame)
        {
            Clicked?.Invoke(this);
        }
    }

    public void Show(bool isInteractable, bool isSelected)
    {
        Show(isInteractable, isSelected, !isInteractable);
    }

    public void Show(bool isInteractable, bool isSelected, bool isDimmed)
    {
        button.interactable = isInteractable;
        Color tint = isDimmed ? disabledColor : Color.white;
        for (int i = 0; i < dimmedGraphics.Length; i++)
        {
            dimmedGraphics[i].color = tint;
        }

        selectedMark.SetActive(isSelected);
    }

    // 같은 숫자 키를 쓰는 창이 떠 있는 동안 멈춘다.
    public void SetHotkeyPaused(bool isPaused)
    {
        if (isHotkeyPaused && !isPaused)
        {
            enabledFrame = Time.frameCount;
        }

        isHotkeyPaused = isPaused;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        PointerEntered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        PointerExited?.Invoke(this);
    }

    // 그림이 없으면 빈 칸으로 보인다.
    public void SetIcon(Sprite sprite)
    {
        icon.enabled = sprite != null;
        icon.sprite = sprite;
    }

    public void SetLabel(string text)
    {
        label.SetText(text);
    }

    public void SetLabel(string format, int number)
    {
        label.SetText(format, number);
    }

    private void OnClick()
    {
        // 선택된 채 두면 Enter·Space가 같은 버튼을 또 누른다.
        EventSystem.current.SetSelectedGameObject(null);
        Clicked?.Invoke(this);
    }
}
