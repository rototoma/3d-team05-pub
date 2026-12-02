using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 사망 후 영구 강화 보드(UI_DeathEnhancementBoard)가 열릴 때 덧붙이는 연출.
// 보드의 기본 페이드 인(바탕·비네트·마법진·재·제목·카드) 위에 다음을 겹친다.
// - 레터박스: 위아래 검은 띠가 밀려 들어와 화면을 좁힌다.
// - 꺼지지 않는 불씨: 가운데에 불씨가 맺혔다가 터지며 충격파 고리와 불티를 퍼뜨린다.
// - 빛 기둥: 위에서 한 줄기 빛이 내려오고, 열려 있는 동안 천천히 숨 쉰다.
// - 안쪽 마법진: 크게 나타났다가 모여들고, 보드의 마법진과 반대로 돈다.
// - 바닥 안개: 화면 아래에 옅은 안개가 깔려 천천히 흐른다.
// - 제목: 넓게 퍼진 자간이 모이고, 제목 선 끝의 빛이 양옆으로 달려 나간다.
// - 카드: 떠오를 때 뒤에서 빛이 비치고 아래에서 불티가 피어오른다.
// - 빛망울: 열려 있는 동안 흐릿한 빛망울이 천천히 떠오른다.
// 보드와 같은 오브젝트에 붙이면 보드가 부른다. 붙이지 않으면 보드는 기본 연출만 한다.
// 사망 뒤 시간이 멈춰 있으므로 모든 연출은 실제 시간(unscaled)으로 움직인다.
public class UI_DeathBoardOpenFX : MonoBehaviour
{
    /// 보드가 열기 연출을 넣을 때 넘기는 값. 제목·카드 연출 시점을 보드와 맞춘다.
    public struct OpenContext
    {
        public RectTransform Title;
        public RectTransform TitleLine;
        public float HeaderDelay;
        public float FirstCardDelay;
        public float CardInterval;
        public IReadOnlyList<RectTransform> Cards;
    }

    private const int MistCount = 3;
    private const int ShockwaveCount = 2;
    private const float TitleLineDelay = 0.1f; // 보드가 제목 선을 늘이기 시작하는 시점(제목 등장 기준)
    private const float TitleLineDuration = 0.55f; // 보드가 제목 선을 늘이는 시간

    [Header("리소스")]
    [Tooltip("세로로 긴 빛줄기. 빛 기둥과 카드 뒤 빛에 쓴다")]
    [SerializeField] private Sprite _beamSprite;
    [SerializeField] private Sprite _ringSprite;
    [SerializeField] private Sprite _magicCircleSprite;
    [SerializeField] private Sprite _glowSprite;
    [SerializeField] private Sprite _sparkleSprite;
    [SerializeField] private Sprite _smokeSprite;
    [Tooltip("연출 전체에 쓰는 차가운 회색. 보드의 회색과 맞춘다")]
    [SerializeField] private Color _ash = new Color(0.74f, 0.76f, 0.8f, 1f);
    [Tooltip("불씨·충격파 색. 회색보다 조금 밝고 따뜻하다")]
    [SerializeField] private Color _ember = new Color(0.96f, 0.93f, 0.86f, 1f);

    [Header("레터박스")]
    [Tooltip("위아래 띠의 높이(px). 제목을 가리지 않을 만큼만 둔다")]
    [SerializeField] private float _letterboxHeight = 56f;
    [SerializeField] private float _letterboxDuration = 0.6f;

    [Header("불씨와 충격파")]
    [Tooltip("화면 가운데 기준 불씨의 세로 위치(px)")]
    [SerializeField] private float _emberOffsetY = -30f;
    [SerializeField] private float _emberSize = 70f;
    [SerializeField] private float _emberAppearAt = 0.08f;
    [Tooltip("불씨가 터지는 시점(초)")]
    [SerializeField] private float _emberBurstAt = 0.4f;
    [SerializeField] private float _shockwaveSize = 1300f;
    [SerializeField, Range(0f, 1f)] private float _shockwaveAlpha = 0.5f;
    [SerializeField] private int _emberBurstCount = 30;

