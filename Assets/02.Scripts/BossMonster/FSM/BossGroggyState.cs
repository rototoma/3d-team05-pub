using UnityEngine;

// 그로기 State
// 그로기 게이지가 기준값에 도달하면 BossController가 전환한다. 패턴·회전 중에도 끼어든다 (이전 State의 Exit()가 정리).
// Down       : 진입 시 이동을 즉시 멈추고 GroggyStart → Groggy 루프를 GroggyDuration초 동안 유지한다.
// Recovering : GroggyEnd를 재생하고, 클립이 끝나면 Idle로 돌아간다.
// 진행 중에는 사망 외의 State로 전환되지 않는다. 사망으로 끊겨도 Exit()에서 그로기를 정리한다.
public class BossGroggyState : BossStateBase
{
    private enum Phase
    {
        Down,
        Recovering,
    }

    private Phase _phase;
    private float _phaseEndTime;
    private bool _isActive;

    public BossGroggyState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        _isActive = true;

        boss.Movement.StopImmediately();
        boss.Status.Groggy.BeginGroggy();
        boss.Animation.PlayGroggyStart();

        StartPhase(Phase.Down, boss.Status.Groggy.GroggyDuration);
    }

    public override void Update()
    {
        if (Time.time < _phaseEndTime) return;

        if (_phase == Phase.Down)
        {
            boss.Animation.PlayGroggyEnd();
            StartPhase(Phase.Recovering, boss.Animation.GroggyEndDuration);
            return;
        }

        _isActive = false;
        machine.ChangeState(machine.IdleState);
    }

    public override void Exit()
    {
        // 사망으로 Down 도중에 끊긴 경우에도 Groggy Bool이 남지 않게 한다 (PlayDeath도 정리하지만 의존하지 않는다)
        if (_phase == Phase.Down)
        {
            boss.Animation.PlayGroggyEnd();
        }

        _isActive = false;
        boss.Status.Groggy.EndGroggy();
    }

    public override bool CanTransitionTo(BossStateBase nextState)
    {
        if (!_isActive) return true;

        return nextState == machine.DeadState;
    }

    private void StartPhase(Phase phase, float duration)
    {
        _phase = phase;
        _phaseEndTime = Time.time + duration;
    }
}
