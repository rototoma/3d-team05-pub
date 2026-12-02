using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 증강 카드 한 장. 데이터를 표시하고, 클릭되면 SetUp에서 받은 콜백으로 선택 결과를 알린다.
// 분류(어둠/그 외)에 따라 카드 색을, 현재 중첩 수에 따라 프레임을 바꾸고, 최대 중첩 수를 함께 보여 준다.
// 분류별 스타일(_useAttributeStyle)을 켜면 Lumen UI 리디자인 방식으로 칠한다:
// 빛·어둠·공통마다 바탕·테두리·구분선·아이콘 테두리·아이콘 바탕·분류 배지 색을 바꾸고, 중첩에 따른 프레임 교체는 하지 않는다.
// 카드 베이스(CardBase)를 넣으면 테두리·구분선이 그려진 일체형 이미지로 바탕을 바꾼다.
// 비워 두면 바탕·테두리·구분선·아이콘 테두리를 분리된 레이어로 두고 색만 입혀, 세 분류가 같은 모양을 쓴다.
// 중첩 배지(_stackBadge)는 "현재 / 최대" 중첩 수를 보여 준다.
// 중첩 마름모(_stackPipRoot)는 최대 중첩 수만큼 빈 마름모를 놓고, 현재 중첩 수만큼 채운 마름모로 바꿔 보여 준다.
public class UI_Augmentation : MonoBehaviour
{
    // 분류별 스타일. 색은 흰색 레이어(Lumen_UI_Redesign_Assets/02_AugmentCard_Layers_Tintable)에 곱해진다.
    [Serializable]
    private struct AttributeStyle
    {
        [Tooltip("테두리·구분선까지 그려진 일체형 카드 바탕. 넣으면 바탕을 이 이미지로 바꾸고 색을 입히지 않는다")]
        public Sprite CardBase;
        [Tooltip("최대 중첩 글자의 세로 위치(카드 중심 기준). 카드 베이스마다 아래쪽 탭 위치가 달라 분류별로 둔다. 0이면 옮기지 않는다")]
        public float MaxStackY;
        [Tooltip("호버할 때 카드 가장자리를 따라 빛나는 테두리 이미지(흰색, 카드 베이스 모양). 분류 색(Accent)으로 칠한다. 비우면 기존 이미지에 색만 입힌다")]
        public Sprite HoverGlow;
        public Color Background;
        [Tooltip("테두리·구분선·아이콘 테두리 색")]
        public Color Accent;
        [Tooltip("호버 중 테두리·구분선·아이콘 테두리 색")]
        public Color AccentHover;
        public Color IconBack;
        public Color BadgeBackground;
        public Color BadgeText;
        [Tooltip("분류 배지에 쓸 글자")]
        public string BadgeLabel;

        public AttributeStyle(string background, string accent, string accentHover, string iconBack, string badgeBackground, string badgeText, string badgeLabel)
        {
            CardBase = null;
            MaxStackY = 0f;
            HoverGlow = null;
            Background = Hex(background);
            Accent = Hex(accent);
            AccentHover = Hex(accentHover);
            IconBack = Hex(iconBack);
            BadgeBackground = Hex(badgeBackground);
            BadgeText = Hex(badgeText);
            BadgeLabel = badgeLabel;
        }

        // 필드 초기화(직렬화 생성자)에서 불리므로 Unity API(ColorUtility) 대신 직접 읽는다. "#RRGGBB"만 받는다
        private static Color Hex(string html)
        {
            uint rgb = Convert.ToUInt32(html.TrimStart('#'), 16);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }

    // 분류별 카드 색. 바탕은 HUD_AugCard_Back_Tint에 곱해지는 색이다.
    [Serializable]
    private struct CardColors
    {
        public Color Background;
        public Color IconBack;

        public CardColors(Color background, Color iconBack)
        {
            Background = background;
            IconBack = iconBack;
        }
    }

    // 분류별 카드 색 기본값. 빛·공용은 채도를 낮춘 갈색, 어둠은 보라색.
    private static readonly Color DefaultBackground = new Color(0.36f, 0.29f, 0.23f, 1f);
    private static readonly Color DefaultIconBack = new Color(0.62f, 0.54f, 0.47f, 1f);
    private static readonly Color DarkBackground = new Color(0.29f, 0.22f, 0.36f, 1f);
    private static readonly Color DarkIconBack = new Color(0.55f, 0.47f, 0.62f, 1f);

    [SerializeField] private Button _button;
    [SerializeField] private Image _image;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [Tooltip("데이터 아이콘 대신 쓸 아이콘 묶음(예: 투톤 아이콘). 비우거나 묶음에 없는 증강이면 데이터 아이콘을 쓴다")]
    [SerializeField] private AugmentIconSetSO _iconSet;