    [Header("빛 기둥")]
    [SerializeField] private float _beamWidth = 460f;
    [SerializeField, Range(0f, 1f)] private float _beamAlpha = 0.1f;
    [SerializeField] private float _beamDelay = 0.15f;
    [SerializeField] private float _beamDescendDuration = 1f;
    [Tooltip("열려 있는 동안 빛 기둥이 숨 쉬는 빠르기(회/초)")]
    [SerializeField] private float _beamBreathSpeed = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _beamBreathDepth = 0.35f;

    [Header("안쪽 마법진")]
    [SerializeField] private float _innerCircleSize = 640f;
    [SerializeField, Range(0f, 1f)] private float _innerCirclePeakAlpha = 0.18f;
    [SerializeField, Range(0f, 1f)] private float _innerCircleHoldAlpha = 0.04f;
    [SerializeField] private float _innerCircleSpinSpeed = 5f; // 도/초, 보드의 마법진과 반대로 돈다

    [Header("바닥 안개")]
    [SerializeField, Range(0f, 1f)] private float _mistAlpha = 0.06f;
    [SerializeField] private float _mistSize = 1100f;
    [SerializeField] private float _mistDriftDistance = 80f;
    [SerializeField] private float _mistDriftSpeed = 0.05f; // 회/초

    [Header("제목")]
    [Tooltip("제목 자간이 원래보다 이만큼 넓은 상태에서 모인다")]
    [SerializeField] private float _titleSpacingFrom = 28f;
    [SerializeField] private float _titleSpacingDuration = 0.8f;

    [Header("카드")]
    [SerializeField, Range(0f, 1f)] private float _cardBacklightAlpha = 0.2f;
    [SerializeField] private int _cardEmberCount = 9;

    [Header("빛망울")]
    [Tooltip("열려 있는 동안 초당 떠오를 빛망울 수")]
    [SerializeField] private float _moteRate = 1.4f;

    private readonly List<Image> _cardBacklights = new List<Image>();
    private readonly RectTransform[] _letterbox = new RectTransform[2];
    private readonly Image[] _shockwaves = new Image[ShockwaveCount];
    private readonly Image[] _mists = new Image[MistCount];
    private readonly Vector2[] _mistBasePositions = new Vector2[MistCount];
    private readonly float[] _mistPhases = new float[MistCount];

    private RectTransform _root;
    private RectTransform _backLayer;
    private Material _additiveMaterial;
    private Image _beam;
    private Image _beamCore;
    private Image _emberCore;
    private RectTransform _innerCircle;
    private Image _innerCircleImage;
    private Image[] _titleLineTips;
    private UI_FXParticles _burstParticles;
    private UI_FXParticles _moteParticles;

    private TextMeshProUGUI _titleText;
    private float _titleBaseSpacing;

    // Tick에서 숨쉬기·흐름과 곱해 반영하는 값. 트윈은 이 값만 움직인다.
    private float _beamLevel;
    private float _mistLevel;
    private float _time;
    private float _moteCarry;
    private bool _isBuilt;
    private bool _isAmbientActive;

    /// <summary>
    /// 보드가 처음 열 때 부른다. backAnchor(보드의 뒤 연출 층) 바로 위에 뒤 연출을, 맨 위에 레터박스를 만든다.
    /// 리소스가 비었으면 false를 돌려주고, 보드는 기본 연출만 한다.
    /// </summary>
    public bool Build(RectTransform root, Transform backAnchor, Material additive)
    {
        if (_isBuilt) return true;
        if (!Validate()) return false;

        _root = root;
        _additiveMaterial = additive;

        _backLayer = UI_FXUtil.CreateLayer("FX_OpenBack", root);
        _backLayer.SetSiblingIndex(backAnchor != null ? backAnchor.GetSiblingIndex() + 1 : 0);
        BuildBack();
        BuildLetterbox();

        _isBuilt = true;
        ResetVisuals();
        return true;
    }

    #region 준비

