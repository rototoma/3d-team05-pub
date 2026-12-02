using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 영구 강화 카드 한 장. 선택지 이름·설명을 표시하고, 클릭되면 SetUp에서 받은 콜백으로 선택 결과를 알린다.
public class UI_Enhancement : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;

    [Header("사운드 (비우면 재생 안 함)")]
    [Tooltip("마우스를 카드 위에 올렸을 때. 고를 수 없는(최대 단계) 카드에서는 내지 않는다")]
    [SerializeField] private string _hoverSfxKey = "UI_Button_Hover";

    private MetaUpgradeType _type;
    private bool _isSelectable;
    private Action<MetaUpgradeType> _onSelected;

    private void Awake()
    {
        if (_button == null)
        {
            Debug.LogError($"[{nameof(UI_Enhancement)}] {nameof(_button)}이 할당되지 않았습니다.", this);
            return;
        }

        _button.onClick.AddListener(Select);
    }

    /// <summary>이 카드를 고른다. 클릭과 숫자 키 입력이 함께 쓴다. 최대 단계 카드는 고를 수 없다.</summary>
    public void Select()
    {
        if (!_isSelectable)
        {
            return;
        }

        _onSelected?.Invoke(_type);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_isSelectable || string.IsNullOrEmpty(_hoverSfxKey)) return;

        SoundManager.PlayUiSfx(_hoverSfxKey);
    }

    // 패널이 꺼진 상태에서는 Awake보다 먼저 호출될 수 있으므로 여기서 직접 검사
    public void SetUp(MetaUpgradeType type, string nameText, string descriptionText, bool isSelectable,
        Action<MetaUpgradeType> onSelected)
    {
        if (!HasDisplayReferences())
        {
            return;
        }

        _type = type;
        _isSelectable = isSelectable;
        _onSelected = onSelected;

        _nameText.text = nameText;
        _descriptionText.text = descriptionText;
        _button.interactable = isSelectable;
    }

    private bool HasDisplayReferences()
    {
        bool isValid = true;

        if (_button == null)
        {
            Debug.LogError($"[{nameof(UI_Enhancement)}] {nameof(_button)}이 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_nameText == null)
        {
            Debug.LogError($"[{nameof(UI_Enhancement)}] {nameof(_nameText)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_descriptionText == null)
        {
            Debug.LogError($"[{nameof(UI_Enhancement)}] {nameof(_descriptionText)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        return isValid;
    }
}