    // 아래 항목은 비워 두면 그 표시만 건너뛴다. (보드 연출이 없는 씬에서도 쓸 수 있게)
    [Header("분류별 색")]
    [Tooltip("카드 바탕(틴트용 이미지)")]
    [SerializeField] private Image _background;
    [Tooltip("아이콘 뒤 원형 바탕. 보드 연출(UI_AugmentCardFX)이 있으면 그쪽에 넘겨 호버 색의 기준으로 삼는다")]
    [SerializeField] private Image _iconBack;
    [Tooltip("빛·공용 증강 카드 색")]
    [SerializeField] private CardColors _defaultColors = new CardColors(DefaultBackground, DefaultIconBack);
    [Tooltip("어둠 증강 카드 색")]
    [SerializeField] private CardColors _darkColors = new CardColors(DarkBackground, DarkIconBack);

    [Header("중첩")]
    [SerializeField] private Image _frame;
    [Tooltip("이 카드를 고른 뒤에도 2번 이상 더 고를 수 있을 때")]
    [SerializeField] private Sprite _silverFrame;
    [Tooltip("이 카드를 고른 뒤 1번 더 고를 수 있을 때")]
    [SerializeField] private Sprite _goldFrame;
    [Tooltip("이 카드를 고르면 최대 중첩이 될 때")]
    [SerializeField] private Sprite _prismFrame;
    [SerializeField] private TextMeshProUGUI _currentStackText;
    [Tooltip("{0}에 현재 중첩 수가 들어간다")]
    [SerializeField] private string _currentStackFormat = "현재 {0}중첩";
    [SerializeField] private TextMeshProUGUI _maxStackText;
    [Tooltip("{0}에 최대 중첩 수가 들어간다")]
    [SerializeField] private string _maxStackFormat = "최대 {0}중첩";

    [Header("중첩 마름모")]
    [Tooltip("마름모를 가로로 늘어놓을 부모(HorizontalLayoutGroup). 비우면 마름모 표시를 건너뛴다")]
    [SerializeField] private RectTransform _stackPipRoot;
    [Tooltip("현재 획득한 중첩을 나타내는 채워진 마름모")]
    [SerializeField] private Sprite _stackPipFilled;
    [Tooltip("아직 얻지 못한 중첩을 나타내는 빈 마름모")]
    [SerializeField] private Sprite _stackPipEmpty;
    [Tooltip("마름모 크기. 비율 유지를 끄므로 이미지가 이 크기에 맞게 늘어난다")]
    [SerializeField] private Vector2 _stackPipSize = new Vector2(40f, 55f);
    [Tooltip("채워진 마름모에 곱할 색. 분류별 스타일을 켠 카드는 분류의 테두리 색(Accent)에 곱해진다")]
    [SerializeField] private Color _stackPipFilledColor = Color.white;
    [Tooltip("빈 마름모에 곱할 색. 분류별 스타일을 켠 카드는 분류의 테두리 색(Accent)에 곱해진다")]
    [SerializeField] private Color _stackPipEmptyColor = new Color(1f, 1f, 1f, 0.6f);

    [Header("분류별 스타일 (Lumen UI 리디자인)")]
    [Tooltip("켜면 위의 '분류별 색'과 '중첩' 프레임 교체 대신 빛·어둠·공통 스타일로 칠한다")]
    [SerializeField] private bool _useAttributeStyle;
    [Tooltip("중앙 구분선. 테두리 색을 따른다")]
    [SerializeField] private Image _divider;
    [Tooltip("아이콘 테두리. 테두리 색을 따른다")]
    [SerializeField] private Image _iconFrame;
    [Tooltip("분류(빛·어둠·공통) 배지 바탕")]
    [SerializeField] private Image _badge;
    [SerializeField] private TextMeshProUGUI _badgeText;
    [SerializeField] private AttributeStyle _lightStyle = new AttributeStyle("#221F18", "#D8C080", "#F5E3A8", "#17140F", "#3E331E", "#F8F0C0", "빛");
    [SerializeField] private AttributeStyle _darkStyle = new AttributeStyle("#1E1B2E", "#9C7FE0", "#CBB4FF", "#141120", "#38285C", "#E8D8F8", "어둠");
    [SerializeField] private AttributeStyle _commonStyle = new AttributeStyle("#1D262F", "#B8C0C8", "#E4ECF4", "#141B22", "#2D394A", "#F8F8F8", "공통");

    [Header("중첩 배지 (현재 / 최대)")]
    [Tooltip("배지 루트. 비우면 배지를 건너뛴다")]
    [SerializeField] private GameObject _stackBadge;
    [Tooltip("배지 테두리. 분류별 스타일의 테두리 색을 따른다")]
    [SerializeField] private Image _stackBadgeOutline;
    [Tooltip("배지 안쪽 바탕. 분류별 스타일의 아이콘 바탕 색을 따른다")]
    [SerializeField] private Image _stackBadgeFill;
    [SerializeField] private TextMeshProUGUI _stackBadgeText;
    [Tooltip("{0}에 현재 중첩 수, {1}에 최대 중첩 수가 들어간다")]
    [SerializeField] private string _stackBadgeFormat = "{0} / {1}";
    [Tooltip("최대 중첩이 1인 증강에도 배지를 보여 줄지")]
    [SerializeField] private bool _showStackBadgeForSingle;

    private AugmentationDataSO _data;
    private Action<AugmentationDataSO> _onSelected;

    private void Awake()
    {
        if (_button == null)
        {
            Debug.LogError($"[{nameof(UI_Augmentation)}] {nameof(_button)}이 할당되지 않았습니다.", this);
            return;
        }

        _button.onClick.AddListener(Select);
    }

    /// <summary>이 카드를 고른다. 클릭과 숫자 키 입력이 함께 쓴다.</summary>
    public void Select()
    {
        if (_data == null)
        {
            return;
        }

        _onSelected?.Invoke(_data);
    }

    // 보드가 꺼진 상태에서는 Awake보다 먼저 호출될 수 있으므로 여기서 직접 검사
    // stackCount : 이 증강의 현재 중첩 수(지금까지 고른 횟수)
    public void SetUp(AugmentationDataSO data, int stackCount, Action<AugmentationDataSO> onSelected)
    {
        if (data == null)
        {
            Debug.LogError($"[{nameof(UI_Augmentation)}] 표시할 증강 데이터가 null입니다.", this);
            return;
        }

        if (!HasDisplayReferences())
        {
            return;
        }

        _data = data;
        _onSelected = onSelected;

        _image.sprite = _iconSet != null && _iconSet.TryGetIcon(data, out Sprite icon) ? icon : data.Image;
        _nameText.text = data.NameText;
        _descriptionText.text = data.DescriptionText;

        if (_useAttributeStyle)
        {
            ApplyAttributeStyle(GetAttributeStyle(data.Type));
        }
        else
        {
            ApplyColors(data.Type == AugmentationType.Dark ? _darkColors : _defaultColors);
            ApplyFrame(data.MaxStack - stackCount);
        }

        if (_maxStackText != null)
        {
            _maxStackText.text = string.Format(_maxStackFormat, data.MaxStack);
        }

        if (_currentStackText != null)
        {
            _currentStackText.text = string.Format(_currentStackFormat, stackCount);
        }

        UpdateStackBadge(stackCount, data.MaxStack);
        Color typeColor = GetStackPipTypeColor(data.Type);
        UpdateStackPips(stackCount, data.MaxStack, typeColor * _stackPipFilledColor, typeColor * _stackPipEmptyColor);
    }

    // 마름모는 흰색 이미지라 증강 분류(빛·어둠·공통)의 테두리 색으로 칠한다.
    // 분류별 스타일을 쓰지 않는 카드는 흰색을 기준으로 해서 _stackPipFilledColor·_stackPipEmptyColor만 적용된다.
    private Color GetStackPipTypeColor(AugmentationType type)
    {
        return _useAttributeStyle ? GetAttributeStyle(type).Accent : Color.white;
    }

    // 최대 중첩 수만큼 마름모를 늘어놓고, 앞에서부터 현재 중첩 수만큼 채운다.
    // 최대 중첩이 1 이하인 증강은 마름모를 하나도 보여 주지 않는다.
    // 카드는 매번 재사용되므로 모자라면 만들고 남는 마름모는 끈다.
    // 분류별 스타일에 보드 연출(UI_AugmentCardFX)이 있으면 마름모를 그쪽에 맡겨, 호버할 때 테두리와 같이 색이 바뀌게 한다.
    private void UpdateStackPips(int stackCount, int maxStack, Color filledColor, Color emptyColor)
    {
        if (_stackPipRoot == null) return;

        UI_AugmentCardFX cardFX = null;
        if (_useAttributeStyle && TryGetComponent(out cardFX))
        {
            cardFX.ClearAccentTintImages();
        }

        int pipCount = maxStack > 1 ? maxStack : 0;
        while (_stackPipRoot.childCount < pipCount)
        {
            CreateStackPip(_stackPipRoot.childCount);
        }

        for (int i = 0; i < _stackPipRoot.childCount; i++)
        {
            Transform child = _stackPipRoot.GetChild(i);
            bool isUsed = i < pipCount;
            child.gameObject.SetActive(isUsed);
            if (!isUsed || !child.TryGetComponent(out Image pip)) continue;

            ((RectTransform)child).sizeDelta = _stackPipSize;
            pip.preserveAspect = false;
            bool isFilled = i < stackCount;
            pip.sprite = isFilled ? _stackPipFilled : _stackPipEmpty;

            if (cardFX != null)
            {
                cardFX.AddAccentTintImage(pip, isFilled ? _stackPipFilledColor : _stackPipEmptyColor);
            }
            else
            {
                pip.color = isFilled ? filledColor : emptyColor;
            }
        }
    }