    // 뒤에서부터: 안개, 빛 기둥, 안쪽 마법진, 충격파, 불씨, 빛망울, 불티. 카드 뒤 빛은 처음 열 때 만든다.
    private void BuildBack()
    {
        for (int i = 0; i < MistCount; i++)
        {
            Image mist = UI_FXUtil.CreateImage("FX_Mist", _backLayer, _smokeSprite, UI_FXUtil.WithAlpha(_ash, 0f), null,
                new Vector2(_mistSize, _mistSize * 0.55f));
            RectTransform rect = mist.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            _mistBasePositions[i] = new Vector2((i - (MistCount - 1) * 0.5f) * _mistSize * 0.6f, 0f);
            rect.anchoredPosition = _mistBasePositions[i];
            _mistPhases[i] = i / (float)MistCount;
            _mists[i] = mist;
        }

        _beam = CreateBeam("FX_Beam", _beamWidth);
        _beamCore = CreateBeam("FX_BeamCore", _beamWidth * 0.3f);

        _innerCircleImage = UI_FXUtil.CreateImage("FX_InnerCircle", _backLayer, _magicCircleSprite,
            UI_FXUtil.WithAlpha(_ash, 0f), _additiveMaterial, new Vector2(_innerCircleSize, _innerCircleSize));
        _innerCircle = _innerCircleImage.rectTransform;
        _innerCircle.anchoredPosition = new Vector2(0f, _emberOffsetY);

        for (int i = 0; i < ShockwaveCount; i++)
        {
            _shockwaves[i] = UI_FXUtil.CreateImage("FX_Shockwave", _backLayer, _ringSprite,
                UI_FXUtil.WithAlpha(_ember, 0f), _additiveMaterial, new Vector2(_shockwaveSize, _shockwaveSize));
            _shockwaves[i].rectTransform.anchoredPosition = new Vector2(0f, _emberOffsetY);
        }

        _emberCore = UI_FXUtil.CreateImage("FX_EmberCore", _backLayer, _glowSprite, UI_FXUtil.WithAlpha(_ember, 0f),
            _additiveMaterial, new Vector2(_emberSize, _emberSize));
        _emberCore.rectTransform.anchoredPosition = new Vector2(0f, _emberOffsetY);

        _moteParticles = new UI_FXParticles(UI_FXUtil.CreateLayer("FX_Motes", _backLayer), _additiveMaterial);
        _burstParticles = new UI_FXParticles(UI_FXUtil.CreateLayer("FX_Embers", _backLayer), _additiveMaterial);
    }

    // 화면 위 가운데에서 아래로 뻗는 빛줄기. 위쪽을 기준으로 세로로 늘어난다.
    private Image CreateBeam(string name, float width)
    {
        Image beam = UI_FXUtil.CreateImage(name, _backLayer, _beamSprite, UI_FXUtil.WithAlpha(_ash, 0f),
            _additiveMaterial, Vector2.zero);
        RectTransform rect = beam.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(width, 0f);
        return beam;
    }

    // 맨 위 층의 위아래 검은 띠. 보드가 이 뒤에 선택용 검은 막을 만들므로 막보다는 아래에 그려진다.
    private void BuildLetterbox()
    {
        RectTransform front = UI_FXUtil.CreateLayer("FX_OpenFront", _root);
        front.SetAsLastSibling();

        for (int i = 0; i < _letterbox.Length; i++)
        {
            bool isTop = i == 0;
            RectTransform bar = UI_FXUtil.CreateImage(isTop ? "FX_LetterboxTop" : "FX_LetterboxBottom", front, null,
                Color.black, null, Vector2.zero).rectTransform;
            float edge = isTop ? 1f : 0f;
            bar.anchorMin = new Vector2(0f, edge);
            bar.anchorMax = new Vector2(1f, edge);
            bar.pivot = new Vector2(0.5f, edge);
            bar.sizeDelta = new Vector2(0f, _letterboxHeight);
            _letterbox[i] = bar;
        }
    }

    private Image GetCardBacklight(int index)
    {
        while (_cardBacklights.Count <= index)
        {
            _cardBacklights.Add(UI_FXUtil.CreateImage("FX_CardBacklight", _backLayer, _beamSprite,
                UI_FXUtil.WithAlpha(_ash, 0f), _additiveMaterial, new Vector2(100f, 100f)));
        }

        return _cardBacklights[index];
    }

