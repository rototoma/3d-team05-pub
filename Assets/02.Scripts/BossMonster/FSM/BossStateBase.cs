using UnityEngine;

// 모든 보스 State의 부모 클래스 (MonoBehaviour 아님)
// BossStateMachine이 현재 State의 Enter / Update / Exit를 호출해 줌
//
// State는 "지금 무엇을 하고 있는가"(Idle, Chase, 패턴 공격, 그로기, 사망 등)만 표현한다.
// 페이즈(공격속도 증가, 패턴 구성 변경 등)는 State가 아니라 페이즈별 BossBasicStatusSO로 다루며,
// 각 State는 BossStatus 등에서 값을 읽어 현재 페이즈에 맞게 동작한다.
// 페이즈 사이의 전환 포효만 BossPhaseTransitionState로 둔다.
//
// boss    : 동작에 필요한 것(Target, Movement, Status 등)을 읽는 곳
// machine : 다른 State로 전환할 때 사용하는 곳
public abstract class BossStateBase
{
    protected BossController boss;
    protected BossStateMachine machine;

    protected BossStateBase(BossController boss, BossStateMachine machine)
    {
        this.boss = boss;
        this.machine = machine;
    }

    public virtual void Enter()
    {
    }

    public virtual void Update()
    {
    }

    public virtual void Exit()
    {
    }

    // 이 State에서 nextState로 넘어갈 수 있는지 판단한다.
    // 끼어들기를 막아야 하는 State(사망, 그로기, 페이즈 전환 연출 등)에서 재정의한다.
    public virtual bool CanTransitionTo(BossStateBase nextState)
    {
        return true;
    }

    // 페이즈 전환이 예약되어 있으면 PhaseTransitionState로 전환한다. 전환했으면 true.
    // 패턴·그로기 도중에는 호출되지 않으므로(Idle·Chase에서만 호출), 하던 행동이 끝난 뒤에 전환된다.
    protected bool TryStartPhaseTransition()
    {
        if (!boss.PhaseControl.IsPhaseTransitionPending) return false;

        return machine.ChangeState(machine.PhaseTransitionState);
    }

    // 다음 패턴 예약을 갱신하고, 예약 패턴을 지금 쓸 수 있으면(대기 시간 끝, 사거리 안) AttackState로 전환한다. 전환했으면 true.
    protected bool TryStartPattern()
    {
        boss.Combat.UpdatePlan();
        if (!boss.Combat.TryTakePlannedPattern(out BossPatternBase pattern)) return false;

        machine.AttackState.SetPattern(pattern);
        return machine.ChangeState(machine.AttackState);
    }

    // 대상이 정면 기준 TurnAngleThreshold 밖에 있으면 TurnState로 전환한다. 전환했으면 true.
    // 진입 판정은 대상의 현재 위치로 한다 (예상 위치는 TurnState 진입 후 회전 목표에만 쓴다).
    protected bool TryStartTurn()
    {
        if (boss.Target == null) return false;

        float angle = boss.Movement.GetSignedAngleTo(boss.Target.position);
        if (Mathf.Abs(angle) < boss.Status.TurnAngleThreshold) return false;

        return machine.ChangeState(machine.TurnState);
    }
}
