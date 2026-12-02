using System;
using UnityEngine;
using UnityEngine.AI;

public class BossMovementModule : MonoBehaviour
{
    private enum MovementMode
    {
        Idle,
        MovingToPosition,
        Chasing
    }

    private const float NavMeshSampleRadius = 2f;       // 입력 좌표를 NavMesh 표면으로 보정할 때 탐색하는 반경 (굴곡 지형 / 공중 좌표 대응)

    private const float ChaseRepathInterval = 0.2f;     // 추적 중 경로 재계산 주기 (초)

    private const float RotationArrivedAngle = 0.5f;    // 이 각도(도) 미만으로 남으면 회전 완료로 본다


    [Header("Components")]
    [SerializeField] private NavMeshAgent _agent;

    private BossStatus _status;     // BossController가 Initialize()로 주입
    private MovementMode _mode = MovementMode.Idle;
    private Transform _chaseTarget;
    private Func<Vector3> _chaseTargetVelocity;     // MEMO: 의존성을 줄이기 위해 BossChaseState에서 bossController.TargetVelocity 프로퍼티 람다 캡쳐식을 넘기는 중
    private float _repathTimer;

    #region Properties
    public bool HasArrived { get; private set; }

    /// <summary>
    /// 추적 중 마지막으로 지정한 목적지. 대상의 예상 위치이며 NavMesh 표면 보정 전 값이다 (디버그 표시용)
    /// </summary>
    public Vector3 ChaseDestination { get; private set; }
    public bool IsChasing => _mode == MovementMode.Chasing;
    public bool IsMoving => _mode != MovementMode.Idle && !_agent.isStopped;

    /// <summary>
    /// NavMeshAgent의 실제 이동 속도(m/s). 경로 계산 중이거나 감속 중인 순간도 반영한다.
    /// </summary>
    public float CurrentSpeed => _agent.velocity.magnitude;
    #endregion

    /// <summary>
    /// BossController가 Awake에서 호출한다. 이 모듈의 Awake보다 먼저 불릴 수 있으므로
    /// 자기 컴포넌트 획득도 여기서 수행한다.
    /// </summary>
    /// <returns>필수 참조가 없으면 false</returns>
    public bool Initialize(BossStatus status)
    {
        _status = status;
        InitializeComponents();

        if (_status == null || _agent == null)
        {
            Debug.LogError($"[{nameof(BossMovementModule)}] BossStatus 또는 NavMeshAgent가 할당되지 않았습니다.", this);
            enabled = false;
            return false;
        }

        SyncMoveSpeed();
        return true;
    }

    private void Update()
    {
        // Controller 없이 배치되어 초기화되지 않은 경우
        if (_status == null) return;

        SyncMoveSpeed();

        switch (_mode)
        {
            case MovementMode.MovingToPosition:
                TickMoveToPosition();
                break;
            case MovementMode.Chasing:
                TickChase();
                break;
        }
    }

    // 추적 중 목적지(대상의 예상 위치)와 대상의 현재 위치를 함께 그린다
    private void OnDrawGizmosSelected()
    {
        if (!IsChasing || _chaseTarget == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(ChaseDestination, 0.4f);
        Gizmos.DrawLine(transform.position, ChaseDestination);
        Gizmos.DrawLine(_chaseTarget.position, ChaseDestination);
    }

    private void OnDisable()
    {
        if (_agent != null)
        {
            Stop();
        }
    }

    /// <summary>
    /// 지정한 좌표로 이동한다. 좌표는 NavMesh 표면 높이로 보정된다.
    /// </summary>
    /// <returns>이동 가능한 좌표가 아니면 false</returns>
    public bool MoveTo(Vector3 destination)
    {
        ResetMovementState();

        if (!TrySetDestinationOnNavMesh(destination))
        {
            _mode = MovementMode.Idle;
            return false;
        }

        _mode = MovementMode.MovingToPosition;
        return true;
    }

    /// <summary>
    /// 대상을 계속 추적한다. 언제 멈출지는 호출하는 쪽(FSM)이 판단한다.
    /// </summary>
    /// <param name="targetVelocity">대상의 속도를 읽는 방법. 대상의 예상 위치(현재 위치 + 속도 × 예측 시간)를 목적지로 잡는다.</param>
    public void Chase(Transform target, Func<Vector3> targetVelocity = null)
    {
        ResetMovementState();

        if (target == null)
        {
            _mode = MovementMode.Idle;
            return;
        }

        _chaseTarget = target;
        _chaseTargetVelocity = targetVelocity;
        _mode = MovementMode.Chasing;
    }

    /// <summary>
    /// 이동/추적을 중단하고 Idle 상태로 돌아간다.
    /// </summary>
    public void Stop()
    {
        ResetMovementState();
        _mode = MovementMode.Idle;

        if (_agent.isOnNavMesh)
        {
            _agent.ResetPath();
        }
    }

    /// <summary>
    /// 경로 없이 delta만큼 바로 이동한다 (돌진 등). NavMesh 경계를 넘지 않으므로 막히면 실제 이동량이 줄어든다.
    /// 경로 추적과 섞이지 않도록 먼저 Stop()으로 경로를 비운 뒤 매 프레임 호출한다.
    /// </summary>
    public void MoveByDelta(Vector3 delta)
    {
        if (!_agent.isOnNavMesh) return;

        _agent.Move(delta);
    }

    /// <summary>
    /// Stop()에 더해 남은 관성(감속 중 미끄러짐)까지 없애 그 자리에 바로 멈춘다.
    /// </summary>
    public void StopImmediately()
    {
        Stop();

        if (_agent.isOnNavMesh)
        {
            _agent.velocity = Vector3.zero;
        }
    }

    private void TickMoveToPosition()
    {
        if (_agent.pathPending) return;

        if (_agent.remainingDistance <= _agent.stoppingDistance)
        {
            HasArrived = true;
            _mode = MovementMode.Idle;
        }
    }

    private void TickChase()
    {
        if (_chaseTarget == null)
        {
            Stop();
            return;
        }

        _repathTimer -= Time.deltaTime;
        if (_repathTimer <= 0f)
        {
            _repathTimer = ChaseRepathInterval;

            Vector3 targetPosition = _chaseTarget.position;
            ChaseDestination = PredictChaseDestination(targetPosition);

            // 예상 위치가 NavMesh 밖(벽 너머, 맵 밖 등)이면 대상의 현재 위치로 쫓는다
            if (!TrySetDestinationOnNavMesh(ChaseDestination))
            {
                ChaseDestination = targetPosition;
                TrySetDestinationOnNavMesh(targetPosition);
            }
        }
    }

    // 대상 위치 + 대상 속도 × 예측 시간. 예측 시간은 보스가 지금 거리를 걸어가는 데 걸리는 시간이며 상한이 있다.
    // 추적 사거리에 가까워질수록 예측을 줄인다 (가까이서 대상이 방향을 바꾸면 엉뚱한 곳을 지나쳐 가지 않도록).
    private Vector3 PredictChaseDestination(Vector3 targetPosition)
    {
        if (_chaseTargetVelocity == null) return targetPosition;

        float maxPredictionTime = _status.ChaseMaxPredictionTime;
        float moveSpeed = _status.CurrentMoveSpeed;
        if (maxPredictionTime <= 0f || moveSpeed <= 0f) return targetPosition;

        Vector3 offset = targetPosition - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        float predictionWeight = Mathf.InverseLerp(_status.ChasingRange, _status.ChaseFullPredictionDistance, distance);
        float predictionTime = Mathf.Min(distance / moveSpeed, maxPredictionTime) * predictionWeight;

        Vector3 velocity = _chaseTargetVelocity();
        velocity.y = 0f;
        return targetPosition + velocity * predictionTime;
    }

    private bool TrySetDestinationOnNavMesh(Vector3 position)
    {
        if (!_agent.isOnNavMesh) return false;
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, NavMeshSampleRadius, NavMesh.AllAreas))
        {
            return false;
        }

        return _agent.SetDestination(hit.position);
    }

    /// <summary>
    /// 지형 굴곡이나 대상의 점프로 인한 Y 차이를 무시하고 XZ 평면 거리로 판정한다.
    /// </summary>
    public bool IsWithinHorizontalRange(Vector3 targetPosition, float range)
    {
        Vector3 offset = targetPosition - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range;
    }

    /// <summary>
    /// XZ 평면 기준으로 대상 방향을 향해 Agent의 angularSpeed(도/초)로 회전한다.
    /// 정지한 NavMeshAgent는 스스로 회전하지 않으므로 매 프레임 호출해야 한다.
    /// </summary>
    public void RotateTowards(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _agent.angularSpeed * Time.deltaTime);
    }

    /// <summary>
    /// XZ 평면 기준으로 정면에서 대상 방향까지의 부호 있는 각도(도)를 반환한다. 양수는 오른쪽, 음수는 왼쪽.
    /// 대상이 거의 같은 위치에 있으면 0.
    /// </summary>
    public float GetSignedAngleTo(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return 0f;

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        return Vector3.SignedAngle(forward, direction, Vector3.up);
    }

    /// <summary>
    /// targetRotation을 향해 degreesPerSecond(도/초)로 회전한다. 매 프레임 호출해야 한다.
    /// </summary>
    /// <returns>목표 방향에 도달했으면 true</returns>
    public bool RotateTowardsRotation(Quaternion targetRotation, float degreesPerSecond)
    {
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, degreesPerSecond * Time.deltaTime);
        return Quaternion.Angle(transform.rotation, targetRotation) < RotationArrivedAngle;
    }

    private void ResetMovementState()
    {
        HasArrived = false;
        _chaseTarget = null;
        _chaseTargetVelocity = null;
        _repathTimer = 0f;

        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = false;
        }
    }

    // BossStatus의 현재 이동속도를 NavMeshAgent에 반영 (버프/디버프 등 런타임 변경 대응)
    private void SyncMoveSpeed()
    {
        if (!Mathf.Approximately(_agent.speed, _status.CurrentMoveSpeed))
        {
            _agent.speed = _status.CurrentMoveSpeed;
        }
    }

    private void InitializeComponents()
    {
        if (_agent == null)
        {
            _agent = GetComponent<NavMeshAgent>();
        }
    }
}
