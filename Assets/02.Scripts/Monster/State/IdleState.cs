using UnityEngine;

// 제자리 대기 상태
// 현재는 플레이어가 죽어 런이 끝났을 때 Monster가 추적·공격을 멈추고 이 상태로 넘긴다
public class IdleState : MonsterStateBase
{
    public IdleState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        monster.Agent.isStopped = true;
        monster.Agent.velocity = Vector3.zero; // 이동 관성으로 미끄러지지 않도록
        monster.Feedback.PlayIdle();
    }

    public override void Update()
    {
        // TODO : 일정 시간 후 Roaming 전환 / 플레이어 감지 시 Tracking 전환
    }

    public override void Exit()
    {
        monster.Agent.isStopped = false;
    }
}
