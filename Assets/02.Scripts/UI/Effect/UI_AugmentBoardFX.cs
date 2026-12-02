using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 증강 선택 보드의 연출 전체를 맡는다. (레벨업 섬광 → 보드 등장 → 카드 호버 조율 → 선택 연출 → 게임 재개)
// 보드(UI_AugmentationPanel)와 AugmentationManager는 고치지 않고, 보드가 켜지고 꺼지는 순간을 지켜보며 연출만 덧붙인다.
// - 보드가 켜지는 순간 = 레벨업. 섬광·비네트·입자·효과음 → 마법진 → 제목 → 카드 순서로 드러낸다.
// - 보드가 꺼지는 순간 = 증강 선택. Manager가 고르자마자 보드를 끄므로, 꺼지는 순간 카드를 복제해 두고
//   이 오브젝트(오버레이) 위에서 선택 연출을 재생한다.
//   Manager가 일시정지를 풀면, TimeScaleManager에 아주 느린 배율에서 1배까지 올리는 요청을 걸어 서서히 재개한다.
// 이 오브젝트는 LumenHUD 아래에서 보드보다 뒤 순서(위에 그려짐)에 두고 화면을 꽉 채운다. 끄지 않는다.
// 보드가 떠 있는 동안 시간이 멈춰 있으므로 모든 연출은 실제 시간(unscaled)으로 움직인다.
public class UI_AugmentBoardFX : MonoBehaviour
{
    private enum DigitKey
    {
        None = -1,
        One = 0,
        Two = 1,
        Three = 2,
    }

    // 보드가 꺼지는 순간 복제해 둔 모습과 고른 카드. 다음 LateUpdate에서 선택 연출로 재생한다.
    private class UI_PendingSelection
    {
        public GameObject Holder;
        public RectTransform SelectedClone;
        public readonly List<RectTransform> OtherClones = new List<RectTransform>();
        public RectTransform HeaderClone;
        // 선택 연출(테두리 빛·카드 섬광·에너지 파동) 색. 고른 카드의 빛 색(증강 분류 색 등)
        public Color Color;
    }

    [Header("보드")]
    [SerializeField] private UI_AugmentationPanel _panel;
    [Tooltip("카드를 늘어놓는 레이아웃. 보드가 떠 있는 동안 멈추고 카드 위치를 연출이 직접 정한다")]
    [SerializeField] private HorizontalLayoutGroup _cardLayout;
    [SerializeField] private UI_AugmentCardFX[] _cards;
    [SerializeField] private RectTransform _header;
    [SerializeField] private RectTransform _title;

    [Header("공용 리소스")]
    [SerializeField] private Material _additiveMaterial;
    [SerializeField] private Sprite _magicCircleSprite;
    [SerializeField] private Sprite _ringSprite;
    [SerializeField] private Sprite _vignetteSprite;
    [SerializeField] private Sprite _lineSprite;
    [SerializeField] private Sprite _glowSprite;
    [SerializeField] private Sprite _sparkleSprite;
    [Tooltip("카드 아이콘 빛의 기본 금색. 선택 연출(테두리 빛·에너지 파동)은 고른 카드의 빛 색을 따르며, 분류별 스타일을 쓰지 않는 카드는 이 색이 된다")]
    [SerializeField] private Color _gold = new Color(0.93f, 0.87f, 0.74f, 1f);
    [Tooltip("보드 등장 연출(섬광·비네트·마법진·제목 선·가장자리 입자) 색. 빛·어둠·공통 어느 증강에도 치우치지 않게 흰색")]
    [SerializeField] private Color _introColor = Color.white;

    [Header("레벨업 순간")]
    [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.45f;
    [SerializeField] private float _flashDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float _vignettePeakAlpha = 0.22f;
    [SerializeField, Range(0f, 1f)] private float _vignetteHoldAlpha = 0.05f;
    [SerializeField] private int _edgeBurstCount = 44;
    [Tooltip("보드가 떠 있는 동안 화면 가장자리에서 초당 뿌릴 입자 수")]
    [SerializeField] private float _edgeAmbientRate = 6f;

    [Header("보드 등장")]
    [SerializeField] private float _circleSize = 1000f;
    [SerializeField] private float _circleExpandDuration = 0.4f;
    [SerializeField, Range(0f, 1f)] private float _circlePeakAlpha = 0.8f;
    [SerializeField, Range(0f, 1f)] private float _circleHoldAlpha = 0.18f;
    [SerializeField] private float _circleSpinSpeed = 6f; // 도/초
    [SerializeField] private float _titleDelay = 0.1f;
    [SerializeField] private float _titleLineWidth = 620f;
    [Tooltip("제목 가운데 기준, 제목 선의 세로 위치(px)")]
    [SerializeField] private float _titleLineOffsetY = -40f;
    [SerializeField] private float _firstCardDelay = 0.18f;
    [SerializeField] private float _cardInterval = 0.11f;

    [Header("선택")]
    [SerializeField] private float _selectScale = 1.15f;
    [SerializeField] private float _borderRunDuration = 0.45f;
    [Tooltip("선택한 지 이 시간(초) 뒤 카드가 에너지로 모여 플레이어에게 날아간다")]
    [SerializeField] private float _waveDelay = 0.45f;
    [SerializeField] private float _waveTravelDuration = 0.38f;
    [Tooltip("플레이어를 찾지 못할 때(UI 테스트 씬) 에너지 파동이 향할 곳. 비우면 화면 아래쪽 가운데")]
    [SerializeField] private RectTransform _waveFallbackTarget;
    [Tooltip("에너지 파동이 향할 플레이어 위치 보정(월드). 발밑이 아니라 몸통 쪽을 노린다")]
    [SerializeField] private Vector3 _playerTargetOffset = new Vector3(0f, 1.2f, 0f);

    [Header("게임 재개")]
    [Tooltip("끄면 Manager가 되돌린 배율로 곧바로 재개한다")]
    [SerializeField] private bool _useResumeRamp = true;
    [Tooltip("재개를 시작할 때의 배율. 다른 요청(슬로모션 등)이 더 느리면 TimeScaleManager가 그쪽을 따른다")]
    [SerializeField, Range(0.01f, 1f)] private float _resumeStartScale = 0.05f;
    [SerializeField] private float _resumeRampDuration = 0.9f;

    // 효과음은 SoundManager의 UI 사운드 라이브러리(UISoundLibrary) 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    // UI 소리라 시간이 멈춰도 들린다. 키를 비우면 그 순간에는 소리를 내지 않는다.
    [Header("효과음 키 (UISoundLibrary)")]
    [Tooltip("보드가 열리는 순간의 섬광")]
    [SerializeField] private string _levelUpImpactSfxKey = "UI_Augment_OpenFlash";
    [Tooltip("섬광 직후 마법진이 퍼질 때의 상승음")]
    [SerializeField] private string _levelUpRiseSfxKey = "UI_Augment_OpenRise";
    [Tooltip("카드가 한 장씩 떠오를 때. 카드마다 음이 조금씩 올라간다")]
    [SerializeField] private string _cardAppearSfxKey = "UI_Augment_CardAppear";
    [Tooltip("마우스·키보드·컨트롤러로 강조하는 카드가 다른 카드로 바뀔 때")]
    [SerializeField] private string _cardHoverSfxKey = "UI_Button_Hover";
    [SerializeField] private string _selectSfxKey = "UI_Augment_Select";
    [Tooltip("에너지 파동이 플레이어에게 닿을 때")]
    [SerializeField] private string _waveArriveSfxKey = "UI_Augment_WaveArrive";
    [SerializeField] private float _riseDelay = 0.05f;
    [SerializeField] private float _cardPitchStep = 0.06f;

    private readonly List<UI_AugmentCardFX> _visibleCards = new List<UI_AugmentCardFX>();

    private RectTransform _overlay;
    private UI_AugmentPanelWatcher _watcher;
    private Image _panelBackground;

    private Image _vignette;
    private Image _flash;
    private RectTransform _selectionLayer;
    private UI_FXParticles _edgeParticles;
    private UI_FXParticles _waveParticles;

    private RectTransform _circle;
    private Image _circleImage;
    private RectTransform _innerCircle;
    private Image _innerCircleImage;
    private Image _circleRing;
    private CanvasGroup _headerGroup;
    private Image _titleLine;
    private Image[] _titleLineTips;

    private Sequence _openSequence;
    private Tween _vignetteTween;
    private UI_AugmentCardFX _focusedCard;
    private UI_PendingSelection _pendingSelection;
    private bool _isOpen;
    private bool _isOpenPending;
    private bool _isValid;
    private float _edgeCarry;

    // 게임 재개(시간 배율을 서서히 올리기). TimeScaleManager에 건 요청
    private TimeScaleHandle _resumeRamp;

    private void Awake()
    {
        _isValid = Validate();
        if (!_isValid) return;

        _overlay = (RectTransform)transform;
        CanvasGroup overlayGroup = GetComponent<CanvasGroup>();
        if (overlayGroup == null) overlayGroup = gameObject.AddComponent<CanvasGroup>();
        overlayGroup.blocksRaycasts = false;
        overlayGroup.interactable = false;

        _panelBackground = _panel.GetComponent<Image>();

        BuildOverlay();
        BuildBoardBack();
        BuildTitleLine();

        foreach (UI_AugmentCardFX card in _cards)
        {
            card.Initialize(this, _glowSprite, _sparkleSprite, _additiveMaterial, _gold);
        }

        // 보드는 꺼진 채 시작한다. 붙이는 순간 켜져 있다면 바로 Enabled가 불린다.
        _watcher = _panel.gameObject.AddComponent<UI_AugmentPanelWatcher>();
        _watcher.Enabled += HandlePanelEnabled;
        _watcher.Disabled += HandlePanelDisabled;
        if (_panel.gameObject.activeInHierarchy) HandlePanelEnabled();
    }

    private void OnDestroy()
    {
        if (_watcher != null)
        {
            _watcher.Enabled -= HandlePanelEnabled;
            _watcher.Disabled -= HandlePanelDisabled;
        }

        // 레이아웃을 멈춘 채로 남기지 않는다.
        if (_cardLayout != null) _cardLayout.enabled = true;

        // 재개 도중 사라지면(씬 전환 등) 느린 배율이 남지 않게 요청을 해제한다.
        _resumeRamp?.Release();
        _resumeRamp = null;
    }

    #region 준비

    private void BuildOverlay()
    {
        _vignette = UI_FXUtil.CreateImage("FX_Vignette", _overlay, _vignetteSprite, UI_FXUtil.WithAlpha(_introColor, 0f),
            _additiveMaterial, Vector2.zero);
        _edgeParticles = new UI_FXParticles(UI_FXUtil.CreateLayer("FX_EdgeParticles", _overlay), _additiveMaterial);
        _selectionLayer = UI_FXUtil.CreateLayer("FX_Selection", _overlay);
        _waveParticles = new UI_FXParticles(UI_FXUtil.CreateLayer("FX_WaveParticles", _overlay), _additiveMaterial);
        _flash = UI_FXUtil.CreateImage("FX_Flash", _overlay, null, UI_FXUtil.WithAlpha(_introColor, 0f), _additiveMaterial,
            Vector2.zero);
    }

    // 카드 뒤에서 확장하는 마법진. 보드의 바탕 바로 위(첫 자식)에 둔다.
    private void BuildBoardBack()
    {
        RectTransform back = UI_FXUtil.CreateLayer("FX_BoardBack", _panel.transform);
        back.SetAsFirstSibling();

        _circleRing = UI_FXUtil.CreateImage("FX_CircleRing", back, _ringSprite, UI_FXUtil.WithAlpha(_introColor, 0f),
            _additiveMaterial, new Vector2(_circleSize, _circleSize));
        _circleImage = UI_FXUtil.CreateImage("FX_MagicCircle", back, _magicCircleSprite, UI_FXUtil.WithAlpha(_introColor, 0f),
            _additiveMaterial, new Vector2(_circleSize, _circleSize));
        _circle = _circleImage.rectTransform;
        _innerCircleImage = UI_FXUtil.CreateImage("FX_MagicCircleInner", back, _magicCircleSprite,
            UI_FXUtil.WithAlpha(_introColor, 0f), _additiveMaterial, new Vector2(_circleSize * 0.56f, _circleSize * 0.56f));
        _innerCircle = _innerCircleImage.rectTransform;
    }

    // 제목 아래 가운데에서 양옆으로 뻗는 흰색 선과 선 끝의 빛.
    private void BuildTitleLine()
    {
        _headerGroup = _header.GetComponent<CanvasGroup>();
        if (_headerGroup == null) _headerGroup = _header.gameObject.AddComponent<CanvasGroup>();

        _titleLine = UI_FXUtil.CreateImage("FX_TitleLine", _header, _lineSprite, _introColor, _additiveMaterial,
            new Vector2(_titleLineWidth, 14f));
        RectTransform lineRect = _titleLine.rectTransform;
        lineRect.anchorMin = _title.anchorMin;
        lineRect.anchorMax = _title.anchorMax;
        lineRect.anchoredPosition = _title.anchoredPosition + new Vector2(0f, _titleLineOffsetY);

        _titleLineTips = new Image[2];
        for (int i = 0; i < _titleLineTips.Length; i++)
        {
            _titleLineTips[i] = UI_FXUtil.CreateImage("FX_TitleLineTip", _header, _glowSprite,
                UI_FXUtil.WithAlpha(Color.white, 0f), _additiveMaterial, new Vector2(46f, 46f));
            RectTransform tip = _titleLineTips[i].rectTransform;
            tip.anchorMin = lineRect.anchorMin;
            tip.anchorMax = lineRect.anchorMax;
            tip.anchoredPosition = lineRect.anchoredPosition;
        }
    }

    #endregion

    #region 보드 열기 (레벨업 순간 + 등장)

    private void HandlePanelEnabled()
    {
        _isOpen = true;
        _isOpenPending = true;
        _focusedCard = null;

        // 등장 연출이 시작될 때까지 첫 프레임부터 가려 둔다. (카드는 각자 OnEnable에서 가린다)
        _headerGroup.alpha = 0f;
        SetCircleHidden();
    }

    private void PlayOpen()
    {
        _openSequence?.Kill();
        _edgeParticles.Clear();
        ClearCardSelection();

        // 레이아웃으로 카드 자리를 한 번 정한 뒤 멈춘다. 이후 카드 위치는 등장·호버 연출이 정한다.
        _cardLayout.enabled = true;
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_cardLayout.transform);
        CollectVisibleCards(_visibleCards);
        _cardLayout.enabled = false;

        _openSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        // 1. 레벨업 순간: 섬광, 비네트, 가장자리 입자, 울림과 상승음
        PlaySfx(_levelUpImpactSfxKey, 1f);
        _openSequence.InsertCallback(_riseDelay, () => PlaySfx(_levelUpRiseSfxKey, 1f));
        InsertFlash();
        InsertVignette();
        EmitEdgeBurst();

        // 2. 마법진 → 제목 → 카드
        InsertMagicCircle(0.05f);
        InsertTitle(_titleDelay);
        for (int i = 0; i < _visibleCards.Count; i++)
        {
            UI_AugmentCardFX card = _visibleCards[i];
            float delay = _firstCardDelay + _cardInterval * i;
            float pitch = 1f + _cardPitchStep * i;
            card.BeginIntro(card.Rect.anchoredPosition, delay);
            _openSequence.InsertCallback(delay, () => PlaySfx(_cardAppearSfxKey, pitch));
        }
    }

