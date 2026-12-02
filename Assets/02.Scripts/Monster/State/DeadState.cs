using System.Collections;
using UnityEngine;

public class DeadState : MonsterStateBase
{
    public DeadState(Monster monster) : base(monster)
    {
    }

    public override void Enter()
    {
        monster.Agent.isStopped = true;
        monster.transform.GetComponent<CapsuleCollider>().enabled = false;
        monster.OnDie();
        monster.Feedback.PlayDie();
        // Die 애니메이션 후 서서히 사라지고, 다 사라지면 풀로 돌려보낸다(풀 출신이 아니면 비활성화)
        monster.Feedback.PlayDeathFade(monster.DeathFadeDelay, monster.Data.DeathFadeDuration, Release);
    }

    private void Release()
    {
        if (ObjectSpawnManager.TryDespawn(monster.gameObject)) return;

        monster.gameObject.SetActive(false);
    }
}