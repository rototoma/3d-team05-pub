using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이어 피격과 낮은 체력을 화면 UI로 알린다.
///   - 피해를 받으면 화면 전체가 붉게 번쩍였다가 사라진다.
///   - 체력이 최대 체력의 일정 비율(기본 30%) 이하이면 화면 가장자리에 붉은 비네트가 맥박처럼 깜빡이고, 경고 효과음을 반복 재생한다.
/// 화면 효과 UI는 프리팹(PlayerHitScreenFX)으로 미리 만들어 두고, 보일 때만 SetActive(true), 다 사라지면 SetActive(false) 한다.
/// 색은 프리팹 이미지의 색을 그대로 쓰고, 불투명도만 이 스크립트가 조절한다.
/// 체력은 피격 외에도 회복·증강·씬 복원으로 바뀌므로 매 프레임 현재 값을 읽어 판단한다.
/// </summary>
[RequireComponent(typeof(PlayerStatus))]
public class PlayerHitScreenFX : MonoBehaviour
{
    [Header("피격 플래시")]
    [SerializeField] private Image _hitFlash;
    [SerializeField] private float _flashDuration = 0.35f;

    [Header("저체력 비네트")]
    [SerializeField] private Image _lowHpVignette;
    [SerializeField] private float _lowHpRatio = 0.3f;
    [SerializeField] private float _vignetteMinAlpha = 0.45f;
    [SerializeField] private float _vignetteMaxAlpha = 0.85f;
    [SerializeField] private float _vignettePulseSpeed = 1.4f;
    [SerializeField] private float _vignetteFadeTime = 0.4f;

    [Header("저체력 경고음")]
    [SerializeField] private string _lowHpLoopSfxKey = "PlayerHealthWarn";

    private PlayerStatus _status;
    private Color _basicColor = new Color(0.3679245f, 0, 0);
    private float _flashTimer;
    // 0이면 비네트 꺼짐, 1이면 완전히 켜짐. 켜고 끌 때 부드럽게 바꾼다.
    private float _vignetteBlend;
    private bool _isWarnSoundPlaying;

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();

        _hitFlash.gameObject.SetActive(false);
        _lowHpVignette.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        _status.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        _status.Damaged -= OnDamaged;
        StopWarnSound();
    }

    // 히트스톱으로 시간이 느려져도 연출이 멈추지 않게 실제 시간으로 진행한다.
    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        UpdateFlash(deltaTime);
        UpdateLowHp(deltaTime);
    }

    private void OnDamaged(DamageInfo damageInfo)
    {
        if (_hitFlash == null) return;

        _flashTimer = _flashDuration;
        _hitFlash.gameObject.SetActive(true);
    }

    private void UpdateFlash(float deltaTime)
    {
        if (_hitFlash == null || !_hitFlash.gameObject.activeSelf) return;

        _flashTimer = Mathf.Max(0f, _flashTimer - deltaTime);
        if (_flashTimer <= 0f || _flashDuration <= 0f)
        {
            _hitFlash.gameObject.SetActive(false);
            return;
        }

        float t = _flashTimer / _flashDuration;
        // 처음에 빠르게 빠지도록 제곱 곡선을 쓴다.
        SetAlpha(_hitFlash, _basicColor, t * t);
    }

    private void UpdateLowHp(float deltaTime)
    {
        float maxHp = _status.MaxHp;
        float hpRatio = maxHp > 0f ? _status.CurrentHp / maxHp : 1f;
        bool isLowHp = _status.CurrentHp > 0f && hpRatio <= _lowHpRatio;

        if (isLowHp)
        {
            PlayWarnSound();
        }
        else
        {
            StopWarnSound();
        }

        if (_lowHpVignette == null) return;

        float step = _vignetteFadeTime > 0f ? deltaTime / _vignetteFadeTime : 1f;
        _vignetteBlend = Mathf.MoveTowards(_vignetteBlend, isLowHp ? 1f : 0f, step);

        bool shouldShow = _vignetteBlend > 0f;
        if (_lowHpVignette.gameObject.activeSelf != shouldShow)
        {
            _lowHpVignette.gameObject.SetActive(shouldShow);
        }

        if (!shouldShow) return;

        // 경고 구간 안에서 체력이 낮을수록 진해진다.
        float severity = _lowHpRatio > 0f ? 1f - Mathf.Clamp01(hpRatio / _lowHpRatio) : 1f;
        float baseAlpha = Mathf.Lerp(_vignetteMinAlpha, _vignetteMaxAlpha, severity);
        float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * _vignettePulseSpeed * Mathf.PI * 2f);
        float pulse = 1f - wave;
        SetAlpha(_lowHpVignette, _basicColor, baseAlpha * pulse * _vignetteBlend);
    }

    // PlayLoopSfx는 이미 재생 중이면 다시 틀지 않으므로, 씬 이동으로 꺼졌을 때도 다시 켜지도록 매 프레임 부른다.
    private void PlayWarnSound()
    {
        if (string.IsNullOrEmpty(_lowHpLoopSfxKey)) return;

        SoundManager.PlayLoopSfx(_lowHpLoopSfxKey);
        _isWarnSoundPlaying = true;
    }

    private void StopWarnSound()
    {
        if (!_isWarnSoundPlaying) return;

        SoundManager.StopLoopSfx(_lowHpLoopSfxKey);
        _isWarnSoundPlaying = false;
    }

    // 프리팹 이미지 색의 불투명도에 alpha를 곱한다.
    private static void SetAlpha(Image image, Color baseColor, float alpha)
    {
        baseColor.a *= Mathf.Clamp01(alpha);
        image.color = baseColor;
    }
}