    private void InsertFlash()
    {
        UI_FXUtil.SetAlpha(_flash, 0f);
        float peak = _flashDuration * 0.2f;
        _openSequence.Insert(0f, _flash.DOFade(_flashAlpha, peak).SetEase(Ease.OutQuad));
        _openSequence.Insert(peak, _flash.DOFade(0f, _flashDuration - peak).SetEase(Ease.InQuad));
    }

    private void InsertVignette()
    {
        _vignetteTween?.Kill();
        Sequence vignette = DOTween.Sequence();
        vignette.Append(_vignette.DOFade(_vignettePeakAlpha, 0.12f).SetEase(Ease.OutQuad));
        vignette.Append(_vignette.DOFade(_vignetteHoldAlpha, 0.6f).SetEase(Ease.InOutSine));
        _openSequence.Insert(0f, vignette);
    }

    private void InsertMagicCircle(float at)
    {
        _circle.localScale = Vector3.one * 0.25f;
        _innerCircle.localScale = Vector3.one * 0.25f;
        _circleRing.rectTransform.localScale = Vector3.one * 0.2f;
        UI_FXUtil.SetAlpha(_circleRing, 0.9f);

        float expand = _circleExpandDuration;
        _openSequence.Insert(at, _circle.DOScale(1f, expand).SetEase(Ease.OutCubic));
        _openSequence.Insert(at, _innerCircle.DOScale(1f, expand * 1.1f).SetEase(Ease.OutCubic));
        _openSequence.Insert(at, _circleImage.DOFade(_circlePeakAlpha, expand * 0.3f));
        _openSequence.Insert(at, _innerCircleImage.DOFade(_circlePeakAlpha * 0.7f, expand * 0.3f));
        _openSequence.Insert(at + expand, _circleImage.DOFade(_circleHoldAlpha, 0.6f).SetEase(Ease.InOutSine));
        _openSequence.Insert(at + expand, _innerCircleImage.DOFade(_circleHoldAlpha * 0.6f, 0.6f).SetEase(Ease.InOutSine));

        // 마법진보다 조금 더 멀리 퍼지며 사라지는 충격파
        _openSequence.Insert(at, _circleRing.rectTransform.DOScale(1.35f, expand * 1.4f).SetEase(Ease.OutCubic));
        _openSequence.Insert(at, _circleRing.DOFade(0f, expand * 1.4f).SetEase(Ease.InQuad));
    }

    private void InsertTitle(float at)
    {
        _openSequence.Insert(at, _headerGroup.DOFade(1f, 0.25f).SetEase(Ease.OutQuad));

        _title.localScale = Vector3.one * 1.12f;
        _openSequence.Insert(at, _title.DOScale(1f, 0.35f).SetEase(Ease.OutCubic));

        // 흰색 선이 가운데에서 양옆으로 뻗고, 선 끝의 빛이 함께 달려 나간다.
        RectTransform line = _titleLine.rectTransform;
        line.localScale = new Vector3(0f, 1f, 1f);
        UI_FXUtil.SetAlpha(_titleLine, 1f);
        float duration = 0.4f;
        _openSequence.Insert(at, line.DOScaleX(1f, duration).SetEase(Ease.OutCubic));

        float halfWidth = _titleLineWidth * 0.45f;
        for (int i = 0; i < _titleLineTips.Length; i++)
        {
            Image tip = _titleLineTips[i];
            RectTransform tipRect = tip.rectTransform;
            float direction = i == 0 ? -1f : 1f;
            tipRect.anchoredPosition = line.anchoredPosition;
            UI_FXUtil.SetAlpha(tip, 0f);
            _openSequence.Insert(at, tip.DOFade(1f, 0.08f));
            _openSequence.Insert(at, tipRect.DOAnchorPosX(line.anchoredPosition.x + halfWidth * direction, duration)
                .SetEase(Ease.OutCubic));
            _openSequence.Insert(at + duration * 0.7f, tip.DOFade(0f, 0.3f));
        }
    }

    private void SetCircleHidden()
    {
        UI_FXUtil.SetAlpha(_circleImage, 0f);
        UI_FXUtil.SetAlpha(_innerCircleImage, 0f);
        UI_FXUtil.SetAlpha(_circleRing, 0f);
    }

    // 화면 가장자리에서 흰색 입자를 한꺼번에 뿌린다.
    private void EmitEdgeBurst()
    {
        for (int i = 0; i < _edgeBurstCount; i++)
        {
            EmitEdgeParticle(1.6f);
        }
    }

    // 화면 가장자리 한 곳에서 안쪽·위쪽으로 떠오르는 입자 하나. strength가 클수록 멀리, 크게 날린다.
    private void EmitEdgeParticle(float strength)
    {
        Rect area = _overlay.rect;
        float halfW = area.width * 0.5f;
        float halfH = area.height * 0.5f;
        float inset = Random.Range(0f, 70f);

        Vector2 position;
        Vector2 inward;
        switch (Random.Range(0, 4))
        {
            case 0:
                position = new Vector2(-halfW + inset, Random.Range(-halfH, halfH));
                inward = Vector2.right;
                break;
            case 1:
                position = new Vector2(halfW - inset, Random.Range(-halfH, halfH));
                inward = Vector2.left;
                break;
            case 2:
                position = new Vector2(Random.Range(-halfW, halfW), -halfH + inset);
                inward = Vector2.up;
                break;
            default:
                position = new Vector2(Random.Range(-halfW, halfW), halfH - inset);
                inward = Vector2.down;
                break;
        }

        Vector2 drift = inward * Random.Range(30f, 110f) * strength + Vector2.up * Random.Range(20f, 90f) * strength;
        bool isSparkle = Random.value < 0.4f;
        _edgeParticles.Emit(new UI_FXParticles.Particle
        {
            Sprite = isSparkle ? _sparkleSprite : _glowSprite,
            Color = Color.Lerp(_introColor, Color.white, Random.Range(0f, 0.35f)),
            Position = position,
            Drift = drift,
            Size = (isSparkle ? Random.Range(18f, 34f) : Random.Range(10f, 22f)) * Mathf.Lerp(1f, 1.3f, strength - 1f),
            Lifetime = Random.Range(0.9f, 1.6f),
            EndScale = Random.Range(0f, 0.4f),
            Spin = Random.Range(-150f, 150f),
        });
    }

    #endregion

    #region 카드 호버 조율

    /// 카드의 마우스·키보드·컨트롤러 포커스가 바뀌면 카드가 부른다. 가장 최근에 포커스된 카드 하나만 강조한다.
    public void OnCardHoverChanged(UI_AugmentCardFX card)
    {
        UI_AugmentCardFX previousFocus = _focusedCard;

        if (card.IsRawHovered)
        {
            _focusedCard = card;
        }
        else if (_focusedCard == card)
        {
            _focusedCard = null;
            foreach (UI_AugmentCardFX other in _cards)
            {
                if (other != card && other.isActiveAndEnabled && other.IsRawHovered)
                {
                    _focusedCard = other;
                    break;
                }
            }
        }

        foreach (UI_AugmentCardFX each in _cards)
        {
            bool isFocused = each == _focusedCard;
            each.SetFocus(isFocused, _focusedCard != null && !isFocused);
        }

        // 다른 카드로 강조가 옮겨 간 순간에만 낸다. 카드에서 벗어나거나 같은 카드를 다시 알릴 때는 내지 않는다
        if (_isOpen && _focusedCard != null && _focusedCard != previousFocus)
        {
            PlaySfx(_cardHoverSfxKey, 1f);
        }
    }

