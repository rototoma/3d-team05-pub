// 플레이어가 은신 상태일 때의 상태
public class RoamingState : MonsterStateBase
{
    public RoamingState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        // TODO : 배회 목적지 선정
    }

    public override void Update()
    {
        // TODO : 목적지 도착 시 Idle 전환 / 플레이어 은신 해제시 Tracking 전환
    }

    public override void Exit()
    {
    }
}