using UnityEngine;

public class RangeMonster : Monster
{
    [SerializeField] private Transform _muzzzlePoint;

    [Tooltip("발사할 투사체 프리팹. ObjectSpawnManager의 Projectile 풀에서 꺼내 쓴다")]
    [SerializeField] private GameObject _fireBallPrefab;

    // 선딜 동안 Muzzle에 기운이 모이는 차징 VFX. 발사(PerformAttack) 또는 공격 중단(AttackState.Exit) 시 제거된다
    public override void OnAttackStart()
    {
        Feedback.PlayAttackCharge();
    }

    // 선딜이 끝나면 대상의 거리·방향과 관계없이 항상 대상을 향해 발사한다.
    // 투사체는 날아가는 동안 이동이나 회피(무적)로 피할 수 있으므로, 발사 시점에 사거리·각도로 공격을 취소하지 않는다
    public override void PerformAttack()
    {
        // 발사하지 못하고 끝나도 선딜은 끝났으므로 차징을 먼저 지운다
        Feedback.StopAttackCharge();

        if (_muzzzlePoint == null)
        {
            Debug.LogError("MuzzzlePoint is null");
            return;
        }

        if (Target == null)
        {
            Debug.LogError("Target is null");
            return;
        }

        // Projectile 풀에서 꺼낸다(매니저가 없는 씬에서는 새로 생성)
        GameObject fireball = ObjectSpawnManager.SpawnOrInstantiate(_fireBallPrefab, _muzzzlePoint.position, _muzzzlePoint.rotation, SpawnCategory.Projectile);
        fireball.transform.LookAt(Target.position + Vector3.up * 1);
        Feedback.PlayAttackFire();
    }
}