    // 아무 카드도 선택되지 않은 채 방향키·스틱을 누르면 가운데 카드부터 포커스한다.
    // (선택된 오브젝트가 없으면 UI 내비게이션이 시작되지 않는다)
    private void UpdateNavigationEntry()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || IsCard(eventSystem.currentSelectedGameObject)) return;
        if (!(eventSystem.currentInputModule is InputSystemUIInputModule module)) return;

        InputAction move = module.move != null ? module.move.action : null;
        if (move == null || !move.WasPressedThisFrame()) return;

        CollectVisibleCards(_visibleCards);
        if (_visibleCards.Count == 0) return;

        eventSystem.SetSelectedGameObject(_visibleCards[_visibleCards.Count / 2].gameObject);
    }

    private void ClearCardSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && IsCard(eventSystem.currentSelectedGameObject))
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }

    private bool IsCard(GameObject target)
    {
        if (target == null) return false;

        foreach (UI_AugmentCardFX card in _cards)
        {
            if (card.gameObject == target) return true;
        }

        return false;
    }

    // 보이는 카드를 왼쪽부터 순서대로 모은다. 보드가 꺼지는 중에도 쓰므로 activeSelf로 판단한다.
    private void CollectVisibleCards(List<UI_AugmentCardFX> results)
    {
        results.Clear();
        foreach (UI_AugmentCardFX card in _cards)
        {
            if (card.gameObject.activeSelf) results.Add(card);
        }

        results.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
    }

    #endregion

    #region 보드 닫기 (선택 연출)

    private void HandlePanelDisabled()
    {
        // 씬을 내리는 중 이 오브젝트가 먼저 사라졌다면 아무것도 하지 않는다.
        if (_vignette == null) return;

        _isOpen = false;
        _isOpenPending = false;
        _openSequence?.Kill();
        _openSequence = null;
        _focusedCard = null;

        _vignetteTween?.Kill();
        _vignetteTween = _vignette.DOFade(0f, 0.4f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
        UI_FXUtil.SetAlpha(_flash, 0f);

        // 고른 카드를 알아내지 못하면(씬 전환 등 선택이 아닌 이유로 꺼짐) 선택 연출을 하지 않는다.
        UI_AugmentCardFX selected = FindSelectedCard();
        if (selected == null) return;

        // 같은 프레임에 다음 보드가 열리며 카드 내용이 바뀌기 전에, 지금 모습을 복제해 둔다.
        // 복제본은 꺼진 보관함에 두어 Awake가 돌지 않게 하고, 다음 LateUpdate에서 스크립트를 떼고 켠다.
        DiscardPendingSelection();
        UI_PendingSelection pending = new UI_PendingSelection();
        RectTransform holder = UI_FXUtil.CreateLayer("FX_SelectionClones", _selectionLayer);
        holder.gameObject.SetActive(false);
        pending.Holder = holder.gameObject;

        CollectVisibleCards(_visibleCards);
        foreach (UI_AugmentCardFX card in _visibleCards)
        {
            RectTransform clone = (RectTransform)Instantiate(card.gameObject, holder, true).transform;
            if (card == selected)
            {
                pending.SelectedClone = clone;
            }
            else
            {
                pending.OtherClones.Add(clone);
            }
        }

        pending.HeaderClone = (RectTransform)Instantiate(_header.gameObject, holder, true).transform;
        // 카드가 아직 색을 받지 못했다면(초기화 전) 보드 공용 금색을 쓴다
        Color glowColor = selected.GlowColor;
        pending.Color = glowColor.a > 0f ? glowColor : _gold;
        _pendingSelection = pending;
    }

    // 보드가 꺼진 그 프레임에 무엇으로 골랐는지 본다. (마우스 클릭 > 제출(Enter·컨트롤러) > 숫자 키)
    // AugmentationManager가 고른 카드를 알려 주지 않으므로, 고른 입력이 일어난 카드를 찾는다.
    private UI_AugmentCardFX FindSelectedCard()
    {
        int frame = Time.frameCount;
        foreach (UI_AugmentCardFX card in _cards)
        {
            if (card.gameObject.activeSelf && card.LastPointerUpFrame == frame) return card;
        }

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentInputModule is InputSystemUIInputModule module)
        {
            InputAction submit = module.submit != null ? module.submit.action : null;
            if (submit != null && submit.WasPressedThisFrame())
            {
                foreach (UI_AugmentCardFX card in _cards)
                {
                    if (card.gameObject == eventSystem.currentSelectedGameObject) return card;
                }
            }
        }

        DigitKey digit = GetPressedDigit();
        if (digit == DigitKey.None) return null;

        CollectVisibleCards(_visibleCards);
        int index = (int)digit;
        return index < _visibleCards.Count ? _visibleCards[index] : null;
    }

    // UI_AugmentationPanel과 같은 키(1·2·3, 숫자 패드 포함)
    private static DigitKey GetPressedDigit()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return DigitKey.None;

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return DigitKey.One;
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return DigitKey.Two;
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return DigitKey.Three;
        return DigitKey.None;
    }

    private void DiscardPendingSelection()
    {
        if (_pendingSelection == null) return;

        if (_pendingSelection.Holder != null) Destroy(_pendingSelection.Holder);
        _pendingSelection = null;
    }

    private void PlaySelection(UI_PendingSelection pending)
    {
        UI_AugmentCardFX.CloneParts selected = PrepareClone(pending.SelectedClone);
        List<UI_AugmentCardFX.CloneParts> others = new List<UI_AugmentCardFX.CloneParts>();
        foreach (RectTransform clone in pending.OtherClones)
        {
            others.Add(PrepareClone(clone));
        }

        // 다음 보드가 같은 프레임에 열렸다면 그 보드가 바탕을 그리므로 바탕을 따로 남기지 않는다.
        bool isBoardReopened = _isOpen;
        Image backdrop = null;
        if (!isBoardReopened && _panelBackground != null)
        {
            backdrop = UI_FXUtil.CreateImage("FX_Backdrop", pending.Holder.transform, _panelBackground.sprite,
                _panelBackground.color, null, Vector2.zero);
            backdrop.rectTransform.SetAsFirstSibling();
        }

        RectTransform headerClone = pending.HeaderClone;
        CanvasGroup headerGroup = headerClone.GetComponent<CanvasGroup>();
        pending.SelectedClone.SetAsLastSibling();
        pending.Holder.SetActive(true);

        PlaySfx(_selectSfxKey, 1f);

        GameObject holder = pending.Holder;
        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(holder);

        // 바탕과 제목이 걷힌다.
        if (backdrop != null) sequence.Insert(0.05f, backdrop.DOFade(0f, 0.45f).SetEase(Ease.InQuad));
        if (headerGroup != null) sequence.Insert(0f, headerGroup.DOFade(0f, 0.25f).SetEase(Ease.InQuad));
        sequence.Insert(0f, headerClone.DOScale(1.05f, 0.25f).SetEase(Ease.OutQuad));

        // 다른 카드는 어두워지며 사라진다.
        foreach (UI_AugmentCardFX.CloneParts other in others)
        {
            RectTransform rect = (RectTransform)other.Group.transform;
            if (other.Dim != null) sequence.Insert(0f, other.Dim.DOFade(0.65f, 0.25f).SetEase(Ease.OutQuad));
            sequence.Insert(0.05f, other.Group.DOFade(0f, 0.3f).SetEase(Ease.InQuad));
            sequence.Insert(0f, rect.DOScale(rect.localScale.x * 0.94f, 0.35f).SetEase(Ease.OutQuad));
            sequence.Insert(0f, rect.DOAnchorPosY(rect.anchoredPosition.y - 24f, 0.35f).SetEase(Ease.InQuad));
        }

        // 고른 카드는 앞으로 확대되며 그 카드의 색(증강 분류 색 등)으로 빛나고, 테두리를 따라 빛이 한 바퀴 돈다.
        InsertSelectedCard(sequence, selected, pending.Color);
        InsertBorderRun(sequence, pending.SelectedClone, pending.Color);
        // 에너지 파동도 홀더 안에 만들어 연출이 끝나면 함께 지운다. (홀더와 입자 레이어는 같은 좌표계)
        InsertEnergyWave(sequence, (RectTransform)holder.transform, pending.SelectedClone, pending.Color);

        // 끝나거나 중간에 끊겨도(자동 Kill) 복제본을 지운다.
        sequence.OnKill(() =>
        {
            if (holder != null) Destroy(holder);
        });

        StartResumeRamp(isBoardReopened);
    }

    // 복제본에서 버튼과 스크립트를 떼어 내고 연출에 쓸 부분을 찾는다. 아직 꺼진 상태라 Awake가 돌지 않았다.
    private static UI_AugmentCardFX.CloneParts PrepareClone(RectTransform clone)
    {
        UI_AugmentCardFX cardFX = clone.GetComponent<UI_AugmentCardFX>();
        UI_AugmentCardFX.CloneParts parts = cardFX.GetCloneParts();

        DestroyImmediate(clone.GetComponent<UI_Augmentation>());
        DestroyImmediate(cardFX);
        foreach (Selectable selectable in clone.GetComponentsInChildren<Selectable>(true))
        {
            DestroyImmediate(selectable);
        }

        // 원본 입자의 트윈은 원본만 움직이므로, 복제된 입자는 멈춰 보이지 않게 지운다.
        if (parts.IconParticles != null) DestroyImmediate(parts.IconParticles);

        foreach (Graphic graphic in clone.GetComponentsInChildren<Graphic>(true))
        {
            graphic.raycastTarget = false;
        }

        if (parts.Group != null) parts.Group.blocksRaycasts = false;
        return parts;
    }

    private void InsertSelectedCard(Sequence sequence, UI_AugmentCardFX.CloneParts parts, Color color)
    {
        RectTransform rect = (RectTransform)parts.Group.transform;
        float startScale = rect.localScale.x;

        sequence.Insert(0f, rect.DOScale(startScale * _selectScale, 0.3f).SetEase(Ease.OutBack));
        sequence.Insert(0f, rect.DOAnchorPosY(rect.anchoredPosition.y + 16f, 0.3f).SetEase(Ease.OutCubic));
        if (parts.Dim != null) UI_FXUtil.SetAlpha(parts.Dim, 0f);

        if (parts.HoverGlow != null)
        {
            // 색은 바꾸지 않는다. 카드마다 정한 호버 테두리 색(증강 분류 색 등)을 그대로 밝힌다
            parts.HoverGlow.material = _additiveMaterial;
            sequence.Insert(0f, parts.HoverGlow.DOFade(0.85f, 0.12f));
            sequence.Insert(0f, parts.HoverGlow.rectTransform.DOScale(1.06f, 0.3f).SetEase(Ease.OutQuad));
        }

        if (parts.Frame != null) sequence.Insert(0f, parts.Frame.DOColor(new Color(0.98f, 0.96f, 0.9f, 1f), 0.15f));

        // 카드 모양 그대로 번쩍이는 옅은 빛 (선택 색을 흰색 쪽으로 밝힌 색)
        if (parts.Background != null)
        {
            Image flash = UI_FXUtil.CreateImage("FX_CardFlash", rect, parts.Background.sprite,
                UI_FXUtil.WithAlpha(Color.Lerp(color, Color.white, 0.6f), 0.6f), _additiveMaterial, Vector2.zero);
            flash.type = parts.Background.type;
            flash.rectTransform.SetAsLastSibling();
            sequence.Insert(0f, flash.DOFade(0f, 0.45f).SetEase(Ease.OutQuad));
        }

        // 에너지로 모이며 사라진다.
        sequence.Insert(_waveDelay, rect.DOScale(startScale * 0.25f, 0.22f).SetEase(Ease.InBack));
        sequence.Insert(_waveDelay, parts.Group.DOFade(0f, 0.22f).SetEase(Ease.InQuad));
    }

    // 카드 테두리를 따라 빛 머리가 한 바퀴 돌며 꼬리 입자를 남긴다.
    private void InsertBorderRun(Sequence sequence, RectTransform card, Color color)
    {
        Image head = UI_FXUtil.CreateImage("FX_BorderRunner", card, _glowSprite, Color.Lerp(color, Color.white, 0.4f),
            _additiveMaterial, new Vector2(90f, 90f));
        Image core = UI_FXUtil.CreateImage("FX_BorderRunnerCore", head.rectTransform, _sparkleSprite, Color.white,
            _additiveMaterial, new Vector2(40f, 40f));
        RectTransform headRect = head.rectTransform;
        headRect.SetAsLastSibling();

        Vector2 size = card.rect.size - new Vector2(12f, 12f);
        float progress = 0f;
        float carry = 0f;

        sequence.Insert(0f, DOTween.To(() => progress, value =>
        {
            progress = value;
            headRect.anchoredPosition = GetPerimeterPoint(size, value);

            carry += 70f * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            while (carry >= 1f)
            {
                carry -= 1f;
                EmitWaveParticle(ToLayerPosition(_waveParticles.Layer, headRect), Random.insideUnitCircle * 30f, 0.45f, 1f, color);
            }
        }, 1f, _borderRunDuration).SetEase(Ease.InOutSine));
        sequence.Insert(_borderRunDuration, head.DOFade(0f, 0.12f));
        sequence.Insert(_borderRunDuration, core.DOFade(0f, 0.12f));
    }

    // 카드 가운데 기준 둘레 위의 점. t=0은 위쪽 가운데이고 시계 방향으로 돈다.
    private static Vector2 GetPerimeterPoint(Vector2 size, float t)
    {
        float w = size.x;
        float h = size.y;
        float perimeter = 2f * (w + h);
        float d = Mathf.Repeat(t, 1f) * perimeter;
        float halfW = w * 0.5f;
        float halfH = h * 0.5f;

        if (d < halfW) return new Vector2(d, halfH);
        d -= halfW;
        if (d < h) return new Vector2(halfW, halfH - d);
        d -= h;
        if (d < w) return new Vector2(halfW - d, -halfH);
        d -= w;
        if (d < h) return new Vector2(-halfW, -halfH + d);
        d -= h;
        return new Vector2(-halfW + d, halfH);
    }

    // 카드가 모인 자리에서 선택 색(증강 분류 색 등)의 에너지가 플레이어 쪽으로 날아가 닿는다.
    private void InsertEnergyWave(Sequence sequence, RectTransform layer, RectTransform card, Color color)
    {
        Image orb = UI_FXUtil.CreateImage("FX_EnergyOrb", layer, _glowSprite, UI_FXUtil.WithAlpha(color, 0f),
            _additiveMaterial, new Vector2(170f, 170f));
        Image orbCore = UI_FXUtil.CreateImage("FX_EnergyOrbCore", orb.rectTransform, _sparkleSprite,
            UI_FXUtil.WithAlpha(Color.white, 0f), _additiveMaterial, new Vector2(80f, 80f));
        Image startRing = UI_FXUtil.CreateImage("FX_EnergyRing", layer, _ringSprite, UI_FXUtil.WithAlpha(color, 0f),
            _additiveMaterial, new Vector2(520f, 520f));
        Image endRing = UI_FXUtil.CreateImage("FX_EnergyRing", layer, _ringSprite, UI_FXUtil.WithAlpha(color, 0f),
            _additiveMaterial, new Vector2(320f, 320f));

        Vector2 start = Vector2.zero;
        Vector2 end = Vector2.zero;
        Vector2 control = Vector2.zero;
        float progress = 0f;
        float carry = 0f;
        RectTransform orbRect = orb.rectTransform;

        sequence.InsertCallback(_waveDelay, () =>
        {
            start = ToLayerPosition(layer, card);
            end = GetWaveTarget(layer);
            // 위로 살짝 휘어 날아가도록 중간 제어점을 둔다.
            control = (start + end) * 0.5f + new Vector2(0f, Mathf.Max(120f, Vector2.Distance(start, end) * 0.35f));
            orbRect.anchoredPosition = start;
            orbRect.localScale = Vector3.one * 0.4f;
            startRing.rectTransform.anchoredPosition = start;
            startRing.rectTransform.localScale = Vector3.one * 0.3f;
            UI_FXUtil.SetAlpha(startRing, 0.9f);
            endRing.rectTransform.anchoredPosition = end;
        });

        float gather = 0.18f;
        sequence.Insert(_waveDelay, startRing.rectTransform.DOScale(1.5f, 0.4f).SetEase(Ease.OutCubic));
        sequence.Insert(_waveDelay, startRing.DOFade(0f, 0.4f).SetEase(Ease.InQuad));
        sequence.Insert(_waveDelay, orb.DOFade(1f, gather));
        sequence.Insert(_waveDelay, orbCore.DOFade(1f, gather));
        sequence.Insert(_waveDelay, orbRect.DOScale(1f, gather).SetEase(Ease.OutBack));

        float travelStart = _waveDelay + gather;
        sequence.Insert(travelStart, DOTween.To(() => progress, value =>
        {
            progress = value;
            float u = 1f - value;
            Vector2 point = u * u * start + 2f * u * value * control + value * value * end;
            orbRect.anchoredPosition = point;
            orbRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, value);

            carry += 90f * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            while (carry >= 1f)
            {
                carry -= 1f;
                EmitWaveParticle(point, Random.insideUnitCircle * 40f, Random.Range(0.35f, 0.6f), 1.2f, color);
            }
        }, 1f, _waveTravelDuration).SetEase(Ease.InCubic));

        float arrive = travelStart + _waveTravelDuration;
        sequence.InsertCallback(arrive, () =>
        {
            PlaySfx(_waveArriveSfxKey, 1f);
            UI_FXUtil.SetAlpha(orb, 0f);
            UI_FXUtil.SetAlpha(orbCore, 0f);
            endRing.rectTransform.localScale = Vector3.one * 0.2f;
            UI_FXUtil.SetAlpha(endRing, 1f);
            for (int i = 0; i < 16; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                EmitWaveParticle(end, dir * Random.Range(80f, 170f), Random.Range(0.5f, 0.9f), 1.4f, color);
            }
        });
        sequence.Insert(arrive, endRing.rectTransform.DOScale(1.4f, 0.45f).SetEase(Ease.OutCubic));
        sequence.Insert(arrive, endRing.DOFade(0f, 0.45f).SetEase(Ease.InQuad));
    }

    private void EmitWaveParticle(Vector2 position, Vector2 drift, float lifetime, float sizeScale, Color color)
    {
        bool isSparkle = Random.value < 0.4f;
        _waveParticles.Emit(new UI_FXParticles.Particle
        {
            Sprite = isSparkle ? _sparkleSprite : _glowSprite,
            Color = Color.Lerp(color, Color.white, Random.Range(0f, 0.5f)),
            Position = position,
            Drift = drift,
            Size = (isSparkle ? Random.Range(16f, 28f) : Random.Range(10f, 20f)) * sizeScale,
            Lifetime = lifetime,
            EndScale = Random.Range(0f, 0.3f),
            Spin = Random.Range(-180f, 180f),
        });
    }

    // 에너지가 향할 곳. 플레이어가 화면 앞에 있으면 플레이어, 없으면 대체 대상, 그것도 없으면 화면 아래쪽 가운데.
    private Vector2 GetWaveTarget(RectTransform layer)
    {
        PlayerManager playerManager = PlayerManager.Instance;
        Camera camera = Camera.main;
        if (playerManager != null && playerManager.Player != null && camera != null)
        {
            Vector3 screen = camera.WorldToScreenPoint(playerManager.Player.position + _playerTargetOffset);
            if (screen.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local))
            {
                return local;
            }
        }

        if (_waveFallbackTarget != null) return ToLayerPosition(layer, _waveFallbackTarget);

        return new Vector2(0f, -layer.rect.height * 0.3f);
    }

    // target의 가운데를 layer 가운데 기준 좌표로 바꾼다.
    private static Vector2 ToLayerPosition(RectTransform layer, RectTransform target)
    {
        Vector3 world = target.TransformPoint(target.rect.center);
        return layer.InverseTransformPoint(world);
    }

    #endregion

    #region 게임 재개

    // 아주 느린 배율에서 1배까지 서서히 올리는 요청을 TimeScaleManager에 건다.
    // 다른 요청(슬로모션 등)이 더 느리면 Manager가 그쪽을 따르므로 원래 배율을 따로 기억하지 않는다.
    private void StartResumeRamp(bool isBoardReopened)
    {
        if (!_useResumeRamp) return;

        // 이전 재개가 아직 진행 중이면 끊고 새로 시작한다.
        _resumeRamp?.Release();
        _resumeRamp = null;

        // 다음 보드가 곧바로 열려 다시 멈췄다. 그 보드를 고른 뒤 처음부터 다시 올린다.
        if (isBoardReopened) return;

        if (_resumeRampDuration <= 0f) return;

        _resumeRamp = TimeScaleManager.Ramp(_resumeStartScale, 1f, _resumeRampDuration, this, "증강 선택 후 재개");
    }

    #endregion

    private void Update()
    {
        if (!_isValid) return;
        if (!_isOpen) return;

        float deltaTime = Time.unscaledDeltaTime;
        _circle.Rotate(0f, 0f, -_circleSpinSpeed * deltaTime);
        _innerCircle.Rotate(0f, 0f, _circleSpinSpeed * 1.6f * deltaTime);

        _edgeCarry += _edgeAmbientRate * Mathf.Min(deltaTime, 0.05f);
        while (_edgeCarry >= 1f)
        {
            _edgeCarry -= 1f;
            EmitEdgeParticle(1f);
        }

        UpdateNavigationEntry();
    }

    // 보드가 켜지고 꺼지는 일은 다른 스크립트의 Update 중에 일어난다. 그 프레임이 그려지기 전에 여기서 연출을 시작한다.
    // 같은 프레임에 닫히고 다시 열릴 수 있으므로(연속 레벨업) 닫힘을 먼저 처리한다.
    private void LateUpdate()
    {
        if (!_isValid) return;

        if (_pendingSelection != null)
        {
            UI_PendingSelection pending = _pendingSelection;
            _pendingSelection = null;
            PlaySelection(pending);
        }

        if (_isOpenPending)
        {
            _isOpenPending = false;
            if (_isOpen) PlayOpen();
        }
    }

    // SoundManager의 UI 효과음으로 재생한다. 보드가 떠 있는 동안 시간이 멈춰도 들린다
    private static void PlaySfx(string key, float pitch)
    {
        if (string.IsNullOrEmpty(key)) return;

        SoundManager.PlayUiSfx(key, pitch);
    }

    // Inspector에서 할당해야 하는 참조를 검사하고, 빠진 항목을 모두 로그로 알린다.
    private bool Validate()
    {
        bool isValid = true;

        if (!(transform is RectTransform))
        {
            Debug.LogError($"[{nameof(UI_AugmentBoardFX)}] 캔버스 아래의 RectTransform 오브젝트에 붙여야 합니다.", this);
            isValid = false;
        }

        isValid &= CheckAssigned(_panel, nameof(_panel));
        isValid &= CheckAssigned(_cardLayout, nameof(_cardLayout));
        isValid &= CheckAssigned(_header, nameof(_header));
        isValid &= CheckAssigned(_title, nameof(_title));
        isValid &= CheckAssigned(_magicCircleSprite, nameof(_magicCircleSprite));
        isValid &= CheckAssigned(_ringSprite, nameof(_ringSprite));
        isValid &= CheckAssigned(_vignetteSprite, nameof(_vignetteSprite));
        isValid &= CheckAssigned(_lineSprite, nameof(_lineSprite));
        isValid &= CheckAssigned(_glowSprite, nameof(_glowSprite));
        isValid &= CheckAssigned(_sparkleSprite, nameof(_sparkleSprite));

        if (_cards == null || _cards.Length == 0)
        {
            Debug.LogError($"[{nameof(UI_AugmentBoardFX)}] {nameof(_cards)}가 비어 있습니다.", this);
            isValid = false;
        }
        else
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                if (_cards[i] == null)
                {
                    Debug.LogError($"[{nameof(UI_AugmentBoardFX)}] {nameof(_cards)}[{i}]이 할당되지 않았습니다.", this);
                    isValid = false;
                }
            }
        }

        return isValid;
    }

    private bool CheckAssigned(Object target, string fieldName)
    {
        if (target != null) return true;

        Debug.LogError($"[{nameof(UI_AugmentBoardFX)}] {fieldName}가 할당되지 않았습니다.", this);
        return false;
    }
}
