using UnityEngine;

/// <summary>
/// 보스 페이즈 전환 연출(VFX)을 담당한다. 포효 클립(Phase2_Enter)의 Animation Event로 타이밍을 받는다.
/// 클립 이벤트: Function = OnFeedbackEvent, String = PhaseCharge / PhaseRelease (BossAnimationEventRelay가 전달)
/// PhaseCharge: 충전 이펙트(반복 재생)를 켠다.
/// PhaseRelease: 충전 이펙트를 남은 파티클까지 바로 끄고 방출 이펙트를 한 번 재생한다.
/// 포효가 끝나거나 사망으로 끊기면 충전 이펙트를 멈춘다. 이미 재생 중인 방출 이펙트는 끝까지 둔다.
/// 포효 중이 아닐 때 들어온 이벤트(사망 크로스페이드 중 등)는 무시한다.
/// 이펙트는 Awake에서 앵커 아래에 한 번만 만들어 두고 재생·정지만 한다. 비어 있는 슬롯은 건너뛴다.
/// 포효가 시작되면 이펙트 색조를 속성 머티리얼의 Base Color 색조로 맞춘다. 충전은 지금 속성, 방출은 다음 페이즈 속성 (Attribute Visual이 비어 있으면 원본 색).
/// </summary>
public class BossPhaseFeedback : MonoBehaviour
{
    private const string PhaseChargeKey = "PhaseCharge";      // 클립 이벤트의 String 파라미터
    private const string PhaseReleaseKey = "PhaseRelease";

    [Header("References")]
    [SerializeField] private BossPhaseControlModule _phaseControl;
    [Tooltip("자식 모델(Animator)에 붙은 이벤트 전달 컴포넌트. 비어 있으면 보스 계층에서 찾는다")]
    [SerializeField] private BossAnimationEventRelay _eventRelay;

    [Header("Effects")]
    [Tooltip("포효 중 힘을 모으는 이펙트 프리팹 (반복 재생)")]
    [SerializeField] private GameObject _chargeEffectPrefab;
    [Tooltip("모은 힘을 터뜨리는 이펙트 프리팹 (한 번 재생)")]
    [SerializeField] private GameObject _releaseEffectPrefab;
    [Tooltip("이펙트를 붙일 위치. 비어 있으면 이 오브젝트에 붙인다")]
    [SerializeField] private Transform _effectAnchor;

    [Header("Camera")]
    [Tooltip("방출 이펙트 재생 시 카메라 흔들림 세기")]
    [Min(0f)]
    [SerializeField] private float _releaseShakeAmplitude = 0.3f;
    [Tooltip("방출 이펙트 재생 시 카메라 흔들림 지속 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _releaseShakeDuration = 0.5f;

    [Header("Color")]
    [Tooltip("속성별 머티리얼. 포효 시작 시 다음 페이즈 속성 머티리얼의 Base Color 색조로 이펙트 색조를 바꾼다. 비어 있으면 원본 색을 쓴다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;

    private BossStatus _status;     // 충전 이펙트 색에 쓸 지금 속성. BossPhaseControlModule과 같은 오브젝트에서 찾는다
    private ParticleSystem[] _chargeParticles;
    private ParticleSystem[] _releaseParticles;
    private ParticleHueTint _chargeTint;
    private ParticleHueTint _releaseTint;

    private void Awake()
    {
        AcquireReferences();

        Transform anchor = _effectAnchor != null ? _effectAnchor : transform;
        _chargeParticles = CreateEffect(_chargeEffectPrefab, anchor);
        _releaseParticles = CreateEffect(_releaseEffectPrefab, anchor);

        _chargeTint = new ParticleHueTint(_chargeParticles);
        _releaseTint = new ParticleHueTint(_releaseParticles);
    }

    private void OnEnable()
    {
        if (_phaseControl != null)
        {
            _phaseControl.OnPhaseTransitionStarted += HandlePhaseTransitionStarted;
            _phaseControl.OnPhaseTransitionEnded += HandlePhaseTransitionEnded;
        }

        if (_eventRelay != null)
        {
            _eventRelay.FeedbackEventRaised += HandleFeedbackEvent;
        }
    }

    private void OnDisable()
    {
        if (_phaseControl != null)
        {
            _phaseControl.OnPhaseTransitionStarted -= HandlePhaseTransitionStarted;
            _phaseControl.OnPhaseTransitionEnded -= HandlePhaseTransitionEnded;
        }

        if (_eventRelay != null)
        {
            _eventRelay.FeedbackEventRaised -= HandleFeedbackEvent;
        }

        Stop(_chargeParticles, ParticleSystemStopBehavior.StopEmitting);
    }

    private void HandleFeedbackEvent(AnimationEvent animationEvent)
    {
        if (!_phaseControl.IsInPhaseTransition) return;

        switch (animationEvent.stringParameter)
        {
            case PhaseChargeKey:
                Play(_chargeParticles);
                break;
            case PhaseReleaseKey:
                // 충전 이펙트는 이전 속성 색이므로, 남은 파티클까지 바로 지워 새 속성 색과 섞이지 않게 한다
                Stop(_chargeParticles, ParticleSystemStopBehavior.StopEmittingAndClear);
                Play(_releaseParticles);
                ShakeOnRelease();
                break;
        }
    }

    // 속성은 방출 시점(OnPhaseShift)에 바뀌므로, 충전은 지금 속성, 방출은 다음 페이즈 속성의 색조로 미리 맞춘다 (11프레임 충전 전에 정해진다)
    private void ShakeOnRelease()
    {
        if (_releaseParticles == null) return;

        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_releaseShakeAmplitude, _releaseShakeDuration);
        }
    }

    private void HandlePhaseTransitionStarted()
    {
        if (_attributeVisual == null) return;

        if (_attributeVisual.TryGetEffectColor(_status.CurrentAttribute, out Color chargeColor))
        {
            _chargeTint.Apply(chargeColor);
        }

        if (_attributeVisual.TryGetEffectColor(_phaseControl.NextPhaseAttribute, out Color releaseColor))
        {
            _releaseTint.Apply(releaseColor);
        }
    }

    private void HandlePhaseTransitionEnded()
    {
        Stop(_chargeParticles, ParticleSystemStopBehavior.StopEmitting);
    }

    private void AcquireReferences()
    {
        BossController boss = GetComponentInParent<BossController>();

        if (_phaseControl == null)
        {
            _phaseControl = boss != null ? boss.GetComponent<BossPhaseControlModule>() : GetComponentInParent<BossPhaseControlModule>();
        }

        if (_eventRelay == null && boss != null)
        {
            _eventRelay = boss.GetComponentInChildren<BossAnimationEventRelay>(true);
        }

        _status = _phaseControl != null ? _phaseControl.GetComponent<BossStatus>() : null;

        if (_phaseControl == null || _eventRelay == null || _status == null)
        {
            Debug.LogError($"[{nameof(BossPhaseFeedback)}] BossPhaseControlModule, BossAnimationEventRelay, BossStatus 중 찾을 수 없는 것이 있습니다. 페이즈 전환 연출이 재생되지 않습니다.", this);
            enabled = false;
        }
    }

    // 프리팹을 앵커 아래에 만들고 바로 멈춘다 (프리팹의 Play On Awake로 미리 재생되지 않도록)
    private static ParticleSystem[] CreateEffect(GameObject prefab, Transform anchor)
    {
        if (prefab == null) return null;

        GameObject instance = Instantiate(prefab, anchor);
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
