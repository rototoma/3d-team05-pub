using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 증강 카드 한 장의 연출(등장, 호버, 다른 카드가 강조될 때 어두워지기).
// 카드의 데이터 표시와 선택은 UI_Augmentation이 그대로 맡고, 이 컴포넌트는 보이는 모습만 바꾼다.
// 어느 카드를 강조할지는 UI_AugmentBoardFX가 정한다. 이 카드는 마우스·키보드·컨트롤러 포커스가 바뀌었다고 알리기만 한다.
// 카드 위치는 HorizontalLayoutGroup이 정하므로, 보드가 열려 있는 동안 UI_AugmentBoardFX가 레이아웃을 멈추고
// 이 컴포넌트가 (레이아웃이 정한 자리 + 등장·호버 오프셋)으로 위치를 직접 정한다.
// 시간이 멈춘 채 보이므로 모든 움직임은 실제 시간(unscaled)을 쓴다.
public class UI_AugmentCardFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    // 런타임에 만드는 연출 오브젝트 이름. 선택 연출에서 복제한 카드에서 같은 이름으로 찾는다.
    public const string DimName = "FX_Dim";
    public const string IconParticlesName = "FX_IconParticles";

    public struct CloneParts
    {
        public CanvasGroup Group;
        public Image Background;
        public Image HoverGlow;
        public Image Frame;
        public Image Dim;
        public GameObject IconParticles;
    }

    [Header("카드 구성 요소")]
    [Tooltip("카드 바탕. 어둡게 하기와 선택 섬광이 이 모양을 따른다")]
    [SerializeField] private Image _background;
    [SerializeField] private Image _hoverGlow;
    [SerializeField] private Image _frame;
    [Tooltip("프레임과 같은 색으로 호버되는 이미지 (구분선·아이콘 테두리 등). 비워 두면 프레임만 바뀐다")]
    [SerializeField] private Image[] _accentImages;
    [Tooltip("아이콘 뒤 원형 바탕")]
    [SerializeField] private Image _iconBack;
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _nameText;

    [Header("호버")]
    [SerializeField] private float _hoverLift = 10f;
    [SerializeField] private float _hoverScale = 1.04f;
    [SerializeField] private float _hoverInDuration = 0.18f;
    [SerializeField] private float _hoverOutDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float _hoverGlowAlpha = 0.7f;
    [Tooltip("호버 글로우의 색. 투명도는 _hoverGlowAlpha가 정한다")]
    [SerializeField] private Color _hoverGlowColor = new Color(0.96f, 0.93f, 0.86f, 1f);
    [Tooltip("프레임 이미지(은·금·프리즘)의 색이 그대로 보이도록 무채색을 쓴다")]
    [SerializeField] private Color _frameHoverColor = Color.white;
    [Tooltip("호버 중 아이콘 바탕을 흰색 쪽으로 밝히는 비율. 바탕 색은 증강 분류마다 달라 비율로 정한다")]
    [SerializeField, Range(0f, 1f)] private float _iconBackHoverBrighten = 0.3f;
    [SerializeField] private Color _nameHoverColor = new Color(0.98f, 0.94f, 0.84f, 1f);
    [Tooltip("다른 카드가 강조될 때 낮출 밝기 비율")]
    [SerializeField, Range(0f, 1f)] private float _dimAmount = 0.18f;
    [Tooltip("호버 중 위아래로 떠다니는 폭(px)과 한 번 오르내리는 시간(초)")]
    [SerializeField] private float _floatAmplitude = 3f;
    [SerializeField] private float _floatPeriod = 2.6f;

    [Header("아이콘 주변")]
    [SerializeField] private float _iconGlowSize = 280f;
    [Tooltip("호버 중 아이콘 뒤 빛 번짐의 투명도. 은은하게 맥동한다")]
    [SerializeField, Range(0f, 1f)] private float _iconGlowAlpha = 0.35f;
    [Tooltip("호버 중 아이콘 주변에서 초당 뿌릴 입자 수")]
    [SerializeField] private float _iconParticleRate = 10f;

    [Header("등장")]
    [SerializeField] private float _introRise = 70f;
    [SerializeField] private float _introDuration = 0.34f;
    [SerializeField] private float _introStartScale = 0.94f;
    [Tooltip("카드가 떠오르기 시작한 뒤 아이콘이 빛과 함께 나타나기까지(초)")]
    [SerializeField] private float _iconPopDelay = 0.16f;
    [SerializeField] private float _iconPopDuration = 0.32f;

    private UI_AugmentBoardFX _board;
    private RectTransform _rect;
    private CanvasGroup _group;
    private Sprite _glowSprite;
    private Sprite _sparkleSprite;
    private Color _gold;          // 아이콘 빛 번짐·입자 색. 보드 공용 금색, 또는 SetAccentColors로 받은 분류 색
    private bool _hasAccentGlow;  // SetAccentColors로 분류 색을 받았는지

    private Image _iconGlow;
    private Image _iconBurst;
    private Image _dim;
    private UI_FXParticles _iconParticles;

    private Color _frameBaseColor;
    // 프레임 색(호버 반영)에 배율 색을 곱해 칠하는 이미지. 카드 내용에 따라 바뀌므로 UI_Augmentation이 런타임에 등록한다 (중첩 마름모 등)
    private readonly List<Image> _accentTintImages = new List<Image>();
    private readonly List<Color> _accentTints = new List<Color>();
    private Color _iconBackBaseColor;
    private Color _nameBaseColor;
    private Color _iconBaseColor;

    private bool _isInitialized;
    private bool _hasBasePosition;
    private Vector2 _basePosition;

    // 겹쳐 쓰는 연출 값. LateUpdate에서 한꺼번에 반영한다.
    private float _introOffset;
    private float _introScale = 1f;
    private float _introAlpha = 1f;
    private float _iconPop = 1f;
    private float _hover;
    private float _dimWeight;

    private bool _isPointerOver;
    private bool _isSelected;
    private bool _isFocused;
    private bool _isDimmed;
    private float _particleCarry;

    private Sequence _introSequence;
    private Tween _hoverTween;
    private Tween _dimTween;

    public RectTransform Rect => _rect;
    public bool IsRawHovered => _isPointerOver || _isSelected;
    public int LastPointerUpFrame { get; private set; } = -1;

    /// UI_AugmentBoardFX가 Awake에서 부른다. 카드가 꺼져 있어도 부를 수 있다.
    public void Initialize(UI_AugmentBoardFX board, Sprite glowSprite, Sprite sparkleSprite, Material additive, Color gold)
    {
        if (_isInitialized) return;

        _board = board;
        _rect = (RectTransform)transform;
        _glowSprite = glowSprite;
        _sparkleSprite = sparkleSprite;
        // 카드 내용(분류 색)이 먼저 채워졌다면 그 색을 유지한다
        if (!_hasAccentGlow) _gold = gold;

        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

        if (_frame != null) _frameBaseColor = _frame.color;
        if (_iconBack != null) _iconBackBaseColor = _iconBack.color;
        if (_nameText != null) _nameBaseColor = _nameText.color;
        if (_icon != null) _iconBaseColor = _icon.color;
        if (_hoverGlow != null) _hoverGlow.color = UI_FXUtil.WithAlpha(_hoverGlowColor, 0f);

        BuildIconFX(additive);
        BuildDim();

        _isInitialized = true;
    }

    private void BuildIconFX(Material additive)
    {
        if (_icon == null) return;

        RectTransform iconRect = _icon.rectTransform;

        // 아이콘 뒤: 빛 번짐, 등장 섬광. 아이콘이 잘 보이도록 아이콘 뒤에 문양은 두지 않는다.
        RectTransform back = CreateIconLayer("FX_IconBack", iconRect);
        back.SetSiblingIndex(iconRect.GetSiblingIndex());
        _iconGlow = UI_FXUtil.CreateImage("FX_IconGlow", back, _glowSprite, UI_FXUtil.WithAlpha(_gold, 0f), additive,
            new Vector2(_iconGlowSize, _iconGlowSize));
        _iconBurst = UI_FXUtil.CreateImage("FX_IconBurst", back, _glowSprite, UI_FXUtil.WithAlpha(Color.white, 0f), additive,
            new Vector2(_iconGlowSize, _iconGlowSize));

        // 아이콘 앞: 입자
        RectTransform front = CreateIconLayer(IconParticlesName, iconRect);
        front.SetSiblingIndex(iconRect.GetSiblingIndex() + 1);
        _iconParticles = new UI_FXParticles(front, additive);
    }

    // 아이콘과 같은 자리·크기의 빈 레이어를 카드 바로 아래에 만든다.
    private RectTransform CreateIconLayer(string layerName, RectTransform iconRect)
    {
        RectTransform layer = UI_FXUtil.CreateLayer(layerName, _rect);
        layer.anchorMin = iconRect.anchorMin;
        layer.anchorMax = iconRect.anchorMax;
        layer.pivot = iconRect.pivot;
        layer.anchoredPosition = iconRect.anchoredPosition;
        layer.sizeDelta = iconRect.sizeDelta;
        return layer;
    }

    // 카드 바탕과 같은 모양의 검은 막. 다른 카드가 강조될 때 이 카드를 어둡게 한다.
    private void BuildDim()
    {
        if (_background == null) return;

        _dim = UI_FXUtil.CreateImage(DimName, _rect, _background.sprite, new Color(0f, 0f, 0f, 0f), null, Vector2.zero);
        _dim.type = _background.type;
        _dim.preserveAspect = _background.preserveAspect;
        _dim.pixelsPerUnitMultiplier = _background.pixelsPerUnitMultiplier;
        _dim.rectTransform.SetAsLastSibling();
    }

    private void OnEnable()
    {
        if (!_isInitialized) return;

        // 보드가 열릴 때마다 지난 상태를 지우고, 등장 연출이 시작될 때까지 가려 둔다.
        KillTweens();
        _iconParticles?.Clear();
        _isPointerOver = false;
        _isSelected = false;
        _isFocused = false;
        _isDimmed = false;
        _hover = 0f;
        _dimWeight = 0f;
        _hasBasePosition = false;
        _introAlpha = 0f;
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
    }

    // 보이는 상태는 그대로 둔다. 보드가 꺼지는 순간 UI_AugmentBoardFX가 이 모습 그대로 복제해 선택 연출을 하기 때문이다.
    private void OnDisable()
    {
        KillTweens();
        _isPointerOver = false;
        _isSelected = false;
    }

    /// 보드가 열린 직후 UI_AugmentBoardFX가 부른다. basePosition은 레이아웃이 정한 자리.
    public void BeginIntro(Vector2 basePosition, float delay)
    {
        _basePosition = basePosition;
        _hasBasePosition = true;

        _introOffset = -_introRise;
        _introScale = _introStartScale;
        _introAlpha = 0f;
        _iconPop = 0f;
        if (_iconBurst != null) UI_FXUtil.SetAlpha(_iconBurst, 0f);
        Apply();

        _introSequence?.Kill();
        _introSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        _introSequence.Insert(delay, DOTween.To(() => _introOffset, v => _introOffset = v, 0f, _introDuration).SetEase(Ease.OutCubic));
        _introSequence.Insert(delay, DOTween.To(() => _introScale, v => _introScale = v, 1f, _introDuration).SetEase(Ease.OutBack));
        _introSequence.Insert(delay, DOTween.To(() => _introAlpha, v => _introAlpha = v, 1f, _introDuration * 0.6f).SetEase(Ease.OutQuad));
        _introSequence.InsertCallback(delay + _introDuration * 0.5f, () => _group.blocksRaycasts = true);

        float popAt = delay + _iconPopDelay;
        _introSequence.InsertCallback(popAt, PlayIconBurst);
        _introSequence.Insert(popAt, DOTween.To(() => _iconPop, v => _iconPop = v, 1f, _iconPopDuration).SetEase(Ease.OutBack));
    }

    // 아이콘이 나타날 때 작은 빛이 번지고 반짝이가 튄다.
    private void PlayIconBurst()
    {
        if (_iconBurst != null)
        {
            RectTransform burst = _iconBurst.rectTransform;
            burst.localScale = Vector3.one * 0.3f;
            UI_FXUtil.SetAlpha(_iconBurst, 0.95f);
            burst.DOScale(1.5f, 0.45f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            _iconBurst.DOFade(0f, 0.45f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
        }

        for (int i = 0; i < 8; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            EmitIconParticle(dir * 20f, dir * Random.Range(60f, 110f), Random.Range(0.4f, 0.7f));
        }
    }

    /// 보드가 정한 강조 상태. focused는 이 카드가 강조되는지, dimmed는 다른 카드가 강조되어 이 카드가 어두워지는지.
    public void SetFocus(bool focused, bool dimmed)
    {
        if (focused != _isFocused)
        {
            _isFocused = focused;
            _hoverTween?.Kill();
            _hoverTween = DOTween.To(() => _hover, v => _hover = v, focused ? 1f : 0f, focused ? _hoverInDuration : _hoverOutDuration)
                .SetEase(focused ? Ease.OutCubic : Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        if (dimmed != _isDimmed)
        {
            _isDimmed = dimmed;
            _dimTween?.Kill();
            _dimTween = DOTween.To(() => _dimWeight, v => _dimWeight = v, dimmed ? 1f : 0f, dimmed ? _hoverInDuration : _hoverOutDuration)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }

    private void LateUpdate()
    {
        if (!_isInitialized) return;

        EmitHoverParticles(Time.unscaledDeltaTime);
        Apply();
    }

    private void Apply()
    {
        float h = _hover;
        float time = Time.unscaledTime;

        if (_hasBasePosition)
        {
            float bob = _floatPeriod > 0f ? Mathf.Sin(time * Mathf.PI * 2f / _floatPeriod) * _floatAmplitude * h : 0f;
            _rect.anchoredPosition = _basePosition + new Vector2(0f, _introOffset + _hoverLift * h + bob);
        }

        float scale = _introScale * Mathf.LerpUnclamped(1f, _hoverScale, h);
        _rect.localScale = new Vector3(scale, scale, 1f);
        _group.alpha = _introAlpha;

        if (_hoverGlow != null) UI_FXUtil.SetAlpha(_hoverGlow, _hoverGlowAlpha * h);
        ApplyAccentColor(Color.LerpUnclamped(_frameBaseColor, _frameHoverColor, h));
        if (_iconBack != null) _iconBack.color = GetIconBackColor(h);
        if (_nameText != null) _nameText.color = Color.LerpUnclamped(_nameBaseColor, _nameHoverColor, h);
        if (_dim != null) UI_FXUtil.SetAlpha(_dim, _dimAmount * _dimWeight);

        float pulse = Mathf.Sin(time * 2.4f);
        if (_iconGlow != null) UI_FXUtil.SetAlpha(_iconGlow, _iconGlowAlpha * h * (0.85f + 0.15f * pulse));

        if (_icon != null)
        {
            float iconScale = Mathf.LerpUnclamped(0.4f, 1f, _iconPop);
            _icon.rectTransform.localScale = new Vector3(iconScale, iconScale, 1f);
            _icon.color = UI_FXUtil.WithAlpha(_iconBaseColor, _iconBaseColor.a * Mathf.Clamp01(_iconPop));
        }
    }

    /// UI_Augmentation이 카드 내용을 채울 때 부른다. 증강 분류에 따라 바뀌는 아이콘 바탕 색을 호버 연출의 기준으로 삼는다.
    public void SetIconBackColor(Color color)
    {
        _iconBackBaseColor = color;
        if (_iconBack != null) _iconBack.color = GetIconBackColor(_hover);
    }

    /// 이 카드의 빛 색. 분류별 스타일이면 그 분류 색(SetAccentColors), 아니면 보드 공용 금색이다.
    /// 보드가 이 카드를 고른 선택 연출(테두리 빛·에너지 파동)을 같은 색으로 칠할 때 쓴다.
    public Color GlowColor => _gold;

    /// UI_Augmentation이 증강 분류별 스타일로 카드를 채울 때 부른다.
    /// 호버 테두리(_hoverGlow)를 그 카드 모양에 맞춘 이미지로 바꾸고 분류 색으로 칠한다. sprite가 비어 있으면 색만 바꾼다.
    public void SetHoverGlow(Sprite sprite, Color color)
    {
        _hoverGlowColor = color;
        if (_hoverGlow == null) return;

        if (sprite != null) _hoverGlow.sprite = sprite;
        _hoverGlow.color = UI_FXUtil.WithAlpha(color, _hoverGlow.color.a);
    }

    /// UI_Augmentation이 증강 분류별 색(빛·어둠·공통)으로 카드를 칠할 때 부른다.
    /// 프레임과 강조 이미지(구분선·아이콘 테두리)의 기본 색과 호버 색을 바꾼다.
    public void SetAccentColors(Color baseColor, Color hoverColor)
    {
        _frameBaseColor = baseColor;
        _frameHoverColor = hoverColor;

        // 아이콘 뒤 빛 번짐과 아이콘 입자도 분류 색을 따른다 (보드 공용 금색 대신)
        _gold = baseColor;
        _hasAccentGlow = true;
        if (_iconGlow != null) _iconGlow.color = UI_FXUtil.WithAlpha(baseColor, _iconGlow.color.a);
        ApplyAccentColor(Color.LerpUnclamped(_frameBaseColor, _frameHoverColor, _hover));
    }

    /// UI_Augmentation이 카드 내용을 채울 때 부른다. 등록했던 배율 이미지를 모두 지운다.
    public void ClearAccentTintImages()
    {
        _accentTintImages.Clear();
        _accentTints.Clear();
    }

    /// 프레임과 같이 호버되는 이미지를 등록한다. 색은 (지금 프레임 색 × tint)이 되고, 호버 정도에 따라 함께 바뀐다.
    /// tint의 알파로 투명도를 따로 정할 수 있다 (예: 빈 중첩 마름모는 60%).
    public void AddAccentTintImage(Image image, Color tint)
    {
        if (image == null) return;

        _accentTintImages.Add(image);
        _accentTints.Add(tint);
        image.color = Color.LerpUnclamped(_frameBaseColor, _frameHoverColor, _hover) * tint;
    }

    private void ApplyAccentColor(Color color)
    {
        if (_frame != null) _frame.color = color;

        for (int i = 0; i < _accentTintImages.Count; i++)
        {
            if (_accentTintImages[i] != null) _accentTintImages[i].color = color * _accentTints[i];
        }

        if (_accentImages == null) return;

        foreach (Image image in _accentImages)
        {
            if (image != null) image.color = color;
        }
    }

    private Color GetIconBackColor(float hover)
    {
        Color hoverColor = Color.Lerp(_iconBackBaseColor, Color.white, _iconBackHoverBrighten);
        hoverColor.a = _iconBackBaseColor.a;
        return Color.LerpUnclamped(_iconBackBaseColor, hoverColor, hover);
    }

    private void EmitHoverParticles(float deltaTime)
    {
        if (_iconParticles == null || _hover < 0.5f)
        {
            _particleCarry = 0f;
            return;
        }

        _particleCarry += _iconParticleRate * Mathf.Min(deltaTime, 0.05f);
        while (_particleCarry >= 1f)
        {
            _particleCarry -= 1f;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(50f, 95f);
            Vector2 drift = new Vector2(Random.Range(-12f, 12f), Random.Range(30f, 70f));
            EmitIconParticle(start, drift, Random.Range(0.8f, 1.3f));
        }
    }

    private void EmitIconParticle(Vector2 start, Vector2 drift, float lifetime)
    {
        if (_iconParticles == null) return;

        bool isSparkle = Random.value < 0.45f;
        _iconParticles.Emit(new UI_FXParticles.Particle
        {
            Sprite = isSparkle ? _sparkleSprite : _glowSprite,
            Color = Color.Lerp(_gold, Color.white, Random.Range(0f, 0.4f)),
            Position = start,
            Drift = drift,
            Size = isSparkle ? Random.Range(16f, 26f) : Random.Range(8f, 16f),
            Lifetime = lifetime,
            EndScale = Random.Range(0f, 0.3f),
            Spin = Random.Range(-120f, 120f),
        });
    }

    /// 복제한 카드에서 선택 연출에 쓸 부분을 찾는다. 복제본은 Awake 전(꺼진 상태)이어야 한다.
    public CloneParts GetCloneParts()
    {
        Transform dim = transform.Find(DimName);
        Transform particles = transform.Find(IconParticlesName);

        return new CloneParts
        {
            Group = GetComponent<CanvasGroup>(),
            Background = _background,
            HoverGlow = _hoverGlow,
            Frame = _frame,
            Dim = dim != null ? dim.GetComponent<Image>() : null,
            IconParticles = particles != null ? particles.gameObject : null,
        };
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

    // 클릭으로 고른 카드를 보드가 알아내는 데 쓴다. (버튼 클릭은 손을 뗀 프레임에 일어난다)
    public void OnPointerUp(PointerEventData eventData)
    {
        LastPointerUpFrame = Time.frameCount;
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
        if (_board != null) _board.OnCardHoverChanged(this);
    }

    private void KillTweens()
    {
        _introSequence?.Kill();
        _introSequence = null;
        _hoverTween?.Kill();
        _hoverTween = null;
        _dimTween?.Kill();
        _dimTween = null;
    }

    private void OnValidate()
    {
        _hoverInDuration = Mathf.Max(0.01f, _hoverInDuration);
        _hoverOutDuration = Mathf.Max(0.01f, _hoverOutDuration);
    }
}
