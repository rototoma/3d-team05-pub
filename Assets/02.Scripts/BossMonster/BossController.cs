using UnityEngine;

/// <summary>
/// 보스의 판단 주체. 모듈(Status, Movement 등)을 초기화하고 FSM을 구동한다.
/// 대상과 대상 속도는 TargetTracker가 관리하고, 이 클래스는 Target / TargetVelocity / SetTarget / ShouldStopChasing으로 전달만 한다.
/// </summary>
public class BossController : MonoBehaviour
{
    private const float GizmoFanRadius = 6f;                // 기즈모용 Turning 진입 각도를 그릴 길이

    [Header("Selected Target")]
    [Tooltip("추적 대상. 실행 중에는 TargetTracker가 대상을 관리한다.")]
    [SerializeField] private Transform _target;

    [Header("Modules")]
    [SerializeField] private BossStatus _status;
    [SerializeField] private BossPhaseControlModule _phaseControl;
    [SerializeField] private BossMovementModule _movement;
    [SerializeField] private BossCombatModule _combat;
    [SerializeField] private BossAnimationModule _animation;

    [Header("Components")]
    [SerializeField] private Animator _animator;    // 자식 모델에 있음

    private TargetTracker _targetTracker;

    #region Properties
    public Transform Target => _targetTracker != null ? _targetTracker.Target : _target;
    public BossStatus Status => _status;
    public BossPhaseControlModule PhaseControl => _phaseControl;
    public BossMovementModule Movement => _movement;
    public BossCombatModule Combat => _combat;
    public BossAnimationModule Animation => _animation;
    public Animator Animator => _animator;

    /// <summary>
    /// 대상의 수평(XZ) 이동 속도 (TargetTracker가 샘플링)
    /// </summary>
    public Vector3 TargetVelocity => _targetTracker != null ? _targetTracker.TargetHorizontalVelocity : Vector3.zero;
    #endregion

    #region State Machine
    private BossStateMachine _stateMachine;
    public BossStateBase State => _stateMachine?.Current;
    #endregion

    private void Awake()
    {
        AcquireModules();

        if (_status == null || _phaseControl == null || _movement == null || _combat == null || _animation == null || _animator == null)
        {
            Debug.LogError($"[{nameof(BossController)}] BossStatus, BossPhaseControlModule, BossMovementModule, BossCombatModule, BossAnimationModule, Animator 중 할당되지 않은 것이 있습니다.", this);
            enabled = false;
            return;
        }

        if (!InitializeModules())
        {
            enabled = false;
            return;
        }

        _targetTracker = new TargetTracker(transform, _target);

        // 모듈 초기화가 끝난 뒤에 생성해야 State들이 준비된 모듈을 사용할 수 있다
        _stateMachine = new BossStateMachine(this);

        _status.OnDied += HandleDied;
        _status.Groggy.OnGroggyGaugeFull += HandleGroggyGaugeFull;
        _phaseControl.OnPhaseChanged += HandlePhaseChanged;

        _animation.SetActionSpeedMultiplier(_status.ActionSpeedMultiplier);
    }

    private void Start()
    {
        // 씬에 함께 배치된 경우 BossManager의 Awake가 끝난 뒤 등록되도록 Start에서 한다
        if (BossManager.HasInstance)
        {
            BossManager.Instance.RegisterBoss(this);
        }

        _stateMachine.ChangeState(_stateMachine.IdleState);
    }

    private void OnDestroy()
    {
        if (_status != null)
        {
            _status.OnDied -= HandleDied;

            if (_status.Groggy != null)
            {
                _status.Groggy.OnGroggyGaugeFull -= HandleGroggyGaugeFull;
            }
        }

        if (_phaseControl != null)
        {
            _phaseControl.OnPhaseChanged -= HandlePhaseChanged;
        }

        if (BossManager.HasInstance)
        {
            BossManager.Instance.UnregisterBoss(this);
        }
    }

    // 현재 State의 Exit()가 실행 중이던 로직(패턴·회전)을 정리하는 용도.
    // MEMO : 사망, 피격같은건 이런 이벤트 방식으로, 공격패턴에선 VFX Controller 같은걸 직접 출력 & SO에서 사용할 VFX 연결
    private void HandleDied()
    {
        _stateMachine.ChangeState(_stateMachine.DeadState);
    }

    private void HandleGroggyGaugeFull()
    {
        _stateMachine.ChangeState(_stateMachine.GroggyState);
    }

    // 패턴 애니메이션 재생 속도를 새 페이즈의 행동 속도 배율에 맞춘다
    private void HandlePhaseChanged(int phase)
    {
        _animation.SetActionSpeedMultiplier(_status.ActionSpeedMultiplier);
    }

    private void Update()
    {
        if (_status.IsDead) return; //TODO : 만약 DeadState에서도 계속 해줘야할 로직이 있다면(시체제거 및 Desolve 등)이 있다면 이 부분 제거. 해당 로직은 DeadState에서 해야함

        if (_target != _targetTracker.Target) // 인스펙터에서 대상을 바꾼 경우 반영한다 (디버그용)
        {
            _targetTracker.ChangeTarget(_target);
        }

        _targetTracker.SampleVelocity(Time.deltaTime);
        _stateMachine.Update();

        _animation.UpdateLocomotion(_movement.CurrentSpeed);
    }

    public void SetTarget(Transform target)
    {
        _target = target;
        _targetTracker?.ChangeTarget(target);
    }

    /// <summary>
    /// 추적을 멈출 거리인지 판정한다. 대상이 예약 패턴의 사거리 안이거나, 최소 거리(ChasingRange) 안이면 멈춘다.
    /// 예약 패턴이 없으면(모두 쿨타임 등) 최소 거리까지 다가간다.
    /// </summary>
    public bool ShouldStopChasing()
    {
        if (_targetTracker == null || Target == null) return false;
        if (_targetTracker.IsTargetWithinHorizontalRange(_status.ChasingRange)) return true;

        Vector3 offset = Target.position - transform.position;
        offset.y = 0f;
        return _combat.IsPlannedPatternInRange(offset.magnitude);
    }

    private bool InitializeModules()
    {
        if (!_status.Initialize()) return false;
        if (!_phaseControl.Initialize(_status)) return false;   // 페이즈 수를 BossStatus에서 읽으므로 Status 다음에 둠.
        if (!_movement.Initialize(_status)) return false;
        if (!_animation.Initialize(_animator)) return false;

        if (!_combat.Initialize(this)) return false;         // 패턴 초기화가 Animator, Status, Movement를 사용하므로 마지막에 둠.

        return true;
    }

    private void AcquireModules()
    {
        if (_status == null)
        {
            _status = GetComponent<BossStatus>();
        }

        if (_phaseControl == null)
        {
            _phaseControl = GetComponent<BossPhaseControlModule>();
        }

        if (_movement == null)
        {
            _movement = GetComponent<BossMovementModule>();
        }

        if (_animation == null)
        {
            _animation = GetComponent<BossAnimationModule>();
        }

        if (_combat == null)
        {
            _combat = GetComponent<BossCombatModule>();
        }

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }
    }

    // Turning 진입 각도(부채꼴)와 회전 중 목표로 삼은 대상의 예상 위치를 그린다. 초기화가 끝난 플레이 중에만 그린다.
    private void OnDrawGizmosSelected()
    {
        if (_stateMachine == null) return;

        Vector3 origin = transform.position;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float threshold = _status.TurnAngleThreshold;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-threshold, Vector3.up) * forward * GizmoFanRadius);
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(threshold, Vector3.up) * forward * GizmoFanRadius);

        if (State == _stateMachine.TurnState)
        {
            Vector3 predicted = _stateMachine.TurnState.PredictedPoint;
            Gizmos.color = _stateMachine.TurnState.IsTurnAround ? Color.red : Color.magenta;
            Gizmos.DrawWireSphere(predicted, 0.5f);
            Gizmos.DrawLine(origin, predicted);
        }
    }
}
