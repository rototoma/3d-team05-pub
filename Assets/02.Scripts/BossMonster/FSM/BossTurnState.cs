using UnityEngine;

// 제자리에서 대상의 예상 위치를 향해 회전하는 State
// 진입 시 "대상 위치 + 대상 속도 × 예측 시간"으로 예상 위치를 한 번 계산해 목표 방향을 고정하고, 그 방향까지 돈다.
// Idle과 Chase 양쪽에서 진입한다.
public class BossTurnState : BossStateBase
{
    private const int PredictionIterations = 2;     // 예측 시간 ↔ 회전 각도 근사 반복 횟수

    private Quaternion _targetRotation;
    private float _turnSpeed;
    private float _startDelay;
    private float _rotateStartTime;
    private bool _isTurning;

    #region Properties
    /// <summary>
    /// 진입 시 고정한 회전량(도). 양수는 오른쪽, 음수는 왼쪽. 회전 애니메이션 선택에 사용한다.
    /// </summary>
    public float TurnAngle { get; private set; }

    /// <summary>
    /// 이번 회전이 빠른 뒤돌기(TurnAround)인지. 진입 시 대상의 현재·예상 각도로 정한다. 뒤돌기 애니메이션 선택에 사용한다.
    /// </summary>
    public bool IsTurnAround { get; private set; }

    /// <summary>
    /// 진입 시 계산한 대상의 예상 위치 (디버그 표시용)
    /// </summary>
    public Vector3 PredictedPoint { get; private set; }

    private bool HasRotationStarted => Time.time >= _rotateStartTime;
    #endregion

    public BossTurnState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        boss.Movement.Stop();

        ScheduleRotationStart();

        float currentAngle = GetAbsoluteAngleTo(boss.Target.position);
        ChooseTurnMode(currentAngle);

        PredictedPoint = PredictTargetPoint(currentAngle, _turnSpeed);
        LockTargetRotation(PredictedPoint);

        _isTurning = true;
        boss.Animation.PlayTurn(TurnAngle, IsTurnAround, GetExpectedTurnDuration());
    }

    public override void Update()
    {
        if (!HasRotationStarted) return;

        bool hasArrived = boss.Movement.RotateTowardsRotation(_targetRotation, _turnSpeed);
        if (hasArrived)
        {
            FinishTurn();
        }
    }

    public override void Exit()
    {
        _isTurning = false;
        boss.Animation.StopTurn();
    }

    public override bool CanTransitionTo(BossStateBase nextState)
    {
        if (!_isTurning) return true;

        return nextState != machine.IdleState
            && nextState != machine.ChaseState
            && nextState != machine.AttackState;
    }

    // 회전 애니메이션 블렌드 시간만큼 코드 회전을 늦춘다
    private void ScheduleRotationStart()
    {
        _startDelay = boss.Animation.TurnStartDelay;
        _rotateStartTime = Time.time + _startDelay;
    }

    private void ChooseTurnMode(float currentAngle)
    {
        IsTurnAround = ShouldTurnAround(currentAngle);
        _turnSpeed = IsTurnAround ? boss.Status.TurnAroundSpeed : boss.Status.TurnSpeed;
    }


    private bool ShouldTurnAround(float currentAngle)
    {
        float threshold = boss.Status.TurnAroundAngleThreshold;
        if (currentAngle >= threshold) return true;

        Vector3 predictedWithNormalTurn = PredictTargetPoint(currentAngle, boss.Status.TurnSpeed);
        return GetAbsoluteAngleTo(predictedWithNormalTurn) >= threshold;
    }

    private void LockTargetRotation(Vector3 lookPoint)
    {
        TurnAngle = boss.Movement.GetSignedAngleTo(lookPoint);
        _targetRotation = Quaternion.AngleAxis(TurnAngle, Vector3.up) * boss.transform.rotation;
    }

    private void FinishTurn()
    {
        _isTurning = false;
        machine.ChangeState(machine.IdleState);
    }

    // 회전 State가 끝날 때까지 걸릴 예상 시간 (애니메이션 재생 속도 계산용)
    private float GetExpectedTurnDuration()
    {
        return _startDelay + Mathf.Abs(TurnAngle) / _turnSpeed;
    }

    #region Prediction
    // 대상 위치 + 대상 속도 × 예측 시간. 예측 시간(회전 시간)이 회전 각도에 의존하므로 고정 횟수만 반복해 근사한다.
    private Vector3 PredictTargetPoint(float currentAngle, float turnSpeed)
    {
        Vector3 targetPosition = boss.Target.position;
        Vector3 targetVelocity = boss.TargetVelocity;

        Vector3 predicted = targetPosition;
        float angle = currentAngle;

        for (int i = 0; i < PredictionIterations; i++)
        {
            predicted = targetPosition + targetVelocity * GetPredictionTime(angle, turnSpeed);
            angle = GetAbsoluteAngleTo(predicted);
        }

        return predicted;
    }

    // angle만큼 도는 데 걸리는 시간 (시작 지연 포함, 상한 있음)
    private float GetPredictionTime(float angle, float turnSpeed)
    {
        return Mathf.Min(_startDelay + angle / turnSpeed, boss.Status.MaxTurnPredictionTime);
    }

    private float GetAbsoluteAngleTo(Vector3 point)
    {
        return Mathf.Abs(boss.Movement.GetSignedAngleTo(point));
    }
    #endregion
}
