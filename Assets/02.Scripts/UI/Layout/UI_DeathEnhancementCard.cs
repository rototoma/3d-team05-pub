using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 사망 후 영구 강화 카드 한 장. 강화 종류의 현재·다음 누적 보너스와 단계를 보여 주고, 등장·호버·선택 연출을 맡는다.
// 값·단계·최대 단계는 보드가 넘겨 주는 영구 강화 데이터(PlayerMetaUpgradeSO)에서 읽고, Inspector의 서식으로 문구를 만든다.
// 최대 단계면 카드 전체를 회색으로 누르고 다음 값 대신 MAX 띠를 보여 주며, 고를 수 없다.
// 어느 카드를 강조할지와 언제 고를지는 UI_DeathEnhancementBoard가 정한다. 이 카드는 포커스가 바뀌었다고 알리기만 한다.
// 카드 자리는 레이아웃이 정하므로 움직이는 연출은 자식 _body에만 준다.
// 사망 뒤 시간이 멈춘 채 보이므로 모든 움직임은 실제 시간(unscaled)을 쓴다.
public class UI_DeathEnhancementCard : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Header("강화 종류와 표시 문구")]
    [SerializeField] private MetaUpgradeType _type;
    [SerializeField] private string _displayName = "체력";
    [Tooltip("값 위에 붙는 설명. 예: 최대 체력")]
    [SerializeField] private string _statLabel = "최대 체력";
    [Tooltip("누적 보너스를 보여 줄 서식. {0}에 값이 들어간다. 예: +{0:0.##}m/s")]
    [SerializeField] private string _valueFormat = "+{0:0.##}";
    [Tooltip("단계 표시 서식. {0} 현재 단계, {1} 다음 단계, {2} 최대 단계")]
    [SerializeField] private string _levelFormat = "단계 {0} → {1}  /  {2}";
    [Tooltip("최대 단계일 때의 단계 표시 서식. {0} 현재 단계, {1} 최대 단계")]
    [SerializeField] private string _maxLevelFormat = "단계 {0}  /  {1}";

    [Header("카드 구성 요소")]
    [SerializeField] private Button _button;
    [Tooltip("움직임 연출을 받는 자식. 카드의 모든 그림이 이 아래에 있다")]
    [SerializeField] private RectTransform _body;
    [SerializeField] private Image _background;
    [SerializeField] private Image _hoverGlow;
    [SerializeField] private Image _frame;
    [SerializeField] private Image _iconSocket;
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _statText;
    [SerializeField] private TextMeshProUGUI _currentValueText;
    [SerializeField] private TextMeshProUGUI _arrowText;
    [SerializeField] private TextMeshProUGUI _nextValueText;
    [SerializeField] private TextMeshProUGUI _levelText;
    [Tooltip("최대 단계일 때 화살표·다음 값 대신 보이는 MAX 띠")]
    [SerializeField] private GameObject _maxBadge;
    [Tooltip("테두리(_frame)와 같은 색을 따라가는 선. 아이콘 테두리·구분선 등")]
    [SerializeField] private Image[] _outlines;

    [Header("색")]
    [SerializeField] private Color _frameColor = new Color(0.5f, 0.5f, 0.53f, 1f);
    [SerializeField] private Color _frameHoverColor = new Color(0.88f, 0.88f, 0.9f, 1f);
    [SerializeField] private Color _iconColor = new Color(0.66f, 0.66f, 0.69f, 1f);
    [SerializeField] private Color _iconHoverColor = new Color(0.93f, 0.93f, 0.95f, 1f);
    [SerializeField] private Color _hoverGlowColor = new Color(0.76f, 0.79f, 0.86f, 1f);
    [SerializeField, Range(0f, 1f)] private float _hoverGlowAlpha = 0.18f;
    [Tooltip("최대 단계 카드의 모든 그림·글자에 곱하는 색. 투명도를 낮추면 뒤 마법진이 비치므로 밝기로만 누른다")]
    [SerializeField] private Color _maxTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("호버")]
    [SerializeField] private float _hoverLift = 12f;
    [SerializeField] private float _hoverScale = 1.035f;
    [SerializeField] private float _hoverInDuration = 0.18f;
    [SerializeField] private float _hoverOutDuration = 0.22f;
    [Tooltip("다른 카드가 강조될 때의 밝기 비율")]
    [SerializeField, Range(0f, 1f)] private float _dimBrightness = 0.55f;

    [Header("등장")]
    [SerializeField] private float _introRise = 50f;
    [SerializeField] private float _introDuration = 0.5f;
    [SerializeField] private float _introStartScale = 0.96f;

    private UI_DeathEnhancementBoard _board;
    private CanvasGroup _group;
    private Image _flash;
    private Image[] _tintedImages;
    private Color[] _tintedBaseColors;
    private TextMeshProUGUI[] _texts;
    private Color[] _textBaseColors;
    private Vector2 _currentValuePosition;
    private HorizontalAlignmentOptions _currentValueAlignment;
    private bool _isInitialized;

    private bool _isMaxLevel;
    private bool _isLocked;
    private bool _isPointerOver;
    private bool _isSelected;

    // 겹쳐 쓰는 연출 값. LateUpdate에서 한꺼번에 반영한다. 선택 연출이 시작되면(_isLocked) 반영을 멈춘다.
    private float _intro = 1f;
    private float _hover;
    private float _dim;

    private Tween _introTween;
    private Tween _hoverTween;
    private Tween _dimTween;

    public MetaUpgradeType Type => _type;
    public bool IsSelectable => _isInitialized && !_isMaxLevel && !_isLocked;
    public bool IsRawHovered => IsSelectable && (_isPointerOver || _isSelected);
    public RectTransform Body => _body;

    /// UI_DeathEnhancementBoard가 처음 열 때 부른다. 카드가 꺼져 있어도 부를 수 있다.
    public bool Initialize(UI_DeathEnhancementBoard board, Material additive)
    {
        if (_isInitialized) return true;
        if (!Validate()) return false;

        _board = board;
        _group = _body.GetComponent<CanvasGroup>();
        if (_group == null) _group = _body.gameObject.AddComponent<CanvasGroup>();

        // 회색으로 누를 그림과 글자. 바탕·받침은 원래 색을, 테두리·아이콘은 호버 때 색이 바뀌므로 Apply에서 따로 정한다.
        _tintedImages = new[] { _background, _iconSocket };
        _tintedBaseColors = new Color[_tintedImages.Length];
        for (int i = 0; i < _tintedImages.Length; i++)
        {
            _tintedBaseColors[i] = _tintedImages[i] != null ? _tintedImages[i].color : Color.white;
        }

        _texts = new[] { _nameText, _statText, _currentValueText, _arrowText, _nextValueText, _levelText };
        _textBaseColors = new Color[_texts.Length];
        for (int i = 0; i < _texts.Length; i++)
        {
            _textBaseColors[i] = _texts[i] != null ? _texts[i].color : Color.white;
        }

        if (_currentValueText != null)
        {
            _currentValuePosition = _currentValueText.rectTransform.anchoredPosition;
            _currentValueAlignment = _currentValueText.horizontalAlignment;
        }

        if (_hoverGlow != null) _hoverGlow.color = UI_FXUtil.WithAlpha(_hoverGlowColor, 0f);
        BuildFlash(additive);
        _button.onClick.AddListener(HandleClick);

        _isInitialized = true;
        return true;
    }

    // 선택할 때 카드 모양 그대로 번쩍일 그림. 바탕 스프라이트를 쓰고 평소에는 투명하다.
    private void BuildFlash(Material additive)
    {
        if (_background == null) return;

        _flash = UI_FXUtil.CreateImage("FX_CardFlash", _body, _background.sprite,
            new Color(0.9f, 0.92f, 0.96f, 0f), additive, Vector2.zero);
    }

    /// 저장된 단계로 현재·다음 누적 보너스와 단계 문구를 채우고 최대 단계 모양을 정한다. 보드를 열 때마다 부른다.
    public void SetUp(PlayerMetaUpgradeSO metaUpgrade)
    {
        if (!_isInitialized || metaUpgrade == null) return;

        PlayerMetaUpgradeSO.Entry entry = metaUpgrade.Get(_type);
        int level = metaUpgrade.GetLevel(_type);
        int maxLevel = entry.MaxLevel;

        _isMaxLevel = metaUpgrade.IsMaxLevel(_type);
        _isLocked = false;
        _isPointerOver = false;
        _isSelected = false;

        if (_nameText != null) _nameText.text = _displayName;
        if (_statText != null) _statText.text = _statLabel;
        if (_currentValueText != null) _currentValueText.text = FormatValue(level * entry.ValuePerLevel);
        if (_nextValueText != null) _nextValueText.text = FormatValue((level + 1) * entry.ValuePerLevel);
        if (_levelText != null)
        {
            _levelText.text = _isMaxLevel
                ? FormatLevel(_maxLevelFormat, level, maxLevel)
                : FormatLevel(_levelFormat, level, level + 1, maxLevel);
        }

        if (_arrowText != null) _arrowText.gameObject.SetActive(!_isMaxLevel);
        if (_nextValueText != null) _nextValueText.gameObject.SetActive(!_isMaxLevel);
        if (_maxBadge != null) _maxBadge.SetActive(_isMaxLevel);
        // 최대 단계면 화살표·다음 값이 빠지므로 현재 값을 가운데로 옮긴다
        if (_currentValueText != null)
        {
            _currentValueText.rectTransform.anchoredPosition = _isMaxLevel
                ? new Vector2(0f, _currentValuePosition.y)
                : _currentValuePosition;
            _currentValueText.horizontalAlignment = _isMaxLevel
                ? HorizontalAlignmentOptions.Center
                : _currentValueAlignment;
        }

        _button.interactable = !_isMaxLevel;

        UI_FXUtil.SetAlpha(_flash, 0f);
        if (_nextValueText != null) _nextValueText.rectTransform.localScale = Vector3.one;
        KillTweens();
        _hover = 0f;
        _dim = 0f;
        _body.localScale = Vector3.one;
        _body.anchoredPosition = Vector2.zero;
        Apply();
    }

    private string FormatValue(float value)
    {
        try
        {
            return string.Format(_valueFormat, value);
        }
        catch (FormatException)
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementCard)}] {nameof(_valueFormat)} 서식이 잘못되었습니다: {_valueFormat}", this);
            return value.ToString("0.##");
        }
    }

    private string FormatLevel(string format, params object[] args)
    {
        try
        {
            return string.Format(format, args);
        }
        catch (FormatException)
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementCard)}] 단계 서식이 잘못되었습니다: {format}", this);
            return string.Join(" / ", args);
        }
    }

    // 바탕·받침·글자에 tint를 곱한다(최대 단계 회색, 다른 카드 강조 시 어둡게). 원래 투명도는 그대로 둔다.
    // 색이 같으면 Graphic이 다시 그리지 않으므로 매 프레임 불러도 된다.
    private void ApplyTint(Color tint)
    {
        for (int i = 0; i < _tintedImages.Length; i++)
        {
            if (_tintedImages[i] != null) _tintedImages[i].color = _tintedBaseColors[i] * tint;
        }

        for (int i = 0; i < _texts.Length; i++)
        {
            if (_texts[i] == null) continue;

            Color color = _textBaseColors[i] * tint;
            color.a = _textBaseColors[i].a;
            _texts[i].color = color;
        }
    }

    #region 연출

    /// 보드가 열릴 때 delay초 뒤 아래에서 떠오르며 나타난다.
    public void PlayIntro(float delay)
    {
        _introTween?.Kill();
        _intro = 0f;
        Apply();
        _introTween = DOTween.To(() => _intro, value => _intro = value, 1f, _introDuration)
            .SetDelay(delay)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    /// 보드가 부른다. focused면 떠오르며 밝아지고, dimmed면 다른 카드가 강조되어 흐려진다.
    public void SetFocus(bool focused, bool dimmed)
    {
        float hoverTarget = focused ? 1f : 0f;
        if (!Mathf.Approximately(_hover, hoverTarget))
        {
            _hoverTween?.Kill();
            _hoverTween = DOTween.To(() => _hover, value => _hover = value, hoverTarget,
                    focused ? _hoverInDuration : _hoverOutDuration)
                .SetEase(focused ? Ease.OutCubic : Ease.OutQuad)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        float dimTarget = dimmed ? 1f : 0f;
        if (!Mathf.Approximately(_dim, dimTarget))
        {
            _dimTween?.Kill();
            _dimTween = DOTween.To(() => _dim, value => _dim = value, dimTarget, 0.2f)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }

    /// 고른 카드의 연출을 sequence에 넣는다. 앞으로 커지며 테두리가 하얗게 빛나고, 다음 값이 강조된다.
    public void InsertSelected(Sequence sequence, float duration)
    {
        Lock();

        float startScale = _body.localScale.x;
        sequence.Insert(0f, _body.DOScale(startScale * 1.07f, duration * 0.45f).SetEase(Ease.OutBack));
        sequence.Insert(0f, _body.DOAnchorPosY(_body.anchoredPosition.y + 10f, duration * 0.45f).SetEase(Ease.OutCubic));
        sequence.Insert(0f, _group.DOFade(1f, 0.1f));

        if (_frame != null) sequence.Insert(0f, _frame.DOColor(Color.white, duration * 0.2f));
        if (_outlines != null)
        {
            foreach (Image outline in _outlines)
            {
                if (outline != null) sequence.Insert(0f, outline.DOColor(Color.white, duration * 0.2f));
            }
        }

        if (_icon != null) sequence.Insert(0f, _icon.DOColor(Color.white, duration * 0.2f));
        if (_hoverGlow != null)
        {
            sequence.Insert(0f, _hoverGlow.DOFade(Mathf.Max(_hoverGlowAlpha * 2f, 0.6f), duration * 0.2f));
        }

        // 카드 모양 그대로 번쩍이는 옅은 빛
        if (_flash != null)
        {
            _flash.rectTransform.SetAsLastSibling();
            UI_FXUtil.SetAlpha(_flash, 0.5f);
            sequence.Insert(0f, _flash.DOFade(0f, duration * 0.8f).SetEase(Ease.OutQuad));
        }

        if (_nextValueText != null)
        {
            RectTransform next = _nextValueText.rectTransform;
            sequence.Insert(0f, next.DOPunchScale(Vector3.one * 0.18f, duration * 0.6f, 6, 0.6f));
        }
    }

    /// 고르지 않은 카드의 연출을 sequence에 넣는다. 흐려지며 가라앉는다.
    public void InsertDismissed(Sequence sequence, float duration)
    {
        Lock();

        sequence.Insert(0f, _group.DOFade(0f, duration * 0.7f).SetEase(Ease.InQuad));
        sequence.Insert(0f, _body.DOAnchorPosY(_body.anchoredPosition.y - 24f, duration).SetEase(Ease.InQuad));
        sequence.Insert(0f, _body.DOScale(_body.localScale.x * 0.95f, duration).SetEase(Ease.OutQuad));
    }

    // 선택 연출이 시작되면 호버·등장 값 반영을 멈추고 더는 고를 수 없게 한다.
    private void Lock()
    {
        _isLocked = true;
        KillTweens();
        _button.interactable = false;
    }

    private void LateUpdate()
    {
        if (!_isInitialized || _isLocked) return;

        Apply();
    }

    private void Apply()
    {
        float hover = _isMaxLevel ? 0f : _hover;
        float lift = Mathf.Lerp(-_introRise, 0f, _intro) + _hoverLift * hover;
        float scale = Mathf.Lerp(_introStartScale, 1f, _intro) * Mathf.Lerp(1f, _hoverScale, hover);
        _body.anchoredPosition = new Vector2(0f, lift);
        _body.localScale = new Vector3(scale, scale, 1f);

        _group.alpha = _intro;

        Color tint = (_isMaxLevel ? _maxTint : Color.white) * Mathf.Lerp(1f, _dimBrightness, _dim);
        tint.a = 1f;
        ApplyTint(tint);
        Color frameColor = Color.Lerp(_frameColor, _frameHoverColor, hover) * tint;
        if (_frame != null) _frame.color = frameColor;
        if (_outlines != null)
        {
            foreach (Image outline in _outlines)
            {
                if (outline != null) outline.color = frameColor;
            }
        }

        if (_icon != null) _icon.color = Color.Lerp(_iconColor, _iconHoverColor, hover) * tint;
        if (_hoverGlow != null) UI_FXUtil.SetAlpha(_hoverGlow, _hoverGlowAlpha * hover);
    }

    private void KillTweens()
    {
        _introTween?.Kill();
        _hoverTween?.Kill();
        _dimTween?.Kill();
        _introTween = null;
        _hoverTween = null;
        _dimTween = null;
    }

    private void OnDisable()
    {
        KillTweens();
        _isPointerOver = false;
        _isSelected = false;
    }

    #endregion

    #region 입력

    private void HandleClick()
    {
        if (_board != null) _board.RequestSelect(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOver = true;
        NotifyBoard();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOver = false;
        NotifyBoard();
    }

    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
        NotifyBoard();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
        NotifyBoard();
    }

    private void NotifyBoard()
    {
        if (_board != null && _isInitialized) _board.OnCardFocusChanged(this);
    }

    #endregion

    // Inspector에서 할당해야 하는 참조를 검사한다. 표시만 하는 그림·글자는 비어 있어도 동작한다.
    private bool Validate()
    {
        bool isValid = true;

        if (_button == null)
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementCard)}] {nameof(_button)}이 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_body == null)
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementCard)}] {nameof(_body)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        return isValid;
    }
}
