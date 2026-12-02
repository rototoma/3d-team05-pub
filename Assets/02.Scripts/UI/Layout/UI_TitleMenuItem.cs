using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 타이틀 메뉴 항목 한 줄. 선택되면 글자가 밝아지고 뒤의 빛 번짐이 켜진다.
/// 마우스를 올리면 그 항목이 선택되어 키보드·패드 선택과 같은 모습이 된다.
/// </summary>
[RequireComponent(typeof(Button))]
public class UI_TitleMenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private TMP_Text _label;
    [Tooltip("선택 시 글자 뒤에 켜지는 빛 번짐 이미지")]
    [SerializeField] private Graphic _glow;

    [Header("모습")]
    [SerializeField] private Color _normalColor = new Color(0.86f, 0.84f, 0.8f, 0.72f);
    [SerializeField] private Color _selectedColor = new Color(1f, 0.97f, 0.88f, 1f);
    [SerializeField] private float _selectedScale = 1.08f;
    [SerializeField] private float _glowAlpha = 0.85f;
    [Tooltip("모습이 바뀌는 빠르기. 클수록 빨리 바뀐다.")]
    [SerializeField] private float _blendSpeed = 10f;

    [Header("사운드 (비우면 재생 안 함)")]
    [SerializeField] private string _selectSfxKey;

    private Button _button;
    private bool _isSelected;
    private float _blend;
    // 씬에서 정해 둔 크기. 선택되면 이 크기에서 _selectedScale배로 커진다 (항목마다 크기를 다르게 둘 수 있다)
    private Vector3 _baseScale = Vector3.one;

    // 다른 컴포넌트의 Awake가 이 항목의 Awake보다 먼저 불려도 쓸 수 있도록, 비어 있으면 그 자리에서 가져온다.
    public Button Button
    {
        get
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            return _button;
        }
    }

    private void Awake()
    {
        _baseScale = transform.localScale;
        ApplyVisual(0f);
    }

    private void OnDisable()
    {
        _isSelected = false;
        _blend = 0f;
        ApplyVisual(0f);
    }

    private void Update()
    {
        float target = _isSelected ? 1f : 0f;
        if (Mathf.Approximately(_blend, target)) { return; }

        _blend = Mathf.MoveTowards(_blend, target, _blendSpeed * Time.unscaledDeltaTime);
        ApplyVisual(_blend);
    }

    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
        if (!string.IsNullOrEmpty(_selectSfxKey))
        {
            SoundManager.PlayUiSfx(_selectSfxKey);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current == null || !Button.interactable) { return; }

        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void ApplyVisual(float blend)
    {
        float eased = Mathf.SmoothStep(0f, 1f, blend);

        if (_label != null)
        {
            _label.color = Color.Lerp(_normalColor, _selectedColor, eased);
        }

        if (_glow != null)
        {
            Color glowColor = _glow.color;
            glowColor.a = _glowAlpha * eased;
            _glow.color = glowColor;
        }

        transform.localScale = _baseScale * Mathf.Lerp(1f, _selectedScale, eased);
    }
}
