// 사망 State
// 진입 시 이동을 즉시 멈추고 사망 모션을 재생한다.
// 이전 State의 Exit()가 실행 중이던 동작을 정리한다 (Attack: 패턴 Cancel, Turn: 회전 애니메이션 정리).
// 진입한 뒤에는 어떤 State로도 전환되지 않는다.
public class BossDeadState : BossStateBase
{
    public BossDeadState(BossController boss, BossStateMachine machine) : base(boss, machine)
    {
    }

    public override void Enter()
    {
        boss.Movement.StopImmediately();
        boss.Animation.PlayDeath();
    }

    public override bool CanTransitionTo(BossStateBase nextState)
    {
        return false;
    }
}