    private void CreateStackPip(int index)
    {
        var pipObject = new GameObject($"StackPip_{index}", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)pipObject.transform;
        rect.SetParent(_stackPipRoot, false);
        rect.sizeDelta = _stackPipSize;

        Image pip = pipObject.GetComponent<Image>();
        pip.raycastTarget = false;
        pip.preserveAspect = false;
    }

    private void UpdateStackBadge(int stackCount, int maxStack)
    {
        if (_stackBadge == null) return;

        bool isVisible = _showStackBadgeForSingle || maxStack > 1;
        _stackBadge.SetActive(isVisible);

        if (isVisible && _stackBadgeText != null)
        {
            _stackBadgeText.text = string.Format(_stackBadgeFormat, stackCount, maxStack);
        }
    }

    private void ApplyColors(CardColors colors)
    {
        if (_background != null)
        {
            _background.color = colors.Background;
        }

        if (_iconBack == null) return;

        // 보드 연출은 호버할 때 아이콘 바탕 색을 직접 바꾸므로, 연출이 있으면 기준 색을 그쪽에 넘긴다.
        if (TryGetComponent(out UI_AugmentCardFX cardFX))
        {
            cardFX.SetIconBackColor(colors.IconBack);
        }
        else
        {
            _iconBack.color = colors.IconBack;
        }
    }

    private AttributeStyle GetAttributeStyle(AugmentationType type)
    {
        return type switch
        {
            AugmentationType.Light => _lightStyle,
            AugmentationType.Dark => _darkStyle,
            _ => _commonStyle,
        };
    }

    private void ApplyAttributeStyle(AttributeStyle style)
    {
        if (_background != null)
        {
            if (style.CardBase != null)
            {
                _background.sprite = style.CardBase;
                _background.color = Color.white;
            }
            else
            {
                _background.color = style.Background;
            }
        }

        if (_maxStackText != null && style.MaxStackY != 0f)
        {
            RectTransform maxStackRect = _maxStackText.rectTransform;
            maxStackRect.anchoredPosition = new Vector2(maxStackRect.anchoredPosition.x, style.MaxStackY);
        }

        // 보드 연출은 호버할 때 테두리·아이콘 바탕 색을 직접 바꾸므로, 연출이 있으면 기준 색을 그쪽에 넘긴다.
        if (TryGetComponent(out UI_AugmentCardFX cardFX))
        {
            cardFX.SetAccentColors(style.Accent, style.AccentHover);
            cardFX.SetIconBackColor(style.IconBack);
            cardFX.SetHoverGlow(style.HoverGlow, style.Accent);
        }
        else
        {
            SetColor(_frame, style.Accent);
            SetColor(_divider, style.Accent);
            SetColor(_iconFrame, style.Accent);
            SetColor(_iconBack, style.IconBack);
        }

        SetColor(_badge, style.BadgeBackground);
        SetColor(_stackBadgeOutline, style.Accent);
        SetColor(_stackBadgeFill, style.IconBack);

        if (_stackBadgeText != null)
        {
            _stackBadgeText.color = style.BadgeText;
        }

        if (_badgeText != null)
        {
            _badgeText.text = style.BadgeLabel;
            _badgeText.color = style.BadgeText;
        }
    }

    private static void SetColor(Image image, Color color)
    {
        if (image != null)
        {
            image.color = color;
        }
    }

    // remainingPicks : 이 카드를 포함해 최대 중첩까지 고를 수 있는 남은 횟수.
    // 1이면 프리즘(이번이 마지막), 2면 금, 3 이상이면 은.
    private void ApplyFrame(int remainingPicks)
    {
        if (_frame == null) return;

        Sprite sprite = remainingPicks switch
        {
            <= 1 => _prismFrame,
            2 => _goldFrame,
            _ => _silverFrame,
        };

        if (sprite != null)
        {
            _frame.sprite = sprite;
        }
    }

    private bool HasDisplayReferences()
    {
        bool isValid = true;

        if (_image == null)
        {
            Debug.LogError($"[{nameof(UI_Augmentation)}] {nameof(_image)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_nameText == null)
        {
            Debug.LogError($"[{nameof(UI_Augmentation)}] {nameof(_nameText)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_descriptionText == null)
        {
            Debug.LogError($"[{nameof(UI_Augmentation)}] {nameof(_descriptionText)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        return isValid;
    }
}
