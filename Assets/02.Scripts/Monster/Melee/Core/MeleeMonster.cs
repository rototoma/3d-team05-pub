using UnityEngine;
using UnityEngine.AI;

// 근접 몬스터
[RequireComponent(typeof(NavMeshAgent))]
public class MeleeMonster : Monster
{
    [Tooltip("공격 판정 순간 타격 VFX를 생성할 위치 (몬스터 정면으로 떨어진 거리, m)")]
    [SerializeField] private float _attackHitVfxDistance = 0.8f;

    // 선딜이 끝난 순간 대상이 사거리·정면 각도 안에 있으면 피해를 준다.
    // 선딜 동안 사거리 밖으로 벗어나면 회피 성공
    public override void PerformAttack()
    {
        // 맞히지 못해도 공격 동작은 일어났으므로 판정 결과와 상관없이 재생한다
        Feedback.PlayAttackHit(transform.position + transform.forward * _attackHitVfxDistance,
            Quaternion.LookRotation(transform.forward));

        if (Target == null) return;

        Vector3 toTarget = Target.position - transform.position;
        toTarget.y = 0f;

        // 플레이어가 공격 사거리를 벗어난 경우
        if (toTarget.magnitude > Data.AttackRange) return;

        // 현재 몬스터가 바라보는 방향과 플레이어와의 각도가 공격 각도보다 큰 경우 return
        // 몬스터는 선딜 동안 바라보는 방향이 고정되기 때문
        if (Vector3.Angle(transform.forward, toTarget) > Data.AttackAngle * 0.5f) return;

        IDamageable damageable = Target.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            return;
        }

        damageable.TakeDamage(new DamageInfo((int)Damage, attacker: gameObject));
    }
}
