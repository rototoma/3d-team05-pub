using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 켜져 있는 동안 아이콘 뒤에 머무는 노란 빛. 크기가 천천히 커졌다 작아지기를 반복하고, 꺼지거나 터지면 사라진다.
public class LightMarkerAuraFX : LightMarkerFX
{
    [Header("구성")]
    [SerializeField] private Image _aura;

    [Header("노란 빛")]
    [SerializeField, Range(0f, 1f)] private float _alpha = 0.5f;
    [Tooltip("켜지거나 꺼질 때 밝기가 바뀌는 시간(초)")]
    [SerializeField] private float _fadeDuration = 0.25f;
    [Tooltip("터질 때 사라지는 시간(초)")]
    [SerializeField] private float _burstFadeDuration = 0.2f;
    [SerializeField] private float _minScale = 0.85f;
    [SerializeField] private float _maxScale = 1.25f;
    [Tooltip("작은 크기에서 큰 크기까지 가는 시간(초). 다시 작아지는 데도 같은 시간이 걸린다")]
    [SerializeField] private float _cycleDuration = 1.2f;

    private bool _initialized;
    private Tween _fadeTween;
    private Tween _scaleTween;

    private void Awake()
    {
        Initialize();
    }

    public override void PlayOn()
    {
        Initialize();
        Kill();
        Fade(_alpha, _fadeDuration);
        StartBreath();
    }

    public override void PlayOff()
    {
        Initialize();
        Kill();
        Fade(0f, _fadeDuration);
    }

    public override void PlayBurst()
    {
        Initialize();
        Kill();
        Fade(0f, _burstFadeDuration);
    }

    public override void Snap(bool on)
    {
        Initialize();
        Kill();
        UI_FXUtil.SetAlpha(_aura, on ? _alpha : 0f);

        if (on) StartBreath();
    }

    public override void Kill()
    {
        _fadeTween?.Kill();
        _scaleTween?.Kill();
        _fadeTween = null;
        _scaleTween = null;
    }

    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        UI_FXUtil.SetAlpha(_aura, 0f);
    }

    // 투명도만 바꾼다. 크기 반복은 따로 돈다.
    private void Fade(float alpha, float duration)
    {
        if (_aura == null) return;

        _fadeTween = Prepare(_aura.DOFade(alpha, duration));
    }

    // 작은 크기에서 큰 크기까지 천천히 커졌다 작아지기를 반복한다. 밝기는 바꾸지 않는다.
    private void StartBreath()
    {
        if (_aura == null || _cycleDuration <= 0f) return;

        RectTransform auraRect = _aura.rectTransform;
        auraRect.localScale = Vector3.one * _minScale;
        _scaleTween = Prepare(auraRect.DOScale(_maxScale, _cycleDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo));
    }
}