    private void EnsureTitleLineTips(RectTransform line)
    {
        if (_titleLineTips != null) return;

        _titleLineTips = new Image[2];
        for (int i = 0; i < _titleLineTips.Length; i++)
        {
            _titleLineTips[i] = UI_FXUtil.CreateImage("FX_TitleLineTip", line.parent, _glowSprite,
                UI_FXUtil.WithAlpha(_ember, 0f), _additiveMaterial, new Vector2(40f, 40f));
            RectTransform tip = _titleLineTips[i].rectTransform;
            tip.anchorMin = line.anchorMin;
            tip.anchorMax = line.anchorMax;
            tip.anchoredPosition = line.anchoredPosition;
        }
    }

    #endregion

    #region 열기

    /// 보드의 열기 연출 sequence에 덧붙인다. 보드가 PlayOpen에서 부른다.
    public void InsertOpen(Sequence sequence, OpenContext context)
    {
        if (!_isBuilt) return;

        ResetVisuals();
        _isAmbientActive = true;

        InsertLetterbox(sequence);
        InsertEmber(sequence);
        InsertBeam(sequence);
        InsertInnerCircle(sequence, _emberBurstAt);
        InsertMist(sequence);
        InsertTitle(sequence, context);
        InsertCards(sequence, context);
    }

    private void InsertLetterbox(Sequence sequence)
    {
        foreach (RectTransform bar in _letterbox)
        {
            sequence.Insert(0f, bar.DOAnchorPosY(0f, _letterboxDuration).SetEase(Ease.OutCubic));
        }
    }

    // 가운데에 불씨가 맺혔다가 터진다. 충격파 고리 두 겹과 불티가 퍼진다.
    private void InsertEmber(Sequence sequence)
    {
        RectTransform core = _emberCore.rectTransform;
        float gather = Mathf.Max(_emberBurstAt - _emberAppearAt, 0.05f);
        sequence.Insert(_emberAppearAt, _emberCore.DOFade(1f, Mathf.Min(0.15f, gather)));
        sequence.Insert(_emberAppearAt, core.DOScale(1f, gather).SetEase(Ease.OutBack));
        sequence.Insert(_emberBurstAt, core.DOScale(2.6f, 0.35f).SetEase(Ease.OutCubic));
        sequence.Insert(_emberBurstAt, _emberCore.DOFade(0f, 0.45f).SetEase(Ease.InQuad));

        for (int i = 0; i < ShockwaveCount; i++)
        {
            Image ring = _shockwaves[i];
            float at = _emberBurstAt + 0.09f * i;
            float alpha = _shockwaveAlpha * (i == 0 ? 1f : 0.5f);
            float endScale = i == 0 ? 1f : 0.7f;
            sequence.Insert(at, ring.DOFade(alpha, 0.04f));
            sequence.Insert(at + 0.04f, ring.DOFade(0f, 0.85f).SetEase(Ease.InQuad));
            sequence.Insert(at, ring.rectTransform.DOScale(endScale, 0.9f).SetEase(Ease.OutCubic));
        }

        sequence.InsertCallback(_emberBurstAt, EmitEmberBurst);
    }

    private void InsertBeam(Sequence sequence)
    {
        sequence.Insert(_beamDelay, DOTween.To(() => _beamLevel, value => _beamLevel = value, 1f, _beamDescendDuration)
            .SetEase(Ease.InOutSine));
        sequence.Insert(_beamDelay, _beam.rectTransform.DOScaleY(1f, _beamDescendDuration).SetEase(Ease.OutCubic));
        sequence.Insert(_beamDelay, _beamCore.rectTransform.DOScaleY(1f, _beamDescendDuration * 0.85f)
            .SetEase(Ease.OutCubic));
    }

    // 충격파와 반대로, 크게 나타났다가 안쪽으로 모여든다.
    private void InsertInnerCircle(Sequence sequence, float at)
    {
        sequence.Insert(at, _innerCircle.DOScale(1f, 0.9f).SetEase(Ease.OutCubic));
        sequence.Insert(at, _innerCircleImage.DOFade(_innerCirclePeakAlpha, 0.15f));
        sequence.Insert(at + 0.15f, _innerCircleImage.DOFade(_innerCircleHoldAlpha, 0.9f).SetEase(Ease.InOutSine));
    }

