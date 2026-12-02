using UnityEngine;

// 플레이어 추적 상태
// 몬스터가 소환되자 마자 추격 시작
// 사거리 안 + 쿨타임 끝 → Attack 전환
// 사거리 안 + 쿨타임 중 → 이동·회전 없이 제자리에서 대기 (Idle 애니메이션)
public class TrackingState : MonsterStateBase
{
    private bool _isWaiting;

    // 사거리 안에서 쿨타임을 기다리며 멈춰 있는 중인지 (걷기 효과음 등에서 사용)
    public bool IsWaiting => _isWaiting;

    // 전달받은 monster를 부모의 생성자로 넘긴다.
    public TrackingState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        _isWaiting = false;
        monster.Feedback.PlayTrack();
        monster.Agent.SetDestination(monster.Target.position);
    }

    public override void Update()
    {
        // 공격 조건은 몬스터가 판단한다 (기본 : 사거리 안 + 쿨타임 끝)
        if (monster.TrySelectAttack())
        {
            monster.ChangeState(monster.AttackState);
            return;
        }

        if (monster.ShouldWaitForAttack())
        {
            StartWaiting();
            return;
        }

        StopWaiting();
        monster.Agent.SetDestination(monster.Target.position);
    }

    public override void Exit()
    {
        // 대기 중 피격·기절·공격으로 넘어가도 다음 상태에서 에이전트가 멈춘 채로 남지 않도록
        if (_isWaiting)
        {
            monster.Agent.isStopped = false;
            _isWaiting = false;
        }
    }

    // 에이전트를 멈춰 NavMeshAgent가 대상을 따라 제자리에서 회전하지 않도록 한다
    private void StartWaiting()
    {
        if (_isWaiting) return;

        _isWaiting = true;
        monster.Agent.isStopped = true;
        monster.Agent.velocity = Vector3.zero;
        monster.Feedback.PlayIdle();
    }

    private void StopWaiting()
    {
        if (!_isWaiting) return;

        _isWaiting = false;
        monster.Agent.isStopped = false;
        monster.Feedback.PlayTrack();
    }
}
