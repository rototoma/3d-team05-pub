using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 남은 적 수 패널(RemainingEnemiesPanel) 연출. UI_RemainingMonster와 같은 오브젝트에 붙이고, 숫자가 바뀔 때 UI_RemainingMonster가 부른다.
// - 숫자가 줄면: 숫자가 튕기며 잠깐 밝아지고, 적 아이콘이 흔들린다.
// - 남은 적이 적으면(_lowThreshold 이하): 클리어가 가깝다는 뜻으로 패널이 금빛으로 천천히 숨 쉬듯 빛나고 숫자가 금빛이 된다.
// - 0이 되면: 숫자가 "CLEAR"로 바뀌며 빛이 터지고, 잠시 뒤 패널이 서서히 사라진다.
// - 다음 웨이브가 시작되어 숫자가 다시 늘면 패널이 돌아온다.
// 숫자 연출은 짧아서 실제 시간(unscaled)으로 움직인다. 마지막 적을 잡으며 증강 선택으로 게임이 멈춰도 끝까지 보인다.
public class UI_RemainingMonsterFX : MonoBehaviour
{
    [Header("구성")]
    [Tooltip("패널 전체. CLEAR 뒤 서서히 투명해진다")]
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TextMeshProUGUI _count;
    [SerializeField] private RectTransform _icon;

    [Header("숫자 감소")]
    [SerializeField] private float _countPunch = 0.4f;
    [SerializeField] private float _countPunchDuration = 0.35f;
    [SerializeField] private Color _countFlashColor = Color.white;
    [SerializeField] private float _iconShakeAngle = 22f;
    [SerializeField] private float _iconShakeDuration = 0.4f;

    [Header("거의 다 처치")]
    [Tooltip("남은 적이 이 수 이하(1 이상)이면 금빛으로 숨 쉬듯 빛난다")]
    [SerializeField] private int _lowThreshold = 3;
    [Tooltip("패널 위에 덮는 금빛 가산 이미지")]
    [FormerlySerializedAs("_dangerTint")]
    [SerializeField] private Image _nearClearTint;
    [SerializeField, Range(0f, 1f)] private float _nearClearTintAlpha = 0.16f;
    [Tooltip("패널 뒤에 번지는 금빛 후광")]
    [SerializeField] private Image _nearClearHalo;
    [SerializeField, Range(0f, 1f)] private float _nearClearHaloAlpha = 0.55f;
    [Tooltip("밝아졌다 어두워지는 한 번의 시간(초)")]
    [SerializeField] private float _nearClearBreathDuration = 0.9f;
    [SerializeField] private Color _nearClearCountColor = new Color(1f, 0.86f, 0.5f, 1f);

    [Header("CLEAR")]
    [SerializeField] private string _clearText = "CLEAR";
    [SerializeField] private Color _clearColor = new Color(1f, 0.86f, 0.5f, 1f);
    [Tooltip("패널 전체를 한 번 밝히는 가산 이미지")]
    [SerializeField] private Image _flash;
    [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.8f;
    [Tooltip("패널 뒤로 퍼지는 빛")]
    [SerializeField] private Image _glow;
    [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.85f;
    [Tooltip("숫자 자리에서 커지며 도는 별빛")]
    [SerializeField] private Image _star;
    [SerializeField] private float _clearHoldDuration = 1.2f;
    [SerializeField] private float _clearFadeDuration = 0.8f;

    [Header("CLEAR 배너 (루멘 HUD)")]
    [Tooltip("평상시 내용(제목·숫자·적 아이콘). 채우면 CLEAR 때 숫자를 바꾸는 대신 이 묶음을 감추고 배너를 띄운다")]
    [SerializeField] private CanvasGroup _content;
    [Tooltip("패널 띠 위에 뜨는 CLEAR 배너 묶음")]
    [SerializeField] private CanvasGroup _clearBanner;
    [SerializeField] private TextMeshProUGUI _clearLabel;
    [Tooltip("글자가 모여드는 자간: 시작 → 끝")]
    [SerializeField] private Vector2 _clearLabelSpacing = new Vector2(70f, 22f);
    [Tooltip("글자 뒤 은은한 금빛")]
    [SerializeField] private Image _clearLabelGlow;
    [SerializeField, Range(0f, 1f)] private float _clearLabelGlowAlpha = 0.25f;
    [Tooltip("글자 양옆으로 펼쳐지는 ◇ 장식선. 안쪽 끝이 피벗")]
    [SerializeField] private RectTransform _clearLineLeft;
    [SerializeField] private RectTransform _clearLineRight;
    [Tooltip("패널을 왼쪽에서 오른쪽으로 훑는 빛줄기")]
    [SerializeField] private Image _clearSweep;
    [SerializeField] private Vector2 _clearSweepRangeX = new Vector2(40f, 320f);
    [Tooltip("적 아이콘 자리에 피어나는 빛(금) 사방 별")]
    [SerializeField] private Image _clearEmblemLight;
    [Tooltip("빛 별 뒤로 엇갈려 도는 어둠(보라) 사방 별")]
    [SerializeField] private Image _clearEmblemDark;
    [SerializeField, Range(0f, 1f)] private float _clearEmblemDarkAlpha = 1f;
    [Tooltip("별이 한 바퀴 도는 시간(초). 머무는 동안 천천히 돈다")]
    [SerializeField] private float _clearEmblemSpinDuration = 8f;
    [Tooltip("배너 연출 때 입자가 퍼지는 가로 폭 절반")]
    [SerializeField] private float _particleSpreadX = 110f;

    [Header("입자")]
    [Tooltip("입자를 붙일 곳. 숫자 자리 가운데")]
    [SerializeField] private RectTransform _particleLayer;
    [SerializeField] private Material _particleMaterial;
    [SerializeField] private Sprite[] _particleSprites;
    [SerializeField] private Color _particleColor = new Color(1f, 0.88f, 0.6f, 1f);
    [SerializeField] private int _particleCount = 14;
    [SerializeField] private Vector2 _particleDistance = new Vector2(60f, 170f);
    [SerializeField] private Vector2 _particleLifetime = new Vector2(0.5f, 0.9f);

    [Header("다시 나타남")]
    [SerializeField] private float _showDuration = 0.3f;

    private Color _countBaseColor;
    private bool _initialized;
    private bool _isNearClear;
    private bool _isCleared;
    private int _lastCount = -1;

    private Tween _countTween;
    private Tween _iconTween;
    private Tween _nearClearTween;
    private Sequence _clearSequence;
    private Tween _emblemSpinTween;
    private UI_FXParticles _particles;

    private bool UsesBanner => _content != null && _clearBanner != null && _clearLabel != null;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        if (_count != null) _countBaseColor = _count.color;
        if (_particleLayer != null) _particles = new UI_FXParticles(_particleLayer, _particleMaterial);

        UI_FXUtil.SetAlpha(_nearClearTint, 0f);
        UI_FXUtil.SetAlpha(_nearClearHalo, 0f);
        UI_FXUtil.SetAlpha(_flash, 0f);
        UI_FXUtil.SetAlpha(_glow, 0f);
        UI_FXUtil.SetAlpha(_star, 0f);
        ResetBanner();
    }

    private void OnEnable()
    {
        if (_lastCount > 0) SetNearClear(_lastCount <= _lowThreshold);
    }

    private void OnDisable()
    {
        // 꺼지는 동안 남은 트윈은 정리하고, 다시 켜지면 보이는 상태에서 시작한다.
        KillAll();
        if (_isCleared) Restore();
    }

    /// 숫자가 바뀐 뒤 부른다. previous가 0 미만이면 처음 표시하는 것으로 보고 연출 없이 상태만 맞춘다.
    public void OnCountChanged(int count, int previous)
    {
        Initialize();

        bool isFirst = previous < 0;
        _lastCount = count;

        if (count > 0 && _isCleared) Restore();

        SetNearClear(count > 0 && count <= _lowThreshold);

        if (isFirst) return;

        if (count == 0)
        {
            if (previous > 0) PlayClear();
        }
        else if (count < previous)
        {
            PlayDecrease();
        }
        else if (count > previous)
        {
            PlayShow();
        }
    }

    private Color CountColor => _isNearClear ? _nearClearCountColor : _countBaseColor;

    private void PlayDecrease()
    {
        if (_count != null)
        {
            RectTransform rect = _count.rectTransform;
            _countTween?.Kill(true);
            rect.localScale = Vector3.one;
            _count.color = _countFlashColor;

            _countTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Insert(0f, rect.DOPunchScale(Vector3.one * _countPunch, _countPunchDuration, 6, 0.6f))
                .Insert(0f, _count.DOColor(CountColor, _countPunchDuration).SetEase(Ease.InQuad))
                .OnKill(() =>
                {
                    rect.localScale = Vector3.one;
                    _count.color = CountColor;
                });
        }

        if (_icon != null)
        {
            _iconTween?.Kill(true);
            _icon.localRotation = Quaternion.identity;
            _icon.localScale = Vector3.one;

            _iconTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Insert(0f, _icon.DOShakeRotation(_iconShakeDuration, new Vector3(0f, 0f, _iconShakeAngle), 14, 0f, true,
                    ShakeRandomnessMode.Harmonic))
                .Insert(0f, _icon.DOPunchScale(Vector3.one * 0.15f, _iconShakeDuration, 6, 0.5f))
                .OnKill(() =>
                {
                    _icon.localRotation = Quaternion.identity;
                    _icon.localScale = Vector3.one;
                });
        }
    }

    // 다음 웨이브가 시작되어 숫자가 늘었을 때. 작게 튕기며 들어온다.
    private void PlayShow()
    {
        if (_count == null) return;

        RectTransform rect = _count.rectTransform;
        _countTween?.Kill(true);
        rect.localScale = Vector3.one * 0.6f;
        _count.color = CountColor;

        _countTween = rect.DOScale(1f, _showDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject)
            .OnKill(() => rect.localScale = Vector3.one);
    }

    private void SetNearClear(bool nearClear)
    {
        if (_isNearClear == nearClear) return;
        _isNearClear = nearClear;

        _nearClearTween?.Kill();

        if (_count != null && (_countTween == null || !_countTween.IsActive())) _count.color = CountColor;

        Sequence breath = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (nearClear)
        {
            // 처음 한 번 부드럽게 밝아진 뒤, 같은 박자로 밝아졌다 어두워지기를 되풀이한다.
            UI_FXUtil.SetAlpha(_nearClearTint, 0f);
            UI_FXUtil.SetAlpha(_nearClearHalo, 0f);
            if (_nearClearTint != null)
                breath.Insert(0f, _nearClearTint.DOFade(_nearClearTintAlpha, _nearClearBreathDuration).SetEase(Ease.InOutSine));
            if (_nearClearHalo != null)
                breath.Insert(0f, _nearClearHalo.DOFade(_nearClearHaloAlpha, _nearClearBreathDuration).SetEase(Ease.InOutSine));
            breath.SetLoops(-1, LoopType.Yoyo);
        }
        else
        {
            if (_nearClearTint != null) breath.Insert(0f, _nearClearTint.DOFade(0f, 0.25f));
            if (_nearClearHalo != null) breath.Insert(0f, _nearClearHalo.DOFade(0f, 0.25f));
        }

        _nearClearTween = breath;
    }

    private void PlayClear()
    {
        _clearSequence?.Kill();
        _countTween?.Kill(true);
        _iconTween?.Kill(true);
        _isCleared = true;

        if (_group != null) _group.alpha = 1f;

        _clearSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (UsesBanner)
        {
            BuildBannerClear(_clearSequence);
        }
        else if (_count != null)
        {
            RectTransform rect = _count.rectTransform;
            _count.text = _clearText;
            _count.color = Color.white;
            rect.localScale = Vector3.one * 1.35f;
            _clearSequence.Insert(0f, rect.DOScale(1f, 0.4f).SetEase(Ease.OutBack));
            _clearSequence.Insert(0f, _count.DOColor(_clearColor, 0.5f).SetEase(Ease.InQuad));
        }

        if (_flash != null)
        {
            UI_FXUtil.SetAlpha(_flash, _flashAlpha);
            _clearSequence.Insert(0f, _flash.DOFade(0f, 0.45f).SetEase(Ease.OutQuad));
        }

        if (_glow != null)
        {
            RectTransform rect = _glow.rectTransform;
            rect.localScale = Vector3.one * 0.6f;
            UI_FXUtil.SetAlpha(_glow, _glowAlpha);
            _clearSequence.Insert(0f, rect.DOScale(1.5f, 0.7f).SetEase(Ease.OutCubic));
            _clearSequence.Insert(0.1f, _glow.DOFade(0f, 0.6f).SetEase(Ease.InQuad));
        }

        if (_star != null)
        {
            RectTransform rect = _star.rectTransform;
            rect.localScale = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            UI_FXUtil.SetAlpha(_star, 1f);
            _clearSequence.Insert(0f, rect.DOScale(1.4f, 0.3f).SetEase(Ease.OutBack));
            _clearSequence.Insert(0f, rect.DOLocalRotate(new Vector3(0f, 0f, 90f), 0.6f).SetEase(Ease.OutCubic));
            _clearSequence.Insert(0.25f, rect.DOScale(0f, 0.35f).SetEase(Ease.InQuad));
            _clearSequence.Insert(0.25f, _star.DOFade(0f, 0.35f));
        }

        _clearSequence.InsertCallback(0.02f, EmitParticles);

        if (_group != null)
        {
            _clearSequence.Insert(_clearHoldDuration, _group.DOFade(0f, _clearFadeDuration).SetEase(Ease.InQuad));
        }
    }

    // 루멘 HUD용 CLEAR. 적 아이콘 자리에 빛·어둠 사방 별이 피고, 빛줄기가 띠를 훑은 뒤
    // 흩어져 있던 "CLEAR" 글자가 가운데로 모이며 양옆에 ◇ 장식선이 펼쳐진다. 타이틀 화면의 구분선·별 문양을 따른다.
    private void BuildBannerClear(Sequence seq)
    {
        _emblemSpinTween?.Kill();
        ResetBanner();

        // 평상시 내용은 숫자가 한 번 튕긴 뒤 빠르게 빠진다.
        if (_count != null)
        {
            _count.color = Color.white;
            seq.Insert(0f, _count.rectTransform.DOPunchScale(Vector3.one * 0.35f, 0.2f, 4, 0.5f));
        }
        if (_icon != null)
        {
            seq.Insert(0f, _icon.DOScale(0f, 0.22f).SetEase(Ease.InBack));
            seq.Insert(0f, _icon.DOLocalRotate(new Vector3(0f, 0f, -90f), 0.22f).SetEase(Ease.InQuad));
        }
        seq.Insert(0.04f, _content.DOFade(0f, 0.12f).SetEase(Ease.InQuad));

        // 아이콘 자리: 빛 별이 크게 피어났다가 자리 잡고, 어둠 별이 45도 엇갈려 뒤에 선다.
        if (_clearEmblemLight != null)
        {
            RectTransform rect = _clearEmblemLight.rectTransform;
            UI_FXUtil.SetAlpha(_clearEmblemLight, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 90f);
            seq.Insert(0.08f, rect.DOScale(1.3f, 0.22f).SetEase(Ease.OutQuad));
            seq.Insert(0.30f, rect.DOScale(1f, 0.25f).SetEase(Ease.InOutSine));
            seq.Insert(0.08f, rect.DOLocalRotate(Vector3.zero, 0.47f).SetEase(Ease.OutCubic));
        }
        if (_clearEmblemDark != null)
        {
            RectTransform rect = _clearEmblemDark.rectTransform;
            seq.Insert(0.16f, _clearEmblemDark.DOFade(_clearEmblemDarkAlpha, 0.25f));
            seq.Insert(0.16f, rect.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
        }
        seq.InsertCallback(0.55f, StartEmblemSpin);

        // 빛줄기가 띠를 훑는다.
        if (_clearSweep != null)
        {
            RectTransform rect = _clearSweep.rectTransform;
            rect.anchoredPosition = new Vector2(_clearSweepRangeX.x, rect.anchoredPosition.y);
            seq.Insert(0.04f, rect.DOAnchorPosX(_clearSweepRangeX.y, 0.5f).SetEase(Ease.InOutSine));
            seq.Insert(0.04f, _clearSweep.DOFade(1f, 0.12f));
            seq.Insert(0.38f, _clearSweep.DOFade(0f, 0.16f));
        }

        // 배너: 흩어진 글자가 가운데로 모이며 흰빛에서 금빛으로 식는다.
        _clearLabel.text = _clearText;
        _clearLabel.color = Color.white;
        _clearLabel.characterSpacing = _clearLabelSpacing.x;
        _clearLabel.rectTransform.localScale = Vector3.one * 1.12f;
        seq.Insert(0.16f, _clearBanner.DOFade(1f, 0.2f));
        seq.Insert(0.12f, DOTween.To(() => _clearLabel.characterSpacing, v => _clearLabel.characterSpacing = v,
            _clearLabelSpacing.y, 0.5f).SetEase(Ease.OutCubic));
        seq.Insert(0.12f, _clearLabel.rectTransform.DOScale(1f, 0.5f).SetEase(Ease.OutCubic));
        seq.Insert(0.22f, _clearLabel.DOColor(_clearColor, 0.6f).SetEase(Ease.InQuad));

        if (_clearLabelGlow != null)
        {
            seq.Insert(0.12f, _clearLabelGlow.DOFade(_clearLabelGlowAlpha * 2f, 0.15f));
            seq.Insert(0.27f, _clearLabelGlow.DOFade(_clearLabelGlowAlpha, 0.5f).SetEase(Ease.OutQuad));
        }

        // ◇ 장식선이 글자 바깥으로 펼쳐진다.
        if (_clearLineLeft != null) seq.Insert(0.26f, _clearLineLeft.DOScaleX(1f, 0.4f).SetEase(Ease.OutCubic));
        if (_clearLineRight != null) seq.Insert(0.26f, _clearLineRight.DOScaleX(1f, 0.4f).SetEase(Ease.OutCubic));
    }

    private void StartEmblemSpin()
    {
        _emblemSpinTween?.Kill();
        if (_clearEmblemSpinDuration <= 0f) return;

        Sequence spin = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        if (_clearEmblemLight != null)
        {
            spin.Insert(0f, _clearEmblemLight.rectTransform
                .DOLocalRotate(new Vector3(0f, 0f, -360f), _clearEmblemSpinDuration, RotateMode.LocalAxisAdd).SetEase(Ease.Linear));
        }

        if (_clearEmblemDark != null)
        {
            spin.Insert(0f, _clearEmblemDark.rectTransform
                .DOLocalRotate(new Vector3(0f, 0f, 360f), _clearEmblemSpinDuration, RotateMode.LocalAxisAdd).SetEase(Ease.Linear));
        }
        _emblemSpinTween = spin.SetLoops(-1);
    }

    // 배너 연출 요소를 평상시(숨김) 상태로 되돌린다.
    private void ResetBanner()
    {
        if (_content != null) _content.alpha = 1f;
        if (_clearBanner != null) _clearBanner.alpha = 0f;
        if (_icon != null)
        {
            _icon.localScale = Vector3.one;
            _icon.localRotation = Quaternion.identity;
        }
        if (_clearLabel != null)
        {
            _clearLabel.characterSpacing = _clearLabelSpacing.y;
            _clearLabel.rectTransform.localScale = Vector3.one;
        }
        UI_FXUtil.SetAlpha(_clearLabelGlow, 0f);
        UI_FXUtil.SetAlpha(_clearSweep, 0f);
        if (_clearLineLeft != null) _clearLineLeft.localScale = new Vector3(0f, 1f, 1f);
        if (_clearLineRight != null) _clearLineRight.localScale = new Vector3(0f, 1f, 1f);

        if (_clearEmblemLight != null)
        {
            UI_FXUtil.SetAlpha(_clearEmblemLight, 0f);
            _clearEmblemLight.rectTransform.localScale = Vector3.zero;
            _clearEmblemLight.rectTransform.localRotation = Quaternion.identity;
        }
        if (_clearEmblemDark != null)
        {
            UI_FXUtil.SetAlpha(_clearEmblemDark, 0f);
            _clearEmblemDark.rectTransform.localScale = Vector3.zero;
            _clearEmblemDark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    private void EmitParticles()
    {
        if (_particles == null || _particleSprites == null || _particleSprites.Length == 0) return;

        bool banner = UsesBanner;
        for (int i = 0; i < _particleCount; i++)
        {
            Sprite sprite = _particleSprites[Random.Range(0, _particleSprites.Length)];
            Vector2 position = Vector2.zero;
            Vector2 drift;

            if (banner)
            {
                // 띠 전체에서 반딧불처럼 위로 떠오르며 옆으로 조금 흩어진다.
                position = new Vector2(Random.Range(-_particleSpreadX, _particleSpreadX), Random.Range(-10f, 10f));
                drift = new Vector2(position.x * 0.25f + Random.Range(-15f, 15f),
                    Random.Range(_particleDistance.x, _particleDistance.y) * 0.5f);
            }
            else
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f);
                drift = direction * Random.Range(_particleDistance.x, _particleDistance.y);
            }

            _particles.Emit(new UI_FXParticles.Particle
            {
                Sprite = sprite,
                Color = _particleColor,
                Position = position,
                Drift = drift,
                Size = banner ? Random.Range(8f, 20f) : Random.Range(14f, 30f),
                Lifetime = Random.Range(_particleLifetime.x, _particleLifetime.y),
                EndScale = 0.2f,
                Spin = Random.Range(-180f, 180f)
            });
        }
    }

    // CLEAR로 사라진 패널을 되돌린다. 숫자 글자는 UI_RemainingMonster가 다시 쓴다.
    private void Restore()
    {
        _isCleared = false;
        _clearSequence?.Kill();
        _emblemSpinTween?.Kill();
        _particles?.Clear();
        ResetBanner();

        if (_group != null) _group.alpha = 1f;
        if (_count != null)
        {
            _count.color = CountColor;
            _count.rectTransform.localScale = Vector3.one;
        }

        UI_FXUtil.SetAlpha(_flash, 0f);
        UI_FXUtil.SetAlpha(_glow, 0f);
        UI_FXUtil.SetAlpha(_star, 0f);
    }

    private void KillAll()
    {
        _countTween?.Kill(true);
        _iconTween?.Kill(true);
        _nearClearTween?.Kill();
        _emblemSpinTween?.Kill();
        _isNearClear = false;
        UI_FXUtil.SetAlpha(_nearClearTint, 0f);
        UI_FXUtil.SetAlpha(_nearClearHalo, 0f);
        if (_count != null && !_isCleared) _count.color = _countBaseColor;
    }
}
