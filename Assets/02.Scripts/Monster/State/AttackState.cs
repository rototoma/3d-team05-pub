// 공격 단계 (전/중/후)

using UnityEngine;

public enum AttackPhase
{
    Start,  // 선딜 : 대상을 바라보며 공격 준비
    Active, // 판정 : 몬스터가 끝났다고 알릴 때까지 매 프레임 진행 (즉발 공격은 1프레임)
    End,    // 후딜 : 공격 후 경직
}

// Start(선딜) → Active(판정) → End(후딜) → Tracking 전환
// 단계마다 Monster의 공격 훅(OnAttackStart, OnAttackWindUp, UpdateAttackActive, OnAttackEnd, OnAttackExit)을 호출한다
public class AttackState : MonsterStateBase
{
    private AttackPhase _phase;
    private float _timer; // 현재 단계에서 경과한 시간
    private bool _isWaiting; // 후딜 뒤 쿨타임을 기다리며 대기 애니메이션으로 바꿨는지

    public AttackPhase Phase => _phase;

    public AttackState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        monster.Agent.isStopped = true;
        monster.Agent.velocity = Vector3.zero; // 이동 관성으로 미끄러지지 않도록
        monster.Feedback.PlayAttack();
        monster.StartAttackCooldown();

        _phase = AttackPhase.Start;
        _timer = 0f;
        _isWaiting = false;

        monster.OnAttackStart();
    }

    public override void Update()
    {
        _timer += Time.deltaTime;

        switch (_phase)
        {
            case AttackPhase.Start:
                // 선딜 동안만 대상을 향해 회전. 판정 이후에는 방향 고정
                FaceTarget();

                float windUpTime = monster.AttackWindUpTime;
                monster.OnAttackWindUp(windUpTime > 0f ? _timer / windUpTime : 1f);

                if (_timer >= windUpTime)
                {
                    _phase = AttackPhase.Active;
                    _timer = 0f;
                }
                break;

            case AttackPhase.Active:
                if (monster.UpdateAttackActive())
                {
                    _phase = AttackPhase.End;
                    _timer = 0f;
                    monster.OnAttackEnd();
                }
                break;

            case AttackPhase.End:
                if (_timer < monster.AttackRecoveryTime) break;

                if (!monster.ShouldWaitForAttack())
                {
                    monster.ChangeState(monster.TrackingState);
                    break;
                }

                // 후딜이 지나도 사거리 안에서 쿨타임을 기다리는 중이면 AttackState에 머문다 (Tracking으로 가면 에이전트가 제자리에서 회전하므로).
                // 공격 클립이 반복 재생이면 기다리는 동안 공격 동작이 되풀이되므로, TrackingState의 대기와 같이 제자리 대기 애니메이션으로 바꾼다
                if (!_isWaiting)
                {
                    _isWaiting = true;
                    monster.Feedback.PlayIdle();
                }
                break;
        }
    }

    public override void Exit()
    {
        monster.Feedback.PlayAttackStop();
        monster.Agent.isStopped = false;
        monster.OnAttackExit();
    }

    private void FaceTarget()
    {
        Vector3 dir = monster.Target.position - monster.transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion look = Quaternion.LookRotation(dir);
        monster.transform.rotation = Quaternion.RotateTowards(
            monster.transform.rotation, look, monster.Agent.angularSpeed * Time.deltaTime);
    }
}
