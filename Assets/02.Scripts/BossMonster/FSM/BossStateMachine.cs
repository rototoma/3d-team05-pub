// 보스 State의 생성·보관, 전환, 갱신을 담당한다 (MonoBehaviour 아님)
// 전환 가능 여부는 현재 State의 CanTransitionTo()가 판단한다 (예: 사망 중에는 어떤 전환도 불가).
//
// State는 동작만 가진다. 생성자로는 boss와 machine만 받고,
// 지속시간·배율·패턴 목록 같은 데이터는 State가 필요할 때 boss(Status, 모듈)를 통해 읽는다.
// 패턴 공격은 패턴마다 State를 두지 않고, 하나의 AttackState에 실행할 패턴을 넘겨주는 방식으로 확장한다.
public class BossStateMachine
{
    #region States
    public BossIdleState IdleState { get; }
    public BossChaseState ChaseState { get; }
    public BossAttackState AttackState { get; }
    public BossTurnState TurnState { get; }
    public BossGroggyState GroggyState { get; }
    public BossPhaseTransitionState PhaseTransitionState { get; }
    public BossDeadState DeadState { get; }
    #endregion

    public BossStateBase Current { get; private set; }
    public BossStateBase Previous { get; private set; }

    public BossStateMachine(BossController boss)
    {
        IdleState = new BossIdleState(boss, this);
        ChaseState = new BossChaseState(boss, this);
        AttackState = new BossAttackState(boss, this);
        TurnState = new BossTurnState(boss, this);
        GroggyState = new BossGroggyState(boss, this);
        PhaseTransitionState = new BossPhaseTransitionState(boss, this);
        DeadState = new BossDeadState(boss, this);
    }

    /// <summary>
    /// 다음 State로 전환한다. 현재 State가 전환을 허용하지 않으면 무시한다.
    /// </summary>
    /// <returns>전환되었으면 true</returns>
    public bool ChangeState(BossStateBase nextState)
    {
        if (nextState == null || nextState == Current) return false;
        if (Current != null && !Current.CanTransitionTo(nextState)) return false;

        Current?.Exit();
        Previous = Current;
        Current = nextState;
        Current.Enter();
        return true;
    }

    public void Update()
    {
        Current?.Update();
    }
}
