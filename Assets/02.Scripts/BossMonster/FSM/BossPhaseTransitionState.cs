using UnityEngine;

// 페이즈 전환 포효 State
// 체력이 전환 비율 아래로 내려가면 BossPhaseControlModule이 전환을 예약하고, 하던 패턴·그로기가 끝난 뒤 Idle·Chase가 이 State로 전환한다.
// 진입 시 이동을 즉시 멈추고 포효 모션을 PhaseTransitionDuration초 동안 재생한다. 포효 중에는 공격하지 않는다.
// 포효가 끝나면 다음 페이즈로 넘어가고 그로기 게이지·빛 스택을 초기화한 뒤 Idle로 돌아간다.
// 포효 중에도 피해는 받지만, 사망 외의 State로 전환되지 않는다 (그로기에도 빠지지 않는다).
// 포효 중에는 빛 스택이 쌓이거나 빛 폭발로 소모되지 않고, 그로기 게이지도 쌓이지 않는다 (BossPhaseControlModule이 잠근다).
// 포효 시간은 행동 속도 배율을 적용하지 않는 게임 시간 기준이다.
public class BossPhaseTransitionState : BossStateBase
{
    private float _endTime;
    private bool _isActive;

    public BossPhaseTransitionState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        _isActive = true;

        boss.Movement.StopImmediately();
        boss.Combat.ClearPlan(); // 다음 페이즈의 상황으로 다시 고르도록 예약을 비운다
        boss.Animation.PlayPhaseTransition();

        _endTime = Time.time + boss.Animation.PhaseTransitionDuration;

        boss.PhaseControl.BeginPhaseTransition();
    }

    public override void Update()
    {
        if (Time.time < _endTime) return;

        boss.PhaseControl.EnterNextPhase();
        boss.PhaseControl.ResetPhaseTransitionProgress(); // 주석 처리하면 전환 시 그로기 게이지·빛 스택이 다음 페이즈로 이어진다

        _isActive = false;

        // 초기화를 끈 경우, 남은 게이지가 다음 페이즈 기준값 이상이면 바로 그로기로 이어간다 (포효 중에는 게이지가 쌓이지 않는다)
        machine.ChangeState(boss.Status.Groggy.IsGroggyGaugeFull ? machine.GroggyState : machine.IdleState);
    }

    // 사망으로 끊긴 경우에는 다음 페이즈로 넘어가지 않는다. 종료 알림은 정상 종료·사망 모두 보낸다
    public override void Exit()
    {
        _isActive = false;
        boss.PhaseControl.EndPhaseTransition();
    }

    public override bool CanTransitionTo(BossStateBase nextState)
    {
        if (!_isActive) return true;

        return nextState == machine.DeadState;
    }
}
