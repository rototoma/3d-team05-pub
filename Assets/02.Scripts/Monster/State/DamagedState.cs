using UnityEngine;

public class DamagedState : MonsterStateBase
{
    private float _elapsed = 0f;

    public DamagedState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        monster.Agent.isStopped = true;
    }

    public override void Update()
    {
        _elapsed += Time.deltaTime;

        if (_elapsed >= monster.Data.DamagedTime)
        {
            monster.ChangeState(monster.TrackingState);
        }
    }

    public override void Exit()
    {
        monster.Agent.isStopped = false;
        _elapsed = 0f;
    }
}