    private void InsertMist(Sequence sequence)
    {
        sequence.Insert(0.2f, DOTween.To(() => _mistLevel, value => _mistLevel = value, 1f, 1.4f)
            .SetEase(Ease.OutSine));
    }

    // 넓게 퍼진 자간이 모이고, 보드가 늘이는 제목 선의 양 끝을 빛이 따라 달린다.
    private void InsertTitle(Sequence sequence, OpenContext context)
    {
        if (context.Title != null && _titleText == null)
        {
            _titleText = context.Title.GetComponent<TextMeshProUGUI>();
            if (_titleText != null) _titleBaseSpacing = _titleText.characterSpacing;
        }

        if (_titleText != null)
        {
            _titleText.characterSpacing = _titleBaseSpacing + _titleSpacingFrom;
            sequence.Insert(context.HeaderDelay, DOTween.To(() => _titleText.characterSpacing,
                    value => _titleText.characterSpacing = value, _titleBaseSpacing, _titleSpacingDuration)
                .SetEase(Ease.OutCubic));
        }

        RectTransform line = context.TitleLine;
        if (line == null) return;

        EnsureTitleLineTips(line);
        float at = context.HeaderDelay + TitleLineDelay;
        float reach = line.sizeDelta.x * 0.47f;
        for (int i = 0; i < _titleLineTips.Length; i++)
        {
            Image tip = _titleLineTips[i];
            RectTransform tipRect = tip.rectTransform;
            float direction = i == 0 ? -1f : 1f;
            tipRect.anchoredPosition = line.anchoredPosition;
            UI_FXUtil.SetAlpha(tip, 0f);
            sequence.Insert(at, tip.DOFade(0.9f, 0.08f));
            sequence.Insert(at, tipRect.DOAnchorPosX(line.anchoredPosition.x + reach * direction, TitleLineDuration)
                .SetEase(Ease.OutCubic));
            sequence.Insert(at + TitleLineDuration * 0.7f, tip.DOFade(0f, 0.35f));
        }
    }

    // 카드가 떠오르는 순간 뒤에서 빛줄기가 비치고, 카드 아래에서 불티가 피어오른다.
    private void InsertCards(Sequence sequence, OpenContext context)
    {
        if (context.Cards == null) return;

        for (int i = 0; i < context.Cards.Count; i++)
        {
            RectTransform card = context.Cards[i];
            if (card == null) continue;

            Image light = GetCardBacklight(i);
            RectTransform lightRect = light.rectTransform;
            float delay = context.FirstCardDelay + context.CardInterval * i;

            lightRect.localScale = new Vector3(1f, 0.5f, 1f);
            UI_FXUtil.SetAlpha(light, 0f);

            // 카드 자리는 레이아웃이 정하므로 떠오르는 순간에 맞춰 옮긴다.
            sequence.InsertCallback(delay, () => PlaceOnCard(lightRect, card));
            sequence.Insert(delay, light.DOFade(_cardBacklightAlpha, 0.15f).SetEase(Ease.OutQuad));
            sequence.Insert(delay + 0.15f, light.DOFade(0f, 0.75f).SetEase(Ease.InOutSine));
            sequence.Insert(delay, lightRect.DOScaleY(1.15f, 0.7f).SetEase(Ease.OutCubic));
        }
    }

    private void PlaceOnCard(RectTransform light, RectTransform card)
    {
        Rect rect = card.rect;
        Vector2 center = _backLayer.InverseTransformPoint(card.TransformPoint(rect.center));
        light.anchoredPosition = center;
        light.sizeDelta = new Vector2(rect.width * 1.1f, rect.height * 1.5f);
        EmitCardEmbers(center, rect.size);
    }

    #endregion

    #region 입자

    // 불씨가 터지며 사방으로 퍼지는 불티
    private void EmitEmberBurst()
    {
        Vector2 center = new Vector2(0f, _emberOffsetY);
        for (int i = 0; i < _emberBurstCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            bool isSparkle = Random.value < 0.35f;

            _burstParticles.Emit(new UI_FXParticles.Particle
            {
                Sprite = isSparkle ? _sparkleSprite : _glowSprite,
                Color = Color.Lerp(_ash, _ember, Random.value),
                Position = center + direction * Random.Range(0f, 20f),
                Drift = direction * Random.Range(160f, 460f) + Vector2.up * Random.Range(0f, 60f),
                Size = isSparkle ? Random.Range(16f, 30f) : Random.Range(8f, 18f),
                Lifetime = Random.Range(1f, 1.9f),
                EndScale = Random.Range(0f, 0.4f),
                Spin = Random.Range(-120f, 120f),
            });
        }
    }

    // 카드 아래 가장자리에서 위로 피어오르는 불티
    private void EmitCardEmbers(Vector2 center, Vector2 size)
    {
        float bottom = center.y - size.y * 0.5f;
        for (int i = 0; i < _cardEmberCount; i++)
        {
            bool isSparkle = Random.value < 0.3f;
            _burstParticles.Emit(new UI_FXParticles.Particle
            {
                Sprite = isSparkle ? _sparkleSprite : _glowSprite,
                Color = UI_FXUtil.WithAlpha(Color.Lerp(_ash, _ember, Random.value), Random.Range(0.5f, 0.9f)),
                Position = new Vector2(center.x + Random.Range(-0.4f, 0.4f) * size.x, bottom + Random.Range(0f, 30f)),
                Drift = new Vector2(Random.Range(-25f, 25f), Random.Range(120f, 260f)),
                Size = isSparkle ? Random.Range(14f, 24f) : Random.Range(6f, 14f),
                Lifetime = Random.Range(0.9f, 1.5f),
                EndScale = Random.Range(0f, 0.4f),
                Spin = Random.Range(-90f, 90f),
            });
        }
    }

    // 화면 곳곳에서 흐릿한 빛망울이 천천히 떠오른다.
    private void EmitMote()
    {
        Rect area = _root.rect;
        float halfW = area.width * 0.5f;
        float halfH = area.height * 0.5f;

        _moteParticles.Emit(new UI_FXParticles.Particle
        {
            Sprite = _glowSprite,
            Color = UI_FXUtil.WithAlpha(_ash, Random.Range(0.05f, 0.14f)),
            Position = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH * 0.5f)),
            Drift = new Vector2(Random.Range(-30f, 30f), Random.Range(40f, 110f)),
            Size = Random.Range(24f, 70f),
            Lifetime = Random.Range(4f, 6.5f),
            EndScale = Random.Range(0.6f, 1.2f),
            Spin = 0f,
        });
    }

    #endregion

    #region 선택과 정리

    /// 보드의 선택 연출 sequence에 덧붙인다. 빛 기둥·안개가 걷히고 안쪽 마법진이 한 번 빛난 뒤 사라진다.
    public void InsertClose(Sequence sequence, float duration)
    {
        if (!_isBuilt) return;

        _isAmbientActive = false;
        sequence.Insert(0f, DOTween.To(() => _beamLevel, value => _beamLevel = value, 0f, duration * 0.6f)
            .SetEase(Ease.InQuad));
        sequence.Insert(0f, DOTween.To(() => _mistLevel, value => _mistLevel = value, 0f, duration)
            .SetEase(Ease.InQuad));
        sequence.Insert(0f, _innerCircleImage.DOFade(_innerCirclePeakAlpha, duration * 0.3f).SetEase(Ease.OutQuad));
        sequence.Insert(duration * 0.3f, _innerCircleImage.DOFade(0f, duration * 0.7f).SetEase(Ease.InQuad));
    }

    /// 보드가 매 프레임 부른다. 마법진 회전, 빛 기둥 숨쉬기, 안개 흐름, 빛망울을 맡는다.
    public void Tick(float deltaTime, bool isSelecting)
    {
        if (!_isBuilt) return;

        _time += deltaTime;
        _innerCircle.Rotate(0f, 0f, _innerCircleSpinSpeed * deltaTime);
        ApplyContinuous();

        if (!_isAmbientActive || isSelecting) return;

        _moteCarry += _moteRate * Mathf.Min(deltaTime, 0.05f);
        while (_moteCarry >= 1f)
        {
            _moteCarry -= 1f;
            EmitMote();
        }
    }

    /// 연출을 거두고 제목 자간을 되돌린다. 보드가 Hide·OnDisable에서 부른다.
    public void Clear()
    {
        if (!_isBuilt) return;

        _isAmbientActive = false;
        _burstParticles.Clear();
        _moteParticles.Clear();
        if (_titleText != null) _titleText.characterSpacing = _titleBaseSpacing;
    }

    // 열기 연출을 시작하기 전 모습: 모두 투명하고, 띠는 화면 밖, 빛 기둥은 접혀 있다.
    private void ResetVisuals()
    {
        Clear();
        _time = 0f;
        _moteCarry = 0f;
        _beamLevel = 0f;
        _mistLevel = 0f;

        _letterbox[0].anchoredPosition = new Vector2(0f, _letterboxHeight);
        _letterbox[1].anchoredPosition = new Vector2(0f, -_letterboxHeight);
        _beam.rectTransform.localScale = new Vector3(1f, 0f, 1f);
        _beamCore.rectTransform.localScale = new Vector3(1f, 0f, 1f);

        UI_FXUtil.SetAlpha(_emberCore, 0f);
        _emberCore.rectTransform.localScale = Vector3.one * 0.2f;
        foreach (Image ring in _shockwaves)
        {
            UI_FXUtil.SetAlpha(ring, 0f);
            ring.rectTransform.localScale = Vector3.one * 0.08f;
        }

        UI_FXUtil.SetAlpha(_innerCircleImage, 0f);
        _innerCircle.localScale = Vector3.one * 1.35f;

        foreach (Image light in _cardBacklights)
        {
            UI_FXUtil.SetAlpha(light, 0f);
        }

        if (_titleLineTips != null)
        {
            foreach (Image tip in _titleLineTips)
            {
                UI_FXUtil.SetAlpha(tip, 0f);
            }
        }

        ApplyContinuous();
    }

    // 트윈이 움직이는 단계 값에 숨쉬기·흐름을 곱해 빛 기둥과 안개에 반영한다.
    private void ApplyContinuous()
    {
        float breath = 1f - _beamBreathDepth * 0.5f * (1f - Mathf.Cos(_time * _beamBreathSpeed * Mathf.PI * 2f));
        UI_FXUtil.SetAlpha(_beam, _beamAlpha * _beamLevel * breath);
        UI_FXUtil.SetAlpha(_beamCore, Mathf.Min(_beamAlpha * 1.6f, 1f) * _beamLevel * breath);

        for (int i = 0; i < MistCount; i++)
        {
            float wave = Mathf.Sin((_time * _mistDriftSpeed + _mistPhases[i]) * Mathf.PI * 2f);
            _mists[i].rectTransform.anchoredPosition = _mistBasePositions[i] + new Vector2(wave * _mistDriftDistance, 0f);
            UI_FXUtil.SetAlpha(_mists[i], _mistAlpha * _mistLevel);
        }
    }

    #endregion

    // Inspector에서 할당해야 하는 스프라이트를 검사하고, 빠진 항목을 모두 로그로 알린다.
    private bool Validate()
    {
        bool isValid = true;
        isValid &= CheckAssigned(_beamSprite, nameof(_beamSprite));
        isValid &= CheckAssigned(_ringSprite, nameof(_ringSprite));
        isValid &= CheckAssigned(_magicCircleSprite, nameof(_magicCircleSprite));
        isValid &= CheckAssigned(_glowSprite, nameof(_glowSprite));
        isValid &= CheckAssigned(_sparkleSprite, nameof(_sparkleSprite));
        isValid &= CheckAssigned(_smokeSprite, nameof(_smokeSprite));
        return isValid;
    }

    private bool CheckAssigned(Object target, string fieldName)
    {
        if (target != null) return true;

        Debug.LogError($"[{nameof(UI_DeathBoardOpenFX)}] {fieldName}가 할당되지 않았습니다. 기본 연출만 재생합니다.", this);
        return false;
    }
}
