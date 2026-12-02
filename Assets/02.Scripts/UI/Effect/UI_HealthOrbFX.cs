using UnityEngine;
using UnityEngine.UI;

// 체력 구슬의 피격·저체력 연출. 체력 액체 Image(UI_LiquidFill이 붙은 Filled Image)에 함께 붙인다.
// - 피격: 체력이 줄어든 순간 구슬의 빈 곳과 테두리가 잠깐 붉게 번쩍인다. 깎인 범위(체력 트레일)는 가리지 않는다.
// - 저체력: 체력 비율이 기준 이하면 빈 곳이 짙은 핏빛으로 차고 어두운 얼룩이 흐르며, 테두리 빛과 함께 심장 박동처럼 맥동한다.
// 체력 값은 Slider가 바꾼 Image.fillAmount를 지켜보고 알아내므로 UI_PlayerStatus 등 기존 코드는 손대지 않는다.
// 증강 선택처럼 게임이 멈춘 동안에도 연출이 끝나도록 실제 시간(unscaled)을 쓴다.
[RequireComponent(typeof(Image))]
public class UI_HealthOrbFX : MonoBehaviour, IMaterialModifier
{
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
    private static readonly int LowHealthId = Shader.PropertyToID("_LowHealth");
    private static readonly int EmptyFromId = Shader.PropertyToID("_EmptyFrom");

    private const float ChangeEpsilon = 0.002f;
    // 심장 박동 한 번 안에서 첫 박('두')과 둘째 박('근')이 가장 센 시점의 비율
    private const float FirstBeatPhase = 0.06f;
    private const float SecondBeatPhase = 0.26f;

    [Header("깎인 범위")]
    [Tooltip("체력 트레일 Image. 연출이 깎인 범위를 가리지 않도록 그 높이 위쪽에만 그린다")]
    [SerializeField] private Image _trail;

    [Header("피격")]
    [SerializeField] private float _hitDuration = 0.45f;
    [Tooltip("이보다 적게 줄면(최대 체력 대비 비율) 번쩍이지 않는다")]
    [SerializeField] private float _hitMinDamage = 0.001f;

    [Header("저체력")]
    [Tooltip("체력 비율이 이 값 이하면 저체력 연출을 켠다")]
    [SerializeField, Range(0f, 1f)] private float _lowHealthThreshold = 0.3f;
    [Tooltip("저체력 연출이 켜지고 꺼지는 데 걸리는 시간(초)")]
    [SerializeField] private float _lowHealthFadeTime = 0.4f;
    [Tooltip("심장 박동 한 번의 길이(초)")]
    [SerializeField] private float _heartbeatPeriod = 1.1f;
    [Tooltip("박동으로 오르내리는 세기. 0이면 맥동하지 않는다")]
    [SerializeField, Range(0f, 1f)] private float _heartbeatStrength = 0.35f;

    // 효과음은 SoundManager의 사운드 라이브러리 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    // 맥동처럼 실제 시간을 따르므로 UI 효과음으로 재생한다. 저체력일 때만 박동마다 '두근' 두 번 내고, 벗어나면 그친다.
    [Header("심장 박동 효과음 (비워 두면 소리 없음)")]
    [Tooltip("첫 박('두')마다 내는 효과음 키")]
    [SerializeField] private string _heartbeatSfxKey;
    [Tooltip("둘째 박('근')마다 내는 효과음 키. 보통 같은 소리를 더 작은 볼륨으로 등록한 키를 쓴다")]
    [SerializeField] private string _heartbeatSecondSfxKey;
    [Tooltip("둘째 박의 음 높이 배율. 1보다 작으면 첫 박보다 낮게 울린다")]
    [SerializeField] private float _heartbeatSecondPitch = 0.9f;
    [Tooltip("효과음 파일 시작부터 타격이 가장 센 지점까지의 시간(초). 이만큼 먼저 재생해 화면 맥동과 맞춘다")]
    [SerializeField] private float _heartbeatSfxLead = 0.02f;

    [Header("테두리 빛")]
    [Tooltip("구슬 테두리 바깥으로 퍼지는 붉은 빛. 테두리보다 먼저 그려지는(뒤에 있는) 고리 모양 Graphic. 색은 그 Graphic의 색을 쓰고 투명도만 바꾼다")]
    [SerializeField] private Graphic _rimGlow;
    [SerializeField, Range(0f, 1f)] private float _rimGlowHitAlpha = 0.8f;
    [SerializeField, Range(0f, 1f)] private float _rimGlowLowAlpha = 0.4f;

    private Image _image;
    private Material _material;
    private float _lastFill = -1f;
    private float _hit;
    private float _lowWeight;

    private float _hitValue;
    private float _lowValue;
    private float _emptyFrom;
    private float _appliedHit = -1f;
    private float _appliedLow = -1f;
    private float _appliedEmptyFrom = -1f;
    private float _lastHeartbeatPhase = -1f;

    private Image Image
    {
        get
        {
            if (_image == null) _image = GetComponent<Image>();
            return _image;
        }
    }

    private void OnEnable()
    {
        _lastFill = Image.fillAmount;
        _hit = 0f;
        _lastHeartbeatPhase = -1f;
        SetRimGlowAlpha(0f);
        Image.SetMaterialDirty();
    }

