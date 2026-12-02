// 제자리에서 대기하는 State
// 페이즈 전환이 예약되어 있으면 무엇보다 먼저 PhaseTransition으로 전환한다 (대상이 없어도 전환한다).
// "사거리 안"은 예약 패턴의 Max Range 안이거나 최소 거리(ChasingRange) 안이라는 뜻이다 (BossController.ShouldStopChasing).
// 대상이 사거리 안에 있을 때:
//   정면 기준 TurnAngleThreshold 밖으로 벗어나면 Turn으로 전환한다 (패턴보다 먼저 확인해, 등 뒤 대상에게 엉뚱한 방향으로 공격하지 않게 한다).
//   각도 안에 있는 동안은 회전하지 않는다. 대상이 각도 밖으로 벗어날 때만 Turn이 대상 속도로 보정한 예상 위치를 향해 돈다.
//   그 외에 예약 패턴을 쓸 수 있으면(대기 시간 끝) Attack으로 전환한다 (공격 중 조준은 각 패턴이 담당).
// 대상이 사거리 밖에 있으면 Chase로 전환한다 (이동 중 회전은 NavMeshAgent가 담당).
public class BossIdleState : BossStateBase
{
    public BossIdleState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        boss.Movement.Stop();
    }

    public override void Update()
    {
        if (TryStartPhaseTransition()) return;
        if (boss.Target == null) return;

        // 멈춤 판정이 예약 패턴의 사거리를 쓰므로 예약을 먼저 갱신한다
        boss.Combat.UpdatePlan();
        bool shouldStop = boss.ShouldStopChasing();

        if (shouldStop && TryStartTurn()) return;
        if (TryStartPattern()) return;

        if (!shouldStop)
        {
            machine.ChangeState(machine.ChaseState);
        }
    }
}
