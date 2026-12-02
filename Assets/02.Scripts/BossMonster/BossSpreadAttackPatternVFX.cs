using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 부채꼴 탄막 패턴(BossSpreadPattern)의 발사 알림(VolleyEffectRequested)을 받아 발사 기준 위치(SpawnAnchor)에 충격파 이펙트를 생성하고,
/// 모든 타에서 같은 세기로 카메라를 흔든다. 이펙트는 씬 루트에 만들어 보스를 따라가지 않으며,
/// 보스 현재 속성 머티리얼의 Base Color 색조로 색을 맞춘다.
/// 파티클 색뿐 아니라 렌더러 머티리얼 색(Tinted Material Color Properties)도 MaterialPropertyBlock으로 같은 색조로 바꾼다(공유 머티리얼은 그대로).
/// </summary>
public class BossSpreadAttackPatternVFX : MonoBehaviour
{
    [Header("Patterns")]
    [Tooltip("발사 알림을 구독할 패턴들의 루트. 비워 두면 보스 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Effect")]
    [Tooltip("발사 기준 위치에 생성할 충격파 이펙트 프리팹")]
    [SerializeField] private GameObject _shockWavePrefab;
    [Tooltip("충격파 이펙트의 수명(초)")]
    [Min(0f)]
    [SerializeField] private float _effectLifetime = 3f;
    [Tooltip("미리 생성할 충격파 이펙트 개수")]
    [Min(0)]
    [SerializeField] private int _prewarmCount = 3;

    [Header("Camera Shake")]
    [Tooltip("타가 발사될 때마다 주는 카메라 흔들림 세기")]
    [Min(0f)]
    [SerializeField] private float _shakeAmplitude = 0.2f;
    [Tooltip("카메라 흔들림 지속 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _shakeDuration = 0.3f;

    [Header("Color")]
    [Tooltip("현재 속성 머티리얼의 Base Color 색조로 이펙트를 맞춘다. 비어 있으면 원본 색을 쓴다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;
    [Tooltip("속성 색조로 바꿀 머티리얼 색 프로퍼티 이름. 쉐이더가 이 색 × 파티클 색으로 그리므로 함께 바꿔야 속성 색이 보인다")]
    [SerializeField] private string[] _tintedMaterialColorProperties = { "_Color" };

    private readonly List<ParticleSystemRenderer> _rendererBuffer = new List<ParticleSystemRenderer>();
    private MaterialPropertyBlock _propertyBlock;
    private int[] _tintedPropertyIds;
    private BossSpreadPattern[] _patterns;
    private Transform _bossTransform;
    private BossStatus _status;

    private void Awake()
    {
        BossController boss = GetComponentInParent<BossController>();
        if (boss == null || _shockWavePrefab == null)
        {
            Debug.LogError($"[{nameof(BossSpreadAttackPatternVFX)}] BossController를 찾을 수 없거나 Shock Wave Prefab이 비어 있습니다.", this);
            enabled = false;
            return;
        }

        _bossTransform = boss.transform;
        _status = boss.Status;
        _propertyBlock = new MaterialPropertyBlock();
        List<int> propertyIds = new List<int>();
        if (_tintedMaterialColorProperties != null)
        {
            foreach (string propertyName in _tintedMaterialColorProperties)
            {
                if (!string.IsNullOrEmpty(propertyName))
                {
                    propertyIds.Add(Shader.PropertyToID(propertyName));
                }
            }
        }

        _tintedPropertyIds = propertyIds.ToArray();
        Transform patternRoot = _patternRoot != null ? _patternRoot : boss.transform;
        _patterns = patternRoot.GetComponentsInChildren<BossSpreadPattern>(true);
        if (_patterns.Length == 0)
        {
            Debug.LogWarning($"[{nameof(BossSpreadAttackPatternVFX)}] {patternRoot.name} 아래에 BossSpreadPattern이 없어 충격파 이펙트를 생성하지 않습니다.", this);
        }
    }

    private void Start()
    {
        if (_shockWavePrefab != null && ObjectSpawnManager.HasInstance)
        {
            ObjectSpawnManager.Instance.Register(_shockWavePrefab, SpawnCategory.Vfx, _prewarmCount);
        }
    }

    private void OnEnable()
    {
        if (_patterns == null) return;

        foreach (BossSpreadPattern pattern in _patterns)
        {
            pattern.VolleyEffectRequested += HandleVolleyEffectRequested;
        }
    }

    private void OnDisable()
    {
        if (_patterns == null) return;

        foreach (BossSpreadPattern pattern in _patterns)
        {
            pattern.VolleyEffectRequested -= HandleVolleyEffectRequested;
        }
    }

    private void HandleVolleyEffectRequested(Vector3 position)
    {
        Vector3 forward = Vector3.ProjectOnPlane(_bossTransform.forward, Vector3.up);
        Quaternion rotation = forward.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(forward, Vector3.up)
            : Quaternion.identity;
        bool hasColor = TryGetEffectColor(out Color color);
        GameObject effect = ObjectSpawnManager.SpawnVfx(_shockWavePrefab, position, rotation, _effectLifetime, hasColor, color);
        ApplyMaterialTint(effect, hasColor, color);

        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_shakeAmplitude, _shakeDuration);
        }
    }

    private void ApplyMaterialTint(GameObject effect, bool hasColor, Color target)
    {
        if (effect == null) return;

        Color.RGBToHSV(target, out float hue, out float saturation, out _);
        effect.GetComponentsInChildren(true, _rendererBuffer);
        foreach (ParticleSystemRenderer effectRenderer in _rendererBuffer)
        {
            if (!hasColor || saturation < 0.01f)
            {
                effectRenderer.SetPropertyBlock(null);
                continue;
            }

            _propertyBlock.Clear();
            Material material = effectRenderer.sharedMaterial;
            if (material == null)
            {
                effectRenderer.SetPropertyBlock(null);
                continue;
            }

            bool hasTintedProperty = false;
            foreach (int propertyId in _tintedPropertyIds)
            {
                if (material.HasProperty(propertyId))
                {
                    _propertyBlock.SetColor(propertyId, ShiftHue(material.GetColor(propertyId), hue, saturation));
                    hasTintedProperty = true;
                }
            }

            effectRenderer.SetPropertyBlock(hasTintedProperty ? _propertyBlock : null);
        }
    }

    // ParticleHueTint와 같은 규칙으로 색조와 채도를 바꾸고 HDR 밝기와 알파를 유지한다.
    private static Color ShiftHue(Color source, float hue, float saturation)
    {
        Color.RGBToHSV(source, out _, out float sourceSaturation, out float value);
        Color result = Color.HSVToRGB(hue, sourceSaturation * saturation, value, true);
        result.a = source.a;
        return result;
    }

    private bool TryGetEffectColor(out Color color)
    {
        color = Color.white;
        if (_attributeVisual == null || _status == null) return false;

        return _attributeVisual.TryGetEffectColor(_status.CurrentAttribute, out color);
    }
}
