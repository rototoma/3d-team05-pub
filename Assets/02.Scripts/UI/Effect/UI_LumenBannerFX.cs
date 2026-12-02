using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// 루멘 HUD의 스테이지·웨이브 배너 연출. 타이틀 화면의 문양(빛·어둠 사방 별, ◇ 장식선, 자간을 넓힌 글자)을 따른다.
// 나타나기 (빛으로 새기고)
// - 빛(금) 사방 별이 피어나고, 어둠(보라) 별이 45도 엇갈려 뒤에 선다.
// - 장식선이 가운데에서 양옆으로 펼쳐지고, 흩어진 글자가 가운데로 모이며 흰빛에서 제 색으로 식는다.
// - 금빛 빛줄기가 글자 위를 한 번 훑고, 빛 입자가 떠오른다.
// 사라지기 (어둠으로 꿰뚫는다)
// - 글자가 보랏빛으로 물들고, 어둠 별이 커지며 번지는 동안 장식선이 가운데로 거둬지고 전체가 흐려진다.
// 모든 구성은 비워 둘 수 있다. 스테이지 배너는 별·부제를, 웨이브 배너는 띠(Panel)·양옆 장식을 쓴다.
// 시간은 게임 시간(timeScale)을 따른다. StageManager가 같은 시간으로 배너가 끝나기를 기다리기 때문이다.
public class UI_LumenBannerFX : MonoBehaviour, IBannerFX
{
    [Header("구성")]
    [Tooltip("배너 전체. 사라질 때 흐려진다")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("글자 뒤 어두운 띠. 씬에 칠해 둔 투명도까지 나타난다")]
    [SerializeField] private Image _band;
    [Tooltip("글자 뒤 바탕판. 띠(_band)와 같은 때에 씬에 칠해 둔 투명도까지 나타난다")]
    [SerializeField] private Graphic[] _backdrops;
    [Tooltip("가운데에서 가로로 열리는 판(웨이브 배너의 띠 등). 피벗은 가운데")]
    [SerializeField] private RectTransform _panel;
    [Tooltip("가로로 펼쳐지는 장식선. 피벗 쪽에서 바깥으로 자란다")]
    [SerializeField] private RectTransform[] _lines;
    [Tooltip("가운데에서 바깥 자리로 미끄러져 나가는 장식(양옆 ◇ 등)")]
    [SerializeField] private RectTransform[] _sideOrnaments;

    [Header("문양")]
    [Tooltip("빛(금) 사방 별")]
    [SerializeField] private Image _emblemLight;
    [Tooltip("빛 별 뒤로 45도 엇갈린 어둠(보라) 별")]
    [SerializeField] private Image _emblemDark;
    [Tooltip("별 뒤에서 한 번 번지는 빛")]
    [SerializeField] private Image _burst;
    [SerializeField, Range(0f, 1f)] private float _burstAlpha = 0.7f;

    [Header("글자")]
    [SerializeField] private TextMeshProUGUI _title;
    [Tooltip("제목 자간: 흩어진 시작 → 자리 잡은 끝")]
    [SerializeField] private Vector2 _titleSpacing = new Vector2(60f, 12f);
    [SerializeField] private TextMeshProUGUI _subtitle;
    [SerializeField] private Vector2 _subtitleSpacing = new Vector2(90f, 40f);
    [Tooltip("다 드러난 뒤 아래에서 떠오르는 안내 문구 (클리어 배너의 포탈 안내 등)")]
    [SerializeField] private TextMeshProUGUI _caption;
    [Tooltip("안내 문구가 떠오르기 시작하는 때. 나타나기 시간에 대한 비율")]
    [SerializeField, Range(0f, 1.5f)] private float _captionAt = 0.75f;
    [Tooltip("글자가 막 나타날 때의 빛 색. 제 색으로 식는다")]
    [SerializeField] private Color _lightColor = new Color(1f, 0.98f, 0.92f, 1f);
    [Tooltip("사라질 때 글자를 물들이는 어둠 색")]
    [SerializeField] private Color _darkColor = new Color(0.62f, 0.5f, 0.92f, 1f);

