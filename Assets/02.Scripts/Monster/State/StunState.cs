using UnityEngine;

public class StunState : MonsterStateBase
{
    private float _duration;
    private float _elapsed = 0f;

    // 전달받은 monster를 부모의 생성자로 넘긴다.
    public StunState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        _elapsed = 0f;
        Debug.Log("기절 시작!");
        monster.Agent.isStopped = true;
        monster.Feedback.PlayStun();
    }

    public override void Update()
    {
        _elapsed += Time.deltaTime;

        if (_elapsed >= _duration)
        {
            monster.ChangeState(monster.TrackingState);
        }
    }

    public override void Exit()
    {
        Debug.Log("기절 종료!");
        _elapsed = 0f;
        monster.Agent.isStopped = false;
        monster.Feedback.StopStun();
    }

    public void SetDuration(float duration)
    {
        _duration = duration;
    }
}