    private void OnDisable()
    {
        SetRimGlowAlpha(0f);
        if (_image != null) _image.SetMaterialDirty();
    }

    private void OnDestroy()
    {
        if (_material != null) DestroyImmediate(_material);
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        float fill = Image.fillAmount;

        if (_lastFill >= 0f && _lastFill - fill > _hitMinDamage) _hit = 1f;
        _lastFill = fill;

        if (_hit > 0f) _hit = Mathf.Max(0f, _hit - deltaTime / Mathf.Max(_hitDuration, 0.01f));

        // 0은 사망이므로 맥동을 멈춘다.
        float lowTarget = fill > 0f && fill <= _lowHealthThreshold ? 1f : 0f;
        _lowWeight = Mathf.MoveTowards(_lowWeight, lowTarget, deltaTime / Mathf.Max(_lowHealthFadeTime, 0.01f));
        UpdateHeartbeatSfx(lowTarget > 0f);

        _hitValue = _hit * _hit; // 처음에 강하고 빠르게 잦아든다
        _lowValue = _lowWeight * (1f - _heartbeatStrength + _heartbeatStrength * Heartbeat(Time.unscaledTime));
        _emptyFrom = Mathf.Max(fill, _trail != null ? _trail.fillAmount : 0f);

        SetRimGlowAlpha(Mathf.Max(_hitValue * _rimGlowHitAlpha, _lowValue * _rimGlowLowAlpha));

        if (Mathf.Abs(_hitValue - _appliedHit) > ChangeEpsilon
            || Mathf.Abs(_lowValue - _appliedLow) > ChangeEpsilon
            || Mathf.Abs(_emptyFrom - _appliedEmptyFrom) > 0.0001f)
        {
            Image.SetMaterialDirty();
        }
    }

    // 쿵-쿵 두 번 뛰고 쉬는 심장 박동 모양(0~1).
    private float Heartbeat(float time)
    {
        float phase = Mathf.Repeat(time / Mathf.Max(_heartbeatPeriod, 0.1f), 1f);
        float first = Mathf.Exp(-Sq((phase - FirstBeatPhase) / 0.05f));
        float second = 0.65f * Mathf.Exp(-Sq((phase - SecondBeatPhase) / 0.06f));
        return Mathf.Max(first, second);
    }

    // 저체력이면 화면 맥동의 두 박에 맞춰 효과음을 낸다. 타격 지점이 박과 겹치도록 _heartbeatSfxLead만큼 먼저 재생한다.
    private void UpdateHeartbeatSfx(bool isLow)
    {
        float period = Mathf.Max(_heartbeatPeriod, 0.1f);
        float phase = Mathf.Repeat((Time.unscaledTime + _heartbeatSfxLead) / period, 1f);
        float previous = _lastHeartbeatPhase;
        _lastHeartbeatPhase = phase;
        if (!isLow || previous < 0f) return;

        if (HasCrossed(previous, phase, FirstBeatPhase)) PlayHeartbeatSfx(_heartbeatSfxKey, 1f);
        if (HasCrossed(previous, phase, SecondBeatPhase)) PlayHeartbeatSfx(_heartbeatSecondSfxKey, _heartbeatSecondPitch);
    }

    // 지난 프레임과 이번 프레임 사이에 위상이 target을 지났는지. 한 바퀴 돌아 0으로 넘어간 경우도 다룬다.
    private static bool HasCrossed(float previous, float current, float target)
    {
        if (previous <= current) return previous < target && current >= target;

        return previous < target || current >= target;
    }

    private static void PlayHeartbeatSfx(string key, float pitch)
    {
        if (string.IsNullOrEmpty(key)) return;

        SoundManager.PlayUiSfx(key, pitch);
    }

    private static float Sq(float value)
    {
        return value * value;
    }

    private void SetRimGlowAlpha(float alpha)
    {
        if (_rimGlow == null) return;

        Color color = _rimGlow.color;
        if (Mathf.Approximately(color.a, alpha)) return;

        color.a = alpha;
        _rimGlow.color = color;
    }

    // UI_LiquidFill이 만든 머티리얼을 받아 이 연출의 값을 더한 사본을 돌려준다.
    public Material GetModifiedMaterial(Material baseMaterial)
    {
        if (!isActiveAndEnabled || baseMaterial == null || !baseMaterial.HasProperty(HitFlashId)) return baseMaterial;

        if (_material == null)
        {
            _material = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
        }
        else if (_material.shader != baseMaterial.shader)
        {
            _material.shader = baseMaterial.shader;
        }

        _material.CopyPropertiesFromMaterial(baseMaterial);
        _material.SetFloat(HitFlashId, _hitValue);
        _material.SetFloat(LowHealthId, _lowValue);
        _material.SetFloat(EmptyFromId, Mathf.Max(_emptyFrom, Image.fillAmount));
        _appliedHit = _hitValue;
        _appliedLow = _lowValue;
        _appliedEmptyFrom = _emptyFrom;
        return _material;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _hitDuration = Mathf.Max(0.01f, _hitDuration);
        _lowHealthFadeTime = Mathf.Max(0.01f, _lowHealthFadeTime);
        _heartbeatPeriod = Mathf.Max(0.1f, _heartbeatPeriod);
    }
#endif
}
