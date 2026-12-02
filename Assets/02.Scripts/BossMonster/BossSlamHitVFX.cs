using UnityEngine;

/// <summary>
/// 지정한 보스 패턴의 판정 알림(AreaHit)을 받아 판정 범위 중심에 타격 이펙트를 생성한다.
/// 판정 시점은 클립의 OnHit 이벤트이므로, 이펙트가 터지는 순간과 피해가 들어가는 순간이 같다.
/// 이펙트는 보스를 따라 움직이지 않도록 씬 루트에 만들고, 정한 시간이 지나면 파괴한다.
/// </summary>
public class BossSlamHitVFX : MonoBehaviour
{
    [Header("Pattern")]
    [Tooltip("판정 알림을 구독할 패턴")]
    [SerializeField] private BossPatternBase _pattern;

    [Header("Effect")]
    [Tooltip("판정 순간 범위 중심에 생성하는 이펙트 프리팹")]
    [SerializeField] private GameObject _hitEffectPrefab;
    [Tooltip("생성한 이펙트를 파괴하기까지의 시간(초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _effectLifetime = 3f;

    [Header("Camera")]
    [Tooltip("내려찍기 이펙트 생성 시 카메라 흔들림 세기")]
    [Min(0f)]
    [SerializeField] private float _hitShakeAmplitude = 0.25f;
    [Tooltip("내려찍기 이펙트 생성 시 카메라 흔들림 지속 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _hitShakeDuration = 0.35f;

    [Header("Size")]
    [Tooltip("판정 반경에 맞춰 이펙트 크기를 조절한다. 끄면 프리팹 크기 그대로 생성한다")]
    [SerializeField] private bool _scaleWithRadius = true;
    [Tooltip("프리팹이 원래 크기(배율 1)로 보이는 기준 반경(m). 판정 반경 / 기준 반경만큼 키우거나 줄인다")]
    [Min(0.01f)]
    [SerializeField] private float _referenceRadius = 2.6f;
    [Tooltip("반경 배율에 추가로 곱하는 전체 배율")]
    [Min(0f)]
    [SerializeField] private float _sizeMultiplier = 1f;

    private void Awake()
    {
        if (_pattern == null || _hitEffectPrefab == null)
        {
            Debug.LogError($"[{nameof(BossSlamHitVFX)}] Pattern 또는 Hit Effect Prefab이 비어 있습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (_pattern == null) return;

        _pattern.AreaHit += HandleAreaHit;
    }

    private void OnDisable()
    {
        if (_pattern == null) return;

        _pattern.AreaHit -= HandleAreaHit;
    }

    private void HandleAreaHit(BossAreaTelegraph telegraph)
    {
        Quaternion rotation = telegraph.Forward.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(telegraph.Forward, Vector3.up)
            : Quaternion.identity;

        GameObject effect = ObjectSpawnManager.SpawnVfx(_hitEffectPrefab, telegraph.Center, rotation, _effectLifetime);
        effect.transform.localScale = _hitEffectPrefab.transform.localScale * GetSizeScale(telegraph.Radius);

        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_hitShakeAmplitude, _hitShakeDuration);
        }
    }

    // 파티클 Scaling Mode가 Hierarchy여야 루트 스케일이 이펙트 전체에 적용된다
    private float GetSizeScale(float radius)
    {
        float scale = _scaleWithRadius ? radius / _referenceRadius : 1f;
        return scale * _sizeMultiplier;
    }
}
