using UnityEngine;

// 대상을 추적하는 State
// 페이즈 전환이 예약되어 있으면 무엇보다 먼저 PhaseTransition으로 전환한다 (추적은 중립 행동이라 끝나기를 기다리지 않는다).
// 대상이 정면 기준 TurnAngleThreshold 밖으로 벗어나면 걸음을 멈추고 Turn으로 전환한다 (제자리 회전 애니메이션으로 방향을 튼 뒤 Idle을 거쳐 다시 추적).
// 그 외에 예약 패턴을 쓸 수 있으면 Attack으로 전환하고, 대상이 사라지거나 예약 패턴 사거리(또는 최소 거리 ChasingRange) 안에 들어오면 Idle로 전환한다
// 목적지는 대상 속도로 보정한 예상 위치다 (BossMovementModule이 계산).
public class BossChaseState : BossStateBase
{
    private Transform _chasingTarget; // Movement에 추적을 지시한 대상 (추적 중 Target이 바뀌면 다시 지시하기 위함)

    public BossChaseState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        StartChase();
    }

    public override void Update()
    {
        if (TryStartPhaseTransition()) return;

        if (boss.Target == null)
        {
            machine.ChangeState(machine.IdleState);
            return;
        }

        if (TryStartTurn()) return;
        if (TryStartPattern()) return;

        if (boss.Target == null || boss.ShouldStopChasing())
        {
            machine.ChangeState(machine.IdleState);
            return;
        }

        if (boss.Target != _chasingTarget)
        {
            StartChase();
        }
    }

    public override void Exit()
    {
        boss.Movement.Stop();
        _chasingTarget = null;
    }

    private void StartChase()
    {
        _chasingTarget = boss.Target;
        boss.Movement.Chase(_chasingTarget, () => boss.TargetVelocity);    // 대상의 예상 위치로 쫓도록 프로퍼티를 넘긴다 (BossController가 위치 변화량으로 샘플링한 값)
    }
}
