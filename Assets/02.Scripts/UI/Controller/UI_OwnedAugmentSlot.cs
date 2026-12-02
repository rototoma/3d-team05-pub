using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ESC 창의 보유 증강 아이콘 한 칸. 아이콘·분류 색 테두리·중첩 수를 보여 주고,
/// 마우스를 올리면(또는 키보드·패드로 선택하면) 설명 툴팁을 띄우도록 알린다.
/// </summary>
public class UI_OwnedAugmentSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image _iconBack;
    [SerializeField] private Image _icon;
    [SerializeField] private Image _border;
    [Tooltip("2중첩 이상일 때만 보이는 중첩 수 표시")]
    [SerializeField] private GameObject _stackBadge;
    [SerializeField] private TextMeshProUGUI _stackText;

    private AugmentTypeColors _colors;
    private Action<UI_OwnedAugmentSlot> _onHoverStart;
    private Action<UI_OwnedAugmentSlot> _onHoverEnd;

    public AugmentationDataSO Data { get; private set; }
    public int StackCount { get; private set; }
    public AugmentTypeColors Colors => _colors;
    public RectTransform RectTransform => (RectTransform)transform;

    public void SetUp(AugmentationDataSO data, int stackCount, Sprite icon, AugmentTypeColors colors,
        Action<UI_OwnedAugmentSlot> onHoverStart, Action<UI_OwnedAugmentSlot> onHoverEnd)
    {
        Data = data;
        StackCount = stackCount;
        _colors = colors;
        _onHoverStart = onHoverStart;
        _onHoverEnd = onHoverEnd;

        // 아이콘이 없는 증강은 프리팹 기본 아이콘을 그대로 둔다.
        if (icon != null)
        {
            _icon.sprite = icon;
        }

        _iconBack.color = colors.IconBack;
        _border.color = colors.Accent;

        bool showStack = stackCount > 1;
        _stackBadge.SetActive(showStack);
        if (showStack)
        {
            _stackText.text = stackCount.ToString();
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => BeginHover();

    public void OnPointerExit(PointerEventData eventData) => EndHover();

    public void OnSelect(BaseEventData eventData) => BeginHover();

    public void OnDeselect(BaseEventData eventData) => EndHover();

    private void BeginHover()
    {
        _border.color = _colors.AccentHover;
        _onHoverStart?.Invoke(this);
    }

    private void EndHover()
    {
        _border.color = _colors.Accent;
        _onHoverEnd?.Invoke(this);
    }
}