    [Header("빛줄기")]
    [Tooltip("글자 위를 한 번 훑는 빛줄기. 배너 가운데 기준 x를 _sweepRangeX 사이로 움직인다")]
    [SerializeField] private Image _sweep;
    [SerializeField] private Vector2 _sweepRangeX = new Vector2(-420f, 420f);
    [SerializeField, Range(0f, 1f)] private float _sweepAlpha = 0.8f;

    [Header("입자")]
    [Tooltip("입자를 붙일 곳. 배너 가운데")]
    [SerializeField] private RectTransform _particleLayer;
    [SerializeField] private Material _particleMaterial;
    [SerializeField] private Sprite[] _particleSprites;
    [SerializeField] private Color _particleColor = new Color(1f, 0.88f, 0.6f, 1f);
    [SerializeField] private int _particleCount = 24;
    [Tooltip("입자가 생기는 가로 폭 절반(px)")]
    [SerializeField] private float _particleSpreadX = 380f;
    [SerializeField] private Vector2 _particleRise = new Vector2(30f, 110f);
    [SerializeField] private Vector2 _particleLifetime = new Vector2(0.7f, 1.3f);
    [SerializeField] private Vector2 _particleSize = new Vector2(8f, 22f);

    // 나타나는 순간 가운데에서 빛이 팡 터진다(클리어 배너용). 모두 비워 두면 터지지 않는다.
    [Header("빛 터짐 (비워 두면 없음)")]
    [Tooltip("가운데에서 커지며 도는 별빛")]
    [SerializeField] private Image _flare;
    [Tooltip("양옆으로 뻗는 가로 빛줄기")]
    [SerializeField] private Image _lightLine;
    [Tooltip("배너 전체를 한 번 밝히는 빛")]
    [SerializeField] private Image _flash;
    [Tooltip("사방으로 튀는 빛 입자 수. 입자 설정(_particleLayer 등)을 함께 쓴다")]
    [SerializeField] private int _burstParticleCount;
    [SerializeField] private Vector2 _burstDistance = new Vector2(180f, 620f);
    [Tooltip("위아래로 퍼지는 정도. 1이면 원형, 작을수록 가로로 납작하게 퍼진다")]
    [SerializeField, Range(0f, 1f)] private float _burstVerticalRatio = 0.35f;
    [SerializeField] private Vector2 _burstLifetime = new Vector2(0.6f, 1.1f);

    [Header("시간")]
    [SerializeField] private float _showDuration = 0.9f;
    [SerializeField] private float _hideDuration = 0.6f;

    // 효과음은 SoundManager의 사운드 라이브러리 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    [Header("효과음 키 (비워 두면 소리 없음)")]
    [SerializeField] private string _showSfxKey;
    [Tooltip("글자가 자리 잡으며 빛나는 순간")]
    [SerializeField] private string _flashSfxKey;
    [SerializeField] private string _hideSfxKey;
    [SerializeField] private float _hideSfxDelay;

    private const float FlashAtRatio = 0.8f;

    private bool _initialized;
    private Sequence _sequence;
    private UI_FXParticles _particles;

    private Color _titleColor;
    private Color _subtitleColor;
    private float _bandAlpha;
    private float[] _backdropAlphas;
    private float _flareAlpha;
    private float _lightLineAlpha;
    private float _flashAlpha;
    private float _emblemLightAlpha;
    private float _emblemDarkAlpha;
    private float _captionAlpha;
    private Vector2 _captionPosition;
    private Vector2[] _ornamentPositions;
    private Quaternion _emblemDarkRotation;

    public bool IsPlaying => _sequence != null && _sequence.IsActive();
    public float ShowDuration => _showDuration;

    private void Awake()
    {
        Initialize();
    }

    private void OnDisable()
    {
        Stop();
    }

    // 씬에 배치해 둔 색·위치를 다 드러난 모습의 기준값으로 읽는다. 처음 한 번만 읽는다.
    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        if (_title != null) _titleColor = _title.color;
        if (_subtitle != null) _subtitleColor = _subtitle.color;
        _bandAlpha = GetAlpha(_band);
        if (_backdrops != null)
        {
            _backdropAlphas = new float[_backdrops.Length];
            for (int i = 0; i < _backdrops.Length; i++)
            {
                _backdropAlphas[i] = GetAlpha(_backdrops[i]);
            }
        }
        _flareAlpha = GetAlpha(_flare);
        _lightLineAlpha = GetAlpha(_lightLine);
        _flashAlpha = GetAlpha(_flash);
        _emblemLightAlpha = GetAlpha(_emblemLight);
        _emblemDarkAlpha = GetAlpha(_emblemDark);
        if (_caption != null)
        {
            _captionAlpha = _caption.color.a;
            _captionPosition = _caption.rectTransform.anchoredPosition;
        }
        if (_emblemDark != null) _emblemDarkRotation = _emblemDark.rectTransform.localRotation;

        if (_sideOrnaments != null)
        {
            _ornamentPositions = new Vector2[_sideOrnaments.Length];
            for (int i = 0; i < _sideOrnaments.Length; i++)
            {
                if (_sideOrnaments[i] != null) _ornamentPositions[i] = _sideOrnaments[i].anchoredPosition;
            }
        }

        if (_particleLayer != null) _particles = new UI_FXParticles(_particleLayer, _particleMaterial);
        ResetVisible();
    }

    public float Play(float holdDuration, Action onHidden, float delay = 0f, Action onHideStart = null)
    {
        float total = Mathf.Max(0f, delay) + _showDuration + Mathf.Max(0f, holdDuration) + _hideDuration;
        PlayWithin(total, onHidden, delay, onHideStart);
        return total;
    }

    public void PlayWithin(float totalDuration, Action onHidden, float delay = 0f, Action onHideStart = null,
        bool playSfx = true)
    {
        Initialize();
        Stop();

        delay = Mathf.Clamp(delay, 0f, Mathf.Max(0f, totalDuration));
        float available = totalDuration - delay;

        // 남은 시간이 나타나기+사라지기보다 짧으면 두 연출을 비율대로 줄인다.
        float show = _showDuration;
        float hide = _hideDuration;
        if (available > 0f && available < show + hide)
        {
            float ratio = available / (show + hide);
            show *= ratio;
            hide *= ratio;
        }

        float showStart = delay;
        float hideStart = Mathf.Max(showStart + show, totalDuration - hide);

        PrepareHidden();

        _sequence = DOTween.Sequence().SetLink(gameObject);
        InsertShow(showStart, show);
        InsertHide(hideStart, hide);

        if (playSfx)
        {
            // 사라지기 시간이 줄었으면 효과음 지연도 같은 비율로 줄이고, 배너가 끝난 뒤로 넘어가지 않게 한다.
            float hideSfxDelay = _hideDuration > 0f ? Mathf.Max(0f, _hideSfxDelay) * hide / _hideDuration : 0f;
            hideSfxDelay = Mathf.Min(hideSfxDelay, hide);
            InsertSfx(showStart, _showSfxKey);
            InsertSfx(showStart + show * FlashAtRatio, _flashSfxKey);
            InsertSfx(hideStart + hideSfxDelay, _hideSfxKey);
        }

        if (onHideStart != null) _sequence.InsertCallback(hideStart, () => onHideStart());

        // 시퀀스 길이를 totalDuration에 맞춘다 (머무는 시간이 길면 사라지기가 늦게 들어간다).
        _sequence.InsertCallback(Mathf.Max(0f, totalDuration), () => { });
        _sequence.OnComplete(() =>
        {
            // onHidden에서 배너를 끄면 OnDisable → Stop이 불린다. 끝난 시퀀스를 다시 죽이지 않도록 먼저 비운다.
            _sequence = null;
            onHidden?.Invoke();
            ResetVisible();
        });
    }

    public void Stop()
    {
        if (_sequence != null)
        {
            _sequence.Kill();
            _sequence = null;
        }

        if (!_initialized) return;

        _particles?.Clear();
        ResetVisible();
    }

    // ---- 나타나기 ----

    private void InsertShow(float at, float d)
    {
        // f는 나타나기 시간에 대한 비율
        float T(float f) => at + d * f;
        float D(float f) => Mathf.Max(0.01f, d * f);

        if (_band != null) _sequence.Insert(T(0f), _band.DOFade(_bandAlpha, D(0.5f)).SetEase(Ease.OutQuad));
        if (_backdrops != null)
        {
            for (int i = 0; i < _backdrops.Length; i++)
            {
                if (_backdrops[i] == null) continue;
                _sequence.Insert(T(0f), _backdrops[i].DOFade(_backdropAlphas[i], D(0.5f)).SetEase(Ease.OutQuad));
            }
        }
        if (_panel != null) _sequence.Insert(T(0f), _panel.DOScaleX(1f, D(0.55f)).SetEase(Ease.OutCubic));

        if (_emblemLight != null)
        {
            RectTransform rect = _emblemLight.rectTransform;
            _sequence.Insert(T(0f), _emblemLight.DOFade(_emblemLightAlpha, D(0.1f)));
            _sequence.Insert(T(0f), rect.DOScale(1.25f, D(0.35f)).SetEase(Ease.OutQuad));
            _sequence.Insert(T(0.35f), rect.DOScale(1f, D(0.25f)).SetEase(Ease.InOutSine));
            _sequence.Insert(T(0f), rect.DOLocalRotate(Vector3.zero, D(0.6f)).SetEase(Ease.OutCubic));
        }

        if (_emblemDark != null)
        {
            RectTransform rect = _emblemDark.rectTransform;
            _sequence.Insert(T(0.15f), _emblemDark.DOFade(_emblemDarkAlpha, D(0.3f)));
            _sequence.Insert(T(0.15f), rect.DOScale(1f, D(0.45f)).SetEase(Ease.OutBack));
        }

        if (_burst != null)
        {
            RectTransform rect = _burst.rectTransform;
            _sequence.Insert(T(0f), _burst.DOFade(_burstAlpha, D(0.08f)));
            _sequence.Insert(T(0f), rect.DOScale(1.2f, D(0.6f)).SetEase(Ease.OutCubic));
            _sequence.Insert(T(0.2f), _burst.DOFade(0f, D(0.6f)).SetEase(Ease.InQuad));
        }

        if (_lines != null)
        {
            foreach (RectTransform line in _lines)
            {
                if (line != null) _sequence.Insert(T(0.1f), line.DOScaleX(1f, D(0.6f)).SetEase(Ease.OutCubic));
            }
        }

        if (_sideOrnaments != null)
        {
            for (int i = 0; i < _sideOrnaments.Length; i++)
            {
                RectTransform ornament = _sideOrnaments[i];
                if (ornament == null) continue;
                _sequence.Insert(T(0.1f), ornament.DOAnchorPos(_ornamentPositions[i], D(0.6f)).SetEase(Ease.OutCubic));
                _sequence.Insert(T(0.1f), ornament.DOScale(1f, D(0.3f)).SetEase(Ease.OutBack));
            }
        }

        InsertGather(_title, _titleColor, _titleSpacing, T(0.25f), D(0.65f));
        InsertGather(_subtitle, _subtitleColor, _subtitleSpacing, T(0.5f), D(0.5f));

        if (_caption != null)
        {
            RectTransform rect = _caption.rectTransform;
            _sequence.Insert(T(_captionAt), _caption.DOFade(_captionAlpha, D(0.55f)).SetEase(Ease.OutQuad));
            _sequence.Insert(T(_captionAt), rect.DOAnchorPos(_captionPosition, D(0.55f)).SetEase(Ease.OutCubic));
        }

        if (_sweep != null)
        {
            RectTransform rect = _sweep.rectTransform;
            _sequence.Insert(T(0.35f), rect.DOAnchorPosX(_sweepRangeX.y, D(0.6f)).SetEase(Ease.InOutSine));
            _sequence.Insert(T(0.35f), _sweep.DOFade(_sweepAlpha, D(0.15f)));
            _sequence.Insert(T(0.75f), _sweep.DOFade(0f, D(0.2f)));
        }

        _sequence.InsertCallback(T(0.3f), EmitParticles);
        InsertBurst(T, D);
    }

    // 나타나는 순간 가운데에서 빛이 팡 터진다. 별빛이 커지며 돌고, 가로 빛줄기가 뻗고, 배너가 한 번 번쩍이며 입자가 사방으로 튄다.
    private void InsertBurst(Func<float, float> T, Func<float, float> D)
    {
        if (_flare != null)
        {
            RectTransform rect = _flare.rectTransform;
            _sequence.Insert(T(0f), rect.DOScale(1.4f, D(0.5f)).SetEase(Ease.OutCubic));
            _sequence.Insert(T(0f), rect.DOLocalRotate(new Vector3(0f, 0f, -90f), D(0.8f)).SetEase(Ease.OutCubic));
            _sequence.Insert(T(0f), _flare.DOFade(_flareAlpha, D(0.06f)));
            _sequence.Insert(T(0.2f), _flare.DOFade(0f, D(0.45f)).SetEase(Ease.InQuad));
        }

        if (_lightLine != null)
        {
            RectTransform rect = _lightLine.rectTransform;
            _sequence.Insert(T(0f), rect.DOScaleX(1f, D(0.3f)).SetEase(Ease.OutCubic));
            _sequence.Insert(T(0f), _lightLine.DOFade(_lightLineAlpha, D(0.05f)));
            _sequence.Insert(T(0.12f), rect.DOScaleY(0.3f, D(0.6f)).SetEase(Ease.InQuad));
            _sequence.Insert(T(0.25f), _lightLine.DOFade(0f, D(0.5f)).SetEase(Ease.InQuad));
        }

        if (_flash != null)
        {
            _sequence.Insert(T(0.12f), _flash.DOFade(_flashAlpha, D(0.06f)));
            _sequence.Insert(T(0.32f), _flash.DOFade(0f, D(0.55f)).SetEase(Ease.InQuad));
        }

        if (_burstParticleCount > 0) _sequence.InsertCallback(T(0f), EmitBurstParticles);
    }

    // 흩어진 글자가 가운데로 모이며 나타나고, 빛 색에서 제 색으로 식는다.
    private void InsertGather(TextMeshProUGUI text, Color baseColor, Vector2 spacing, float at, float duration)
    {
        if (text == null) return;

        _sequence.Insert(at, text.DOFade(baseColor.a, duration * 0.45f).SetEase(Ease.OutQuad));
        _sequence.Insert(at, DOTween.To(() => text.characterSpacing, v => text.characterSpacing = v, spacing.y, duration)
            .SetEase(Ease.OutCubic));
        _sequence.Insert(at + duration * 0.25f, TweenRGB(text, _lightColor, baseColor, duration * 0.9f));
    }

    // ---- 사라지기 ----

    private void InsertHide(float at, float d)
    {
        float T(float f) => at + d * f;
        float D(float f) => Mathf.Max(0.01f, d * f);

        if (_title != null) _sequence.Insert(T(0f), TweenRGB(_title, _titleColor, _darkColor, D(0.4f)));
        if (_subtitle != null) _sequence.Insert(T(0f), TweenRGB(_subtitle, _subtitleColor, _darkColor, D(0.4f)));
        if (_title != null)
        {
            _sequence.Insert(T(0.1f), DOTween.To(() => _title.characterSpacing, v => _title.characterSpacing = v,
                _titleSpacing.y + (_titleSpacing.x - _titleSpacing.y) * 0.35f, D(0.9f)).SetEase(Ease.InQuad));
        }

        if (_emblemDark != null)
        {
            RectTransform rect = _emblemDark.rectTransform;
            _sequence.Insert(T(0f), rect.DOScale(1.6f, D(0.7f)).SetEase(Ease.OutCubic));
            _sequence.Insert(T(0f), rect.DOLocalRotate(new Vector3(0f, 0f, 45f), D(0.7f), RotateMode.LocalAxisAdd)
                .SetEase(Ease.OutCubic));
        }

        if (_emblemLight != null)
        {
            RectTransform rect = _emblemLight.rectTransform;
            _sequence.Insert(T(0.05f), rect.DOScale(0f, D(0.6f)).SetEase(Ease.InBack));
            _sequence.Insert(T(0.05f), rect.DOLocalRotate(new Vector3(0f, 0f, -90f), D(0.6f)).SetEase(Ease.InQuad));
        }

        if (_lines != null)
        {
            foreach (RectTransform line in _lines)
            {
                if (line != null) _sequence.Insert(T(0.1f), line.DOScaleX(0f, D(0.8f)).SetEase(Ease.InCubic));
            }
        }

        if (_sideOrnaments != null)
        {
            foreach (RectTransform ornament in _sideOrnaments)
            {
                if (ornament != null) _sequence.Insert(T(0.1f), ornament.DOAnchorPosX(0f, D(0.8f)).SetEase(Ease.InCubic));
            }
        }

        if (_panel != null) _sequence.Insert(T(0.2f), _panel.DOScaleX(0f, D(0.8f)).SetEase(Ease.InCubic));
        if (_group != null) _sequence.Insert(T(0.35f), _group.DOFade(0f, D(0.65f)).SetEase(Ease.InQuad));
    }

    // 알파는 그대로 두고 RGB만 바꾼다. 같은 글자에 걸린 페이드와 겹쳐도 서로 덮어쓰지 않는다.
    private static Tween TweenRGB(TextMeshProUGUI text, Color from, Color to, float duration)
    {
        float t = 0f;
        return DOTween.To(() => t, v =>
        {
            t = v;
            Color c = Color.Lerp(from, to, v);
            c.a = text.color.a;
            text.color = c;
        }, 1f, duration).SetEase(Ease.OutQuad);
    }

    private void InsertSfx(float at, string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        _sequence.InsertCallback(at, () => SoundManager.PlaySfx(key));
    }

    private void EmitParticles()
    {
        if (_particles == null || _particleSprites == null || _particleSprites.Length == 0) return;

        for (int i = 0; i < _particleCount; i++)
        {
            _particles.Emit(new UI_FXParticles.Particle
            {
                Sprite = _particleSprites[Random.Range(0, _particleSprites.Length)],
                Color = _particleColor,
                Position = new Vector2(Random.Range(-_particleSpreadX, _particleSpreadX), Random.Range(-14f, 14f)),
                Drift = new Vector2(Random.Range(-20f, 20f), Random.Range(_particleRise.x, _particleRise.y)),
                Size = Random.Range(_particleSize.x, _particleSize.y),
                Lifetime = Random.Range(_particleLifetime.x, _particleLifetime.y),
                EndScale = 0.2f,
                Spin = Random.Range(-120f, 120f)
            });
        }
    }

    // 가운데에서 사방으로 튀는 빛 입자. 가로로 납작한 타원 방향으로 퍼진다.
    private void EmitBurstParticles()
    {
        if (_particles == null || _particleSprites == null || _particleSprites.Length == 0) return;

        for (int i = 0; i < _burstParticleCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * _burstVerticalRatio);
            _particles.Emit(new UI_FXParticles.Particle
            {
                Sprite = _particleSprites[Random.Range(0, _particleSprites.Length)],
                Color = _particleColor,
                Position = Vector2.zero,
                Drift = direction * Random.Range(_burstDistance.x, _burstDistance.y),
                Size = Random.Range(_particleSize.x, _particleSize.y) * 1.3f,
                Lifetime = Random.Range(_burstLifetime.x, _burstLifetime.y),
                EndScale = 0f,
                Spin = Random.Range(-180f, 180f)
            });
        }
    }

    // ---- 상태 ----

    // 시작 직전 모습. 모든 요소가 접히거나 투명하다.
    private void PrepareHidden()
    {
        if (_group != null) _group.alpha = 1f;
        SetAlpha(_band, 0f);
        SetBackdropAlpha(false);
        if (_panel != null) _panel.localScale = new Vector3(0f, 1f, 1f);

        if (_flare != null)
        {
            SetAlpha(_flare, 0f);
            _flare.rectTransform.localScale = Vector3.one * 0.1f;
            _flare.rectTransform.localRotation = Quaternion.identity;
        }

        if (_lightLine != null)
        {
            SetAlpha(_lightLine, 0f);
            _lightLine.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        }

        SetAlpha(_flash, 0f);

        if (_lines != null)
        {
            foreach (RectTransform line in _lines)
            {
                if (line != null) line.localScale = new Vector3(0f, 1f, 1f);
            }
        }

        if (_sideOrnaments != null)
        {
            foreach (RectTransform ornament in _sideOrnaments)
            {
                if (ornament == null) continue;
                ornament.anchoredPosition = new Vector2(0f, ornament.anchoredPosition.y);
                ornament.localScale = Vector3.zero;
            }
        }

        if (_emblemLight != null)
        {
            SetAlpha(_emblemLight, 0f);
            _emblemLight.rectTransform.localScale = Vector3.zero;
            _emblemLight.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        if (_emblemDark != null)
        {
            SetAlpha(_emblemDark, 0f);
            _emblemDark.rectTransform.localScale = Vector3.zero;
            _emblemDark.rectTransform.localRotation = _emblemDarkRotation;
        }

        if (_burst != null)
        {
            SetAlpha(_burst, 0f);
            _burst.rectTransform.localScale = Vector3.one * 0.3f;
        }

        PrepareText(_title, _titleSpacing.x);
        PrepareText(_subtitle, _subtitleSpacing.x);

        if (_caption != null)
        {
            _caption.alpha = 0f;
            _caption.rectTransform.anchoredPosition = _captionPosition + new Vector2(0f, -14f);
        }

        if (_sweep != null)
        {
            SetAlpha(_sweep, 0f);
            Vector2 position = _sweep.rectTransform.anchoredPosition;
            _sweep.rectTransform.anchoredPosition = new Vector2(_sweepRangeX.x, position.y);
        }
    }

    private void PrepareText(TextMeshProUGUI text, float spacing)
    {
        if (text == null) return;

        Color c = _lightColor;
        c.a = 0f;
        text.color = c;
        text.characterSpacing = spacing;
    }

    // 다 드러난 모습. 편집 중이나 연출이 멈췄을 때 이 모습으로 둔다.
    private void ResetVisible()
    {
        if (_group != null) _group.alpha = 1f;
        SetAlpha(_band, _bandAlpha);
        SetBackdropAlpha(true);
        if (_panel != null) _panel.localScale = Vector3.one;

        // 빛 터짐은 순간 연출이라 다 드러난 모습에서는 보이지 않는다.
        SetAlpha(_flare, 0f);
        SetAlpha(_lightLine, 0f);
        SetAlpha(_flash, 0f);
        if (_flare != null)
        {
            _flare.rectTransform.localScale = Vector3.one;
            _flare.rectTransform.localRotation = Quaternion.identity;
        }

        if (_lightLine != null) _lightLine.rectTransform.localScale = Vector3.one;

        if (_lines != null)
        {
            foreach (RectTransform line in _lines)
            {
                if (line != null) line.localScale = Vector3.one;
            }
        }

        if (_sideOrnaments != null)
        {
            for (int i = 0; i < _sideOrnaments.Length; i++)
            {
                if (_sideOrnaments[i] == null) continue;
                _sideOrnaments[i].anchoredPosition = _ornamentPositions[i];
                _sideOrnaments[i].localScale = Vector3.one;
            }
        }

        if (_emblemLight != null)
        {
            SetAlpha(_emblemLight, _emblemLightAlpha);
            _emblemLight.rectTransform.localScale = Vector3.one;
            _emblemLight.rectTransform.localRotation = Quaternion.identity;
        }

        if (_emblemDark != null)
        {
            SetAlpha(_emblemDark, _emblemDarkAlpha);
            _emblemDark.rectTransform.localScale = Vector3.one;
            _emblemDark.rectTransform.localRotation = _emblemDarkRotation;
        }

        if (_burst != null)
        {
            SetAlpha(_burst, 0f);
            _burst.rectTransform.localScale = Vector3.one;
        }

        if (_title != null)
        {
            _title.color = _titleColor;
            _title.characterSpacing = _titleSpacing.y;
        }

        if (_subtitle != null)
        {
            _subtitle.color = _subtitleColor;
            _subtitle.characterSpacing = _subtitleSpacing.y;
        }

        if (_caption != null)
        {
            _caption.alpha = _captionAlpha;
            _caption.rectTransform.anchoredPosition = _captionPosition;
        }

        SetAlpha(_sweep, 0f);
    }

    // visible이면 씬에 칠해 둔 투명도로, 아니면 투명하게 둔다.
    private void SetBackdropAlpha(bool visible)
    {
        if (_backdrops == null) return;

        for (int i = 0; i < _backdrops.Length; i++)
        {
            SetAlpha(_backdrops[i], visible ? _backdropAlphas[i] : 0f);
        }
    }

    private static float GetAlpha(Graphic graphic)
    {
        return graphic != null ? graphic.color.a : 0f;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;

        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
