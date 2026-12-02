using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 사망 후 영구 강화 선택 화면. UIManager.OnPlayerDied가 Show로 연다.
// 카드(체력·공격력·이동속도)에 영구 강화 데이터(PlayerMetaUpgradeSO)의 현재·다음 누적 보너스를 채워 보여 주고,
// 카드를 고르면 그 강화의 단계를 올려 저장한 뒤 선택 연출(_selectDuration초)이 끝나면 SelectionFinished로 알린다.
// 타이틀 이동은 UIManager가 맡긴다.
// 증강 선택 보드(UI_AugmentBoardFX)의 흐름을 따르되, 금빛 대신 회색으로 가라앉은 분위기로 연출한다.
// 사망 뒤 시간이 멈춰 있으므로 모든 연출은 실제 시간(unscaled)으로 움직인다.
// 같은 오브젝트에 UI_DeathBoardOpenFX가 있으면 열기·선택 연출에 불씨·빛 기둥 등을 덧붙인다.
// LumenHUD 맨 아래(가장 위에 그려짐)에 꺼진 채로 둔다. 꺼진 오브젝트의 Awake는 처음 켜질 때 돌므로 준비는 Show에서 한다.
public class UI_DeathEnhancementBoard : MonoBehaviour
{
    private enum DigitKey
    {
        None = -1,
        One = 0,
        Two = 1,
        Three = 2,
    }

    // 열기 연출은 실제 시간(unscaled)으로 움직이므로, 띄운 직후 한 프레임이 오래 걸리면(첫 준비, 에디터 메뉴로 멈춘 시간 등)
    // 그 시간만큼 연출이 한 번에 건너뛰어 페이드 없이 갑자기 나타난다. 띄운 뒤 프레임 간격이 이 값 이하로 돌아오면 시작한다.
    private const float MaxOpenStartDelta = 0.1f;
    // 계속 느린 환경에서 영원히 기다리지 않도록, 이만큼 기다렸으면 그대로 시작한다.
    private const int MaxOpenWaitFrames = 10;

    [Header("데이터")]
    [Tooltip("단계당 수치·최대 단계·저장을 맡는 영구 강화 데이터")]
    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;

    [Header("보드")]
    [Tooltip("왼쪽부터 순서대로")]
    [SerializeField] private UI_DeathEnhancementCard[] _cards;
    [SerializeField] private RectTransform _header;
    [SerializeField] private RectTransform _title;
    [Tooltip("열기·선택 연출에 덧붙일 효과. 비우면 같은 오브젝트에서 찾고, 없으면 기본 연출만 한다")]
    [SerializeField] private UI_DeathBoardOpenFX _openFX;

    [Header("공용 리소스")]
    [SerializeField] private Material _additiveMaterial;
    [SerializeField] private Sprite _vignetteSprite;
    [SerializeField] private Sprite _magicCircleSprite;
    [SerializeField] private Sprite _lineSprite;
    [SerializeField] private Sprite _glowSprite;
    [Tooltip("연출 전체에 쓰는 차가운 회색")]
    [SerializeField] private Color _ash = new Color(0.74f, 0.76f, 0.8f, 1f);

    [Header("열기")]
    [Tooltip("패널 전체(바탕·제목·카드·연출)의 불투명도를 0에서 1까지 서서히 올리는 시간(초)")]
    [SerializeField] private float _panelFadeInDuration = 0.8f;
    [SerializeField] private Ease _panelFadeInEase = Ease.InOutSine;
    [Tooltip("화면을 덮는 바탕의 최종 투명도. 바탕 색은 이 오브젝트의 Image 색을 쓴다")]
    [SerializeField, Range(0f, 1f)] private float _backdropAlpha = 0.96f;
    [SerializeField] private float _backdropFadeDuration = 0.7f;
    [Tooltip("가장자리부터 어둠이 번지는 비네트의 최종 투명도")]
    [SerializeField, Range(0f, 1f)] private float _vignetteAlpha = 0.9f;
    [SerializeField] private float _circleSize = 1100f;
    [SerializeField, Range(0f, 1f)] private float _circleAlpha = 0.025f;
    [SerializeField] private float _circleSpinSpeed = 3f; // 도/초
    [SerializeField] private float _headerDelay = 0.25f;
    [SerializeField] private float _titleLineWidth = 560f;
    [Tooltip("제목 가운데 기준, 선의 세로 위치(px)")]
    [SerializeField] private float _titleLineOffsetY = -40f;
    [SerializeField] private float _firstCardDelay = 0.45f;
    [SerializeField] private float _cardInterval = 0.12f;
    [Tooltip("연 뒤 이 시간(초) 동안은 입력을 받지 않는다. 사망 직전 누르던 공격 입력으로 카드가 골라지는 것을 막는다")]
    [SerializeField] private float _inputDelay = 0.9f;
    [Tooltip("화면에서 초당 피어오를 재 입자 수")]
    [SerializeField] private float _ashRate = 7f;

    [Header("선택")]
    [Tooltip("카드를 고른 뒤 SelectionFinished(타이틀 이동)를 알리기까지의 연출 시간(초)")]
    [SerializeField] private float _selectDuration = 0.5f;
    [Tooltip("선택 연출 중 화면이 검게 덮이기 시작하는 시점(초)")]
    [SerializeField] private float _fadeOutStart = 0.15f;

    // 효과음은 SoundManager의 UI 사운드 라이브러리(UISoundLibrary) 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    [Header("효과음 키 (UI 소리라 시간 정지와 무관하게 재생)")]
    [SerializeField] private string _openSfxKey = "UI_DeathBoard_Open";
    [SerializeField] private string _cardAppearSfxKey = "UI_DeathBoard_CardAppear";
    [SerializeField] private string _cardHoverSfxKey = "UI_Button_Hover";
    [SerializeField] private string _selectSfxKey = "UI_DeathBoard_Select";

    private readonly List<UI_DeathEnhancementCard> _selectableCards = new List<UI_DeathEnhancementCard>();

    private RectTransform _rect;
    private CanvasGroup _group;
    private RectTransform _backLayer;
    private RectTransform[] _cardRects;
    private Image _backdrop;
    private Color _backdropColor;
    private Image _vignette;
    private RectTransform _circle;
    private Image _circleImage;
    private UI_FXParticles _ashParticles;
    private CanvasGroup _headerGroup;
    private Image _titleLine;
    private Image _fadeOut;
    private Vector2 _titleBasePosition;

    private Sequence _sequence;
    private UI_DeathEnhancementCard _focusedCard;
    private float _openedAt;
    private float _ashCarry;
    private bool _isInitialized;
    private bool _isOpen;
    private bool _isSelecting;
    private bool _isInputReady;
    private bool _isOpenPending;
    private int _shownFrame;
    private int _openWaitFrames;

    /// 카드를 고르고 선택 연출이 끝난 순간. 고른 카드의 강화 종류를 넘긴다. 화면은 검게 덮인 채로 남는다.
    public event Action<MetaUpgradeType> SelectionFinished;

    /// <summary>
    /// 카드를 채워 화면을 띄운다. 고르면 선택 연출이 끝난 뒤 SelectionFinished로 알린다.
    /// 참조가 비었거나 모든 강화가 최대 단계라 띄울 수 없으면 false를 돌려준다.
    /// </summary>
    public bool Show()
    {
        if (!EnsureInitialized()) return false;
        if (_metaUpgrade.IsAllMaxLevel()) return false;

        // 저장된 단계로 카드를 채운다. 고를 수 있는 카드가 하나도 없으면 띄우지 않는다.
        bool hasSelectableCard = false;
        foreach (UI_DeathEnhancementCard card in _cards)
        {
            card.SetUp(_metaUpgrade);
            hasSelectableCard |= card.IsSelectable;
        }

        if (!hasSelectableCard) return false;

        _isOpen = true;
        _isSelecting = false;
        _isInputReady = false;
        _focusedCard = null;
        _openedAt = Time.unscaledTime;

        gameObject.SetActive(true);
        _group.interactable = false;
        _group.blocksRaycasts = false;
        ClearCardSelection();

        // 투명하게 가려 둔 채 프레임 간격이 안정되기를 기다렸다가 Update에서 열기 연출을 시작한다.
        _sequence?.Kill();
        _sequence = null;
        _group.alpha = 0f;
        _isOpenPending = true;
        _shownFrame = Time.frameCount;
        _openWaitFrames = 0;
        return true;
    }

    // 띄운 프레임은 건너뛰고, 프레임 간격이 정상으로 돌아온 첫 프레임에 열기 연출을 시작한다.
    private void UpdateOpenPending()
    {
        if (Time.frameCount == _shownFrame) return;

        _openWaitFrames++;
        if (Time.unscaledDeltaTime > MaxOpenStartDelta && _openWaitFrames < MaxOpenWaitFrames) return;

        _isOpenPending = false;
        _openedAt = Time.unscaledTime;
        PlayOpen();
    }

    /// 연출을 멈추고 화면을 끈다. SelectionFinished는 알리지 않는다.
    public void Hide()
    {
        _sequence?.Kill();
        _sequence = null;
        _isOpen = false;
        _isOpenPending = false;
        _isSelecting = false;
        if (_ashParticles != null) _ashParticles.Clear();
        if (_openFX != null) _openFX.Clear();
        gameObject.SetActive(false);
    }

    #region 준비

    private bool EnsureInitialized()
    {
        if (_isInitialized) return true;
        if (!Validate()) return false;

        _rect = (RectTransform)transform;
        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

        _backdrop = GetComponent<Image>();
        if (_backdrop != null) _backdropColor = _backdrop.color;

        _titleBasePosition = _title.anchoredPosition;
        _headerGroup = _header.GetComponent<CanvasGroup>();
        if (_headerGroup == null) _headerGroup = _header.gameObject.AddComponent<CanvasGroup>();

        foreach (UI_DeathEnhancementCard card in _cards)
        {
            if (!card.Initialize(this, _additiveMaterial)) return false;
        }

        _cardRects = new RectTransform[_cards.Length];
        for (int i = 0; i < _cards.Length; i++)
        {
            _cardRects[i] = (RectTransform)_cards[i].transform;
        }

        BuildBack();
        BuildTitleLine();
        BuildOpenFX();
        BuildFront();

        _isInitialized = true;
        return true;
    }

    // 바탕 바로 위: 가장자리 비네트, 천천히 도는 옅은 마법진, 피어오르는 재
    private void BuildBack()
    {
        RectTransform back = UI_FXUtil.CreateLayer("FX_Back", _rect);
        back.SetAsFirstSibling();
        _backLayer = back;

        _vignette = UI_FXUtil.CreateImage("FX_Vignette", back, _vignetteSprite, new Color(0f, 0f, 0f, 0f), null,
            Vector2.zero);
        _circleImage = UI_FXUtil.CreateImage("FX_MagicCircle", back, _magicCircleSprite, UI_FXUtil.WithAlpha(_ash, 0f),
            _additiveMaterial, new Vector2(_circleSize, _circleSize));
        _circle = _circleImage.rectTransform;
        _ashParticles = new UI_FXParticles(UI_FXUtil.CreateLayer("FX_Ash", back), _additiveMaterial);
    }

    // 제목 아래 가운데에서 양옆으로 뻗는 회색 선
    private void BuildTitleLine()
    {
        _titleLine = UI_FXUtil.CreateImage("FX_TitleLine", _header, _lineSprite, UI_FXUtil.WithAlpha(_ash, 0.8f),
            _additiveMaterial, new Vector2(_titleLineWidth, 12f));
        RectTransform lineRect = _titleLine.rectTransform;
        lineRect.anchorMin = _title.anchorMin;
        lineRect.anchorMax = _title.anchorMax;
        lineRect.anchoredPosition = _title.anchoredPosition + new Vector2(0f, _titleLineOffsetY);
    }

    // 덧붙일 열기 효과(UI_DeathBoardOpenFX). 뒤 연출 층 바로 위와 맨 위(선택용 검은 막 아래)에 제 층을 만든다.
    // 리소스가 비어 준비하지 못하면 기본 연출만 한다.
    private void BuildOpenFX()
    {
        if (_openFX == null) _openFX = GetComponent<UI_DeathBoardOpenFX>();
        if (_openFX == null) return;

        if (!_openFX.Build(_rect, _backLayer, _additiveMaterial)) _openFX = null;
    }

    // 맨 위: 선택 뒤 화면을 검게 덮는 막
    private void BuildFront()
    {
        _fadeOut = UI_FXUtil.CreateImage("FX_FadeOut", _rect, null, new Color(0f, 0f, 0f, 0f), null, Vector2.zero);
        _fadeOut.rectTransform.SetAsLastSibling();
    }

    #endregion

    #region 열기

    private void PlayOpen()
    {
        _sequence?.Kill();
        _ashParticles.Clear();
        _ashCarry = 0f;

        UI_FXUtil.SetAlpha(_fadeOut, 0f);
        UI_FXUtil.SetAlpha(_vignette, 0f);
        UI_FXUtil.SetAlpha(_circleImage, 0f);
        if (_backdrop != null) _backdrop.color = UI_FXUtil.WithAlpha(_backdropColor, 0f);
        _headerGroup.alpha = 0f;
        _group.alpha = 0f;

        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        PlaySfx(_openSfxKey, 1f);

        // 0. 패널 전체가 투명한 상태에서 서서히 불투명해진다. 아래 연출은 모두 이 페이드 안에서 드러난다.
        _sequence.Insert(0f, _group.DOFade(1f, Mathf.Max(_panelFadeInDuration, 0.01f)).SetEase(_panelFadeInEase));

        // 1. 화면이 가라앉는다: 바탕, 가장자리부터 번지는 어둠, 옅은 마법진
        if (_backdrop != null)
        {
            _sequence.Insert(0f, _backdrop.DOFade(_backdropColor.a * _backdropAlpha, _backdropFadeDuration)
                .SetEase(Ease.OutQuad));
        }

        _sequence.Insert(0f, _vignette.DOFade(_vignetteAlpha, _backdropFadeDuration * 1.3f).SetEase(Ease.OutSine));
        _circle.localScale = Vector3.one * 0.9f;
        _sequence.Insert(0.1f, _circleImage.DOFade(_circleAlpha, 1.2f).SetEase(Ease.InOutSine));
        _sequence.Insert(0.1f, _circle.DOScale(1f, 1.6f).SetEase(Ease.OutCubic));

        // 2. 제목: 위에서 내려앉고, 선이 가운데에서 양옆으로 뻗는다.
        _title.anchoredPosition = _titleBasePosition + new Vector2(0f, 16f);
        _sequence.Insert(_headerDelay, _headerGroup.DOFade(1f, 0.4f).SetEase(Ease.OutQuad));
        _sequence.Insert(_headerDelay, _title.DOAnchorPos(_titleBasePosition, 0.5f).SetEase(Ease.OutCubic));
        RectTransform line = _titleLine.rectTransform;
        line.localScale = new Vector3(0f, 1f, 1f);
        _sequence.Insert(_headerDelay + 0.1f, line.DOScaleX(1f, 0.55f).SetEase(Ease.OutCubic));

        // 3. 카드가 한 장씩 떠오른다.
        for (int i = 0; i < _cards.Length; i++)
        {
            float delay = _firstCardDelay + _cardInterval * i;
            // 원래 높이에서 시작해 카드마다 조금씩 높인다
            float pitch = 1f + 0.04f * i;
            _cards[i].PlayIntro(delay);
            _sequence.InsertCallback(delay, () => PlaySfx(_cardAppearSfxKey, pitch));
        }

        // 4. 덧붙인 효과: 레터박스, 불씨와 충격파, 빛 기둥, 안개, 제목·카드 빛
        if (_openFX != null)
        {
            _openFX.InsertOpen(_sequence, new UI_DeathBoardOpenFX.OpenContext
            {
                Title = _title,
                TitleLine = _titleLine.rectTransform,
                HeaderDelay = _headerDelay,
                FirstCardDelay = _firstCardDelay,
                CardInterval = _cardInterval,
                Cards = _cardRects,
            });
        }
    }

    // 화면 아래쪽에서 재가 천천히 피어올라 흩어진다.
    private void EmitAsh()
    {
        Rect area = _rect.rect;
        float halfW = area.width * 0.5f;
        float halfH = area.height * 0.5f;
        Vector2 position = new Vector2(UnityEngine.Random.Range(-halfW, halfW),
            UnityEngine.Random.Range(-halfH, -halfH * 0.2f));
        Vector2 drift = new Vector2(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(140f, 320f));

        _ashParticles.Emit(new UI_FXParticles.Particle
        {
            Sprite = _glowSprite,
            Color = UI_FXUtil.WithAlpha(_ash, UnityEngine.Random.Range(0.25f, 0.55f)),
            Position = position,
            Drift = drift,
            Size = UnityEngine.Random.Range(5f, 13f),
            Lifetime = UnityEngine.Random.Range(2.5f, 4.5f),
            EndScale = UnityEngine.Random.Range(0.2f, 0.6f),
            Spin = 0f,
        });
    }

    #endregion

    #region 포커스와 입력

    /// 카드의 마우스·키보드·컨트롤러 포커스가 바뀌면 카드가 부른다. 가장 최근에 포커스된 카드 하나만 강조한다.
    public void OnCardFocusChanged(UI_DeathEnhancementCard card)
    {
        if (_isSelecting) return;

        UI_DeathEnhancementCard previousFocus = _focusedCard;

        if (card.IsRawHovered)
        {
            _focusedCard = card;
        }
        else if (_focusedCard == card)
        {
            _focusedCard = null;
            foreach (UI_DeathEnhancementCard other in _cards)
            {
                if (other != card && other.IsRawHovered)
                {
                    _focusedCard = other;
                    break;
                }
            }
        }

        foreach (UI_DeathEnhancementCard each in _cards)
        {
            bool isFocused = each == _focusedCard;
            each.SetFocus(isFocused, _focusedCard != null && !isFocused);
        }

        // 다른 카드로 강조가 옮겨 간 순간에만 낸다. 카드에서 벗어나거나 같은 카드를 다시 알릴 때는 내지 않는다
        if (_isOpen && _isInputReady && _focusedCard != null && _focusedCard != previousFocus)
        {
            PlaySfx(_cardHoverSfxKey, 1f);
        }
    }

    /// 카드를 클릭하거나 숫자 키를 누르면 부른다. 선택 연출을 시작한다.
    public void RequestSelect(UI_DeathEnhancementCard card)
    {
        if (!_isOpen || _isSelecting || !_isInputReady || card == null || !card.IsSelectable) return;

        // 단계를 올려 바로 저장한다. 이미 최대 단계라 올리지 못하면 고르지 않는다.
        if (!_metaUpgrade.TryLevelUp(card.Type)) return;

        _isSelecting = true;
        _group.interactable = false;
        _group.blocksRaycasts = false;
        ClearCardSelection();
        PlaySelection(card);
    }

    private void UpdateInput()
    {
        if (!_isInputReady)
        {
            if (Time.unscaledTime - _openedAt < _inputDelay) return;

            _isInputReady = true;
            _group.interactable = true;
            _group.blocksRaycasts = true;
        }

        if (_isSelecting) return;

        DigitKey digit = GetPressedDigit();
        if (digit != DigitKey.None)
        {
            int index = (int)digit;
            if (index < _cards.Length) RequestSelect(_cards[index]);
            return;
        }

        UpdateNavigationEntry();
    }

    // 아무 카드도 선택되지 않은 채 방향키·스틱을 누르면 가운데에 가장 가까운 고를 수 있는 카드부터 포커스한다.
    private void UpdateNavigationEntry()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || IsCard(eventSystem.currentSelectedGameObject)) return;
        if (!(eventSystem.currentInputModule is InputSystemUIInputModule module)) return;

        InputAction move = module.move != null ? module.move.action : null;
        if (move == null || !move.WasPressedThisFrame()) return;

        _selectableCards.Clear();
        foreach (UI_DeathEnhancementCard card in _cards)
        {
            if (card.IsSelectable) _selectableCards.Add(card);
        }

        if (_selectableCards.Count == 0) return;

        eventSystem.SetSelectedGameObject(_selectableCards[_selectableCards.Count / 2].gameObject);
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

        foreach (UI_DeathEnhancementCard card in _cards)
        {
            if (card.gameObject == target) return true;
        }

        return false;
    }

    // UI_AugmentationPanel과 같은 키(1·2·3, 숫자 패드 포함). 카드 배열 순서(왼쪽부터)로 고른다.
    private static DigitKey GetPressedDigit()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return DigitKey.None;

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return DigitKey.One;
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return DigitKey.Two;
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return DigitKey.Three;
        return DigitKey.None;
    }

    #endregion

    #region 선택

    // 고른 카드는 앞으로 커지며 하얗게 빛나고, 나머지는 가라앉는다. 그 사이 화면이 검게 덮이고,
    // 끝나면 고른 카드의 강화 종류와 함께 SelectionFinished로 알린다.
    private void PlaySelection(UI_DeathEnhancementCard selected)
    {
        MetaUpgradeType selectedType = selected.Type;
        _sequence?.Kill();
        _focusedCard = null;
        PlaySfx(_selectSfxKey, 1f);

        float duration = Mathf.Max(_selectDuration, 0.01f);
        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        // 페이드 인이 끝나기 전에 골랐다면(입력 대기를 페이드보다 짧게 둔 경우) 남은 불투명도를 마저 채운다.
        if (_group.alpha < 1f) _sequence.Insert(0f, _group.DOFade(1f, duration * 0.3f));

        foreach (UI_DeathEnhancementCard card in _cards)
        {
            if (card == selected)
            {
                card.InsertSelected(_sequence, duration);
            }
            else
            {
                card.InsertDismissed(_sequence, duration);
            }
        }

        _sequence.Insert(0f, _headerGroup.DOFade(0f, duration * 0.6f).SetEase(Ease.InQuad));
        _sequence.Insert(0f, _circleImage.DOFade(_circleAlpha * 3f, duration * 0.3f).SetEase(Ease.OutQuad));
        if (_openFX != null) _openFX.InsertClose(_sequence, duration);

        float fadeStart = Mathf.Clamp(_fadeOutStart, 0f, duration);
        _sequence.Insert(fadeStart, _fadeOut.DOFade(1f, duration - fadeStart).SetEase(Ease.InQuad));

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            _isOpen = false;
            SelectionFinished?.Invoke(selectedType);
        });
    }

    #endregion

    private void Update()
    {
        if (!_isInitialized || !_isOpen) return;

        if (_isOpenPending)
        {
            UpdateOpenPending();
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;
        _circle.Rotate(0f, 0f, -_circleSpinSpeed * deltaTime);
        if (_openFX != null) _openFX.Tick(deltaTime, _isSelecting);

        if (!_isSelecting)
        {
            _ashCarry += _ashRate * Mathf.Min(deltaTime, 0.05f);
            while (_ashCarry >= 1f)
            {
                _ashCarry -= 1f;
                EmitAsh();
            }
        }

        UpdateInput();
    }

    private void OnDisable()
    {
        // 씬을 내리거나 Hide로 꺼지면 남은 연출을 거둔다.
        _sequence?.Kill();
        _sequence = null;
        if (_ashParticles != null) _ashParticles.Clear();
        if (_openFX != null) _openFX.Clear();
    }

    // SoundManager의 UI 효과음으로 재생한다. 사망 뒤 시간이 멈춰도 들린다
    private static void PlaySfx(string key, float pitch)
    {
        if (string.IsNullOrEmpty(key)) return;

        SoundManager.PlayUiSfx(key, pitch);
    }

    // Inspector에서 할당해야 하는 참조를 검사하고, 빠진 항목을 모두 로그로 알린다. 꺼진 채 시작하므로 Show에서 검사한다.
    private bool Validate()
    {
        bool isValid = true;

        if (!(transform is RectTransform))
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementBoard)}] 캔버스 아래의 RectTransform 오브젝트에 붙여야 합니다.", this);
            isValid = false;
        }

        isValid &= CheckAssigned(_metaUpgrade, nameof(_metaUpgrade));
        isValid &= CheckAssigned(_header, nameof(_header));
        isValid &= CheckAssigned(_title, nameof(_title));
        isValid &= CheckAssigned(_vignetteSprite, nameof(_vignetteSprite));
        isValid &= CheckAssigned(_magicCircleSprite, nameof(_magicCircleSprite));
        isValid &= CheckAssigned(_lineSprite, nameof(_lineSprite));
        isValid &= CheckAssigned(_glowSprite, nameof(_glowSprite));

        if (_cards == null || _cards.Length == 0)
        {
            Debug.LogError($"[{nameof(UI_DeathEnhancementBoard)}] {nameof(_cards)}가 비어 있습니다.", this);
            return false;
        }

        for (int i = 0; i < _cards.Length; i++)
        {
            if (_cards[i] == null)
            {
                Debug.LogError($"[{nameof(UI_DeathEnhancementBoard)}] {nameof(_cards)}[{i}]이 할당되지 않았습니다.", this);
                isValid = false;
            }
        }

        return isValid;
    }

    private bool CheckAssigned(UnityEngine.Object target, string fieldName)
    {
        if (target != null) return true;

        Debug.LogError($"[{nameof(UI_DeathEnhancementBoard)}] {fieldName}가 할당되지 않았습니다.", this);
        return false;
    }
}
