using UnityEngine;

/// <summary>
/// 보스 돌진 패턴(BossRushPattern)의 돌진 알림을 받아 돌진 이펙트를 재생한다.
/// RushStarted: 달리기를 시작한 자리에 시작 이펙트(1회)를 남기고, 보스에 붙은 반복 이펙트를 재생한다.
/// RushEnded: 반복 이펙트의 방출만 멈춘다. 이미 나온 잔상·먼지는 수명이 다할 때까지 자연스럽게 사라진다.
/// 시작 이펙트는 보스를 따라 움직이지 않도록 씬 루트에 만들고, 정한 시간이 지나면 파괴한다.
/// 반복 이펙트는 Awake에서 앵커 아래에 한 번만 만들어 두고 재생·정지만 한다. 앵커의 +Z가 돌진 방향이어야 한다
/// (돌진 중 보스는 돌진 방향을 바라본 채 회전하지 않는다).
/// 돌진이 시작될 때마다 이펙트 색조를 지금 속성 머티리얼의 Base Color 색조로 맞춘다 (Attribute Visual이 비어 있으면 원본 색).
/// </summary>
public class BossRushVFX : MonoBehaviour
{
    [Header("Patterns")]
    [Tooltip("돌진 알림을 구독할 패턴들이 있는 오브젝트. 비워 두면 보스(BossController) 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Effects")]
    [Tooltip("달리기를 시작한 자리에 한 번 남기는 이펙트 프리팹")]
    [SerializeField] private GameObject _startEffectPrefab;
    [Tooltip("생성한 시작 이펙트를 파괴하기까지의 시간(초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _startEffectLifetime = 3f;
    [Tooltip("돌진하는 동안 보스에 붙어 재생하는 이펙트 프리팹 (반복 재생)")]
    [SerializeField] private GameObject _loopEffectPrefab;
    [Tooltip("반복 이펙트를 붙일 위치. 비워 두면 보스 루트에 붙인다")]
    [SerializeField] private Transform _loopAnchor;

    [Header("Camera Shake")]
    [Tooltip("시작 이펙트 생성 시 카메라 흔들림 세기")]
    [Min(0f)]
    [SerializeField] private float _startShakeAmplitude = 0.15f;
    [Tooltip("시작 이펙트 생성 시 카메라 흔들림 지속 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _startShakeDuration = 0.3f;

    [Header("Color")]
    [Tooltip("속성별 머티리얼. 돌진 시작 시 지금 속성 머티리얼의 Base Color 색조로 이펙트 색조를 바꾼다. 비어 있으면 원본 색을 쓴다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;

    private BossRushPattern[] _rushPatterns;
    private Transform _bossTransform;   // 시작 이펙트는 보스 루트 발밑에서 터진다
    private BossStatus _status;
    private ParticleSystem[] _loopParticles;
    private ParticleHueTint _loopTint;

    private void Awake()
    {
        BossController boss = GetComponentInParent<BossController>();
        if (boss == null || _startEffectPrefab == null || _loopEffectPrefab == null)
        {
            Debug.LogError($"[{nameof(BossRushVFX)}] BossController를 찾을 수 없거나 Start / Loop Effect Prefab이 비어 있습니다.", this);
            enabled = false;
            return;
        }

        _bossTransform = boss.transform;
        _status = boss.Status;
        Transform patternRoot = _patternRoot != null ? _patternRoot : boss.transform;
        _rushPatterns = patternRoot.GetComponentsInChildren<BossRushPattern>(true);
        if (_rushPatterns.Length == 0)
        {
            Debug.LogWarning($"[{nameof(BossRushVFX)}] {patternRoot.name} 아래에 BossRushPattern이 없어 돌진 이펙트를 재생하지 않습니다.", this);
        }

        Transform anchor = _loopAnchor != null ? _loopAnchor : boss.transform;
        _loopParticles = CreateLoopEffect(_loopEffectPrefab, anchor);
        _loopTint = new ParticleHueTint(_loopParticles);
    }

    private void OnEnable()
    {
        if (_rushPatterns == null) return;

        foreach (BossRushPattern pattern in _rushPatterns)
        {
            pattern.RushStarted += HandleRushStarted;
            pattern.RushEnded += HandleRushEnded;
        }
    }

    private void OnDisable()
    {
        if (_rushPatterns != null)
        {
            foreach (BossRushPattern pattern in _rushPatterns)
            {
                pattern.RushStarted -= HandleRushStarted;
                pattern.RushEnded -= HandleRushEnded;
            }
        }

        Stop(_loopParticles, ParticleSystemStopBehavior.StopEmitting);
    }

    private void HandleRushStarted(Vector3 direction)
    {
        bool hasColor = TryGetEffectColor(out Color color);

        Quaternion rotation = direction.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(direction, Vector3.up)
            : _bossTransform.rotation;
        // 재사용한 이펙트에 이전 색이 남지 않도록 색이 없을 때도 원본 색으로 되돌린다
        GameObject startEffect = ObjectSpawnManager.SpawnVfx(_startEffectPrefab, _bossTransform.position, rotation, _startEffectLifetime, hasColor, color);
        if (startEffect != null)
        {
            CameraController cameraController = CameraController.Instance;
            if (cameraController != null)
            {
                cameraController.Shake(_startShakeAmplitude, _startShakeDuration);
            }
        }

        // 이전 돌진의 남은 입자는 이전 색이므로, 새 색과 섞이지 않게 지운 뒤 다시 켠다
        Stop(_loopParticles, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (hasColor)
        {
            _loopTint.Apply(color);
        }

        Play(_loopParticles);
    }

    private void HandleRushEnded()
    {
        Stop(_loopParticles, ParticleSystemStopBehavior.StopEmitting);
    }

    private bool TryGetEffectColor(out Color color)
    {
        color = Color.white;
        if (_attributeVisual == null || _status == null) return false;

        return _attributeVisual.TryGetEffectColor(_status.CurrentAttribute, out color);
    }

    // 프리팹을 앵커 아래 원점에 만들고 바로 멈춘다 (프리팹의 Play On Awake로 미리 재생되지 않도록)
    private static ParticleSystem[] CreateLoopEffect(GameObject prefab, Transform anchor)
    {
        GameObject instance = Instantiate(prefab, anchor);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        ParticleSystem[] particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        Stop(particles, ParticleSystemStopBehavior.StopEmittingAndClear);
        return particles;
    }

    // 계층 구조와 상관없이 모든 파티클을 직접 재생한다
    private static void Play(ParticleSystem[] particles)
    {
        if (particles == null) return;

        foreach (ParticleSystem particle in particles)
        {
            particle.Play(false);
        }
    }

    private static void Stop(ParticleSystem[] particles, ParticleSystemStopBehavior stopBehavior)
    {
        if (particles == null) return;

        foreach (ParticleSystem particle in particles)
        {
            if (particle != null)
            {
                particle.Stop(false, stopBehavior);
            }
        }
    }
}
