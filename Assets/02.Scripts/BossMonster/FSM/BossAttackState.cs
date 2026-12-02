using UnityEngine;

// 공격 패턴 하나를 실행하는 State
// 패턴마다 State를 두지 않고, 진입 전에 SetPattern()으로 실행할 패턴을 넘겨받는다.
// 패턴이 끝나거나(정상 종료·타임아웃) 취소되면 Idle로 돌아간다.
public class BossAttackState : BossStateBase
{
    private BossPatternBase _pattern;

    public BossPatternBase Pattern => _pattern;

    public BossAttackState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public void SetPattern(BossPatternBase pattern)
    {
        _pattern = pattern;
    }

    public override void Enter()
    {
        if (_pattern == null)
        {
            Debug.LogError($"[{nameof(BossAttackState)}] 실행할 패턴 없이 진입했습니다.", boss);
            machine.ChangeState(machine.IdleState);
            return;
        }

        boss.Combat.NotifyPatternStarted(_pattern);
        _pattern.Begin();
    }

    public override void Update()
    {
        _pattern.Tick();

        if (!_pattern.IsRunning)
        {
            machine.ChangeState(machine.IdleState);
        }
    }

    public override void Exit()
    {
        if (_pattern == null) return;

        // Groggy / Dead 등이 끼어든 경우
        if (_pattern.IsRunning)
        {
            _pattern.Cancel();
        }

        boss.Combat.NotifyPatternEnded();
        _pattern = null;
    }

    // 패턴 실행 중에는 Idle / Chase로 빠지지 않는다 (그로기·사망 같은 State는 끼어들 수 있다)
    public override bool CanTransitionTo(BossStateBase nextState)
    {
        if (_pattern == null || !_pattern.IsRunning) return true;

        return nextState != machine.IdleState && nextState != machine.ChaseState;
    }
}
