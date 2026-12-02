using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 번쩍이는 빛. 켜지면 아이콘이 번쩍이고 부드러운 빛이 한 번 퍼져 나가며 사라진다.
// 터지면 크게 번쩍이고, 둥근 빛이 크게 퍼지며, 가운데에서 별 모양 섬광이 순간 커졌다가 사라진다.
public class LightMarkerGlowFX : LightMarkerFX
{
    [Header("구성")]
    [Tooltip("아이콘 위에 겹쳐 번쩍이는 이미지")]
    [SerializeField] private Image _flash;
    [Tooltip("켜질 때 퍼지는 빛, 터질 때 크게 번쩍이는 둥근 빛으로 함께 쓴다")]
    [SerializeField] private Image _pulse;
    [Tooltip("터질 때 가운데에서 번쩍이는 별 모양 섬광")]
    [SerializeField] private Image _glint;

    [Header("켜짐 번쩍임")]
    [SerializeField, Range(0f, 1f)] private float _onFlashAlpha = 0.8f;
    [SerializeField] private float _onFlashDuration = 0.35f;

    [Header("켜짐 퍼지는 빛")]
    [SerializeField, Range(0f, 1f)] private float _pulseAlpha = 0.7f;
    [Tooltip("시작 크기 배율. 끝 크기 배율까지 커지며 사라진다")]
    [SerializeField] private float _pulseStartScale = 0.6f;
    [SerializeField] private float _pulseEndScale = 2.2f;
    [SerializeField] private float _pulseDuration = 0.6f;

    [Header("폭발")]
    [Tooltip("터질 때 번쩍임 시간(초). 길면 조각이 흩어지는 동안 수정 모양이 남아 보인다")]
    [SerializeField] private float _burstFlashDuration = 0.18f;
    [Tooltip("터질 때 둥근 빛이 번쩍이며 커지는 크기 배율(시작→끝)")]
    [SerializeField] private Vector2 _burstFlareScale = new Vector2(0.5f, 3f);
    [SerializeField] private float _burstFlareDuration = 0.3f;
    [Tooltip("별 섬광이 가장 커지는 크기 배율")]
    [SerializeField] private float _glintPeakScale = 1.3f;
    [Tooltip("별 섬광이 커지는 시간(초). 이후 같은 시간의 세 배 동안 줄어들며 사라진다")]
    [SerializeField] private float _glintGrowDuration = 0.07f;

    private bool _initialized;
    private Tween _flashTween;
    private Tween _pulseTween;
    private Tween _glintTween;

    private void Awake()
    {
        Initialize();
    }

    public override void PlayOn()
    {
        Initialize();
        Kill();
        PlayFlash(_onFlashAlpha, _onFlashDuration);
        PlayPulse();
    }

    public override void PlayOff()
    {
        Initialize();
        Kill();
        UI_FXUtil.SetAlpha(_flash, 0f);
    }

    public override void PlayBurst()
    {
        Initialize();
        Kill();
        PlayFlash(1f, _burstFlashDuration);
        PlayFlare();
        PlayGlint();
    }

    public override void Snap(bool on)
    {
        Initialize();
        Kill();
        UI_FXUtil.SetAlpha(_flash, 0f);
    }

    // 퍼지는 빛은 켜짐 연출에서만 잠깐 보이므로 끊기면 바로 숨긴다.
    public override void Kill()
    {
        _flashTween?.Kill();
        _pulseTween?.Kill();
        _glintTween?.Kill();
        _flashTween = null;
        _pulseTween = null;
        _glintTween = null;

        if (_pulse != null) _pulse.rectTransform.localScale = Vector3.one;
        UI_FXUtil.SetAlpha(_glint, 0f);
        UI_FXUtil.SetAlpha(_pulse, 0f);
    }

    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        UI_FXUtil.SetAlpha(_flash, 0f);
        UI_FXUtil.SetAlpha(_pulse, 0f);
        UI_FXUtil.SetAlpha(_glint, 0f);
    }

    private void PlayFlash(float alpha, float duration)
    {
        if (_flash == null) return;

        UI_FXUtil.SetAlpha(_flash, 0f);
        _flashTween = Prepare(DOTween.Sequence()
            .Append(_flash.DOFade(alpha, duration * 0.25f))
            .Append(_flash.DOFade(0f, duration * 0.75f)));
    }

    // 부드러운 빛이 작게 시작해 커지며 사라진다. 켜질 때 한 번만 나온다.
    private void PlayPulse()
    {
        if (_pulse == null) return;

        RectTransform pulseRect = _pulse.rectTransform;
        pulseRect.localScale = Vector3.one * _pulseStartScale;
        UI_FXUtil.SetAlpha(_pulse, _pulseAlpha);

        _pulseTween = Prepare(DOTween.Sequence()
            .Join(pulseRect.DOScale(_pulseEndScale, _pulseDuration).SetEase(Ease.OutCubic))
            .Join(_pulse.DOFade(0f, _pulseDuration).SetEase(Ease.InQuad)));
    }

    // 둥근 빛이 밝게 번쩍이며 크게 퍼진다.
    private void PlayFlare()
    {
        if (_pulse == null) return;

        RectTransform pulseRect = _pulse.rectTransform;
        pulseRect.localScale = Vector3.one * _burstFlareScale.x;
        UI_FXUtil.SetAlpha(_pulse, 1f);

        _pulseTween = Prepare(DOTween.Sequence()
            .Join(pulseRect.DOScale(_burstFlareScale.y, _burstFlareDuration).SetEase(Ease.OutQuad))
            .Join(_pulse.DOFade(0f, _burstFlareDuration).SetEase(Ease.InQuad)));
    }

    // 가운데에서 별 모양 빛이 순간 커졌다가 줄어들며 사라진다.
    private void PlayGlint()
    {
        if (_glint == null) return;

        RectTransform glintRect = _glint.rectTransform;
        glintRect.localScale = Vector3.one * 0.2f;
        glintRect.localEulerAngles = Vector3.zero;
        UI_FXUtil.SetAlpha(_glint, 1f);

        float shrink = _glintGrowDuration * 3f;
        _glintTween = Prepare(DOTween.Sequence()
            .Append(glintRect.DOScale(_glintPeakScale, _glintGrowDuration).SetEase(Ease.OutQuad))
            .Append(glintRect.DOScale(0f, shrink).SetEase(Ease.InQuad))
            .Join(_glint.DOFade(0f, shrink).SetEase(Ease.InQuad))
            .Insert(0f, glintRect.DOLocalRotate(new Vector3(0f, 0f, 45f), _glintGrowDuration + shrink)));
    }
}
