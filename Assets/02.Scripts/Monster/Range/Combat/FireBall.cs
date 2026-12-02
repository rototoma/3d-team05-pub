using System;
using UnityEngine;

/// <summary>
/// 원거리 몬스터(RangeMonster)가 쏘는 직선 투사체. Projectile 풀에서 꺼내 쓰고, 무언가에 닿으면 풀로 돌아간다.
/// </summary>
public class FireBall : MonoBehaviour, ISpawnable
{
    [SerializeField] private float _speed;
    [SerializeField] private float _damage;
    [Tooltip("무언가에 닿아 사라질 때 생성할 착탄 VFX. 풀에서 재사용하므로 Stop Action은 None으로 둔다")]
    [SerializeField] private GameObject _impactPrefab;
    [Tooltip("착탄 VFX 유지 시간(초). 지나면 Vfx 풀로 돌아간다(매니저가 없으면 파괴)")]
    [SerializeField, Min(0f)] private float _impactLifetime = 1.9f;
    [Tooltip("발사 후 아무것에도 닿지 않을 때 사라지기까지의 시간(초). 미확정 값")]
    [SerializeField, Min(0.1f)] private float _lifetime = 3f;

    // 같은 프레임에 여러 콜라이더에 닿아도 피해·착탄 VFX·반환이 한 번만 일어나도록 막는다
    private bool _isConsumed;
    // 발사 후 지난 시간. 지연 반환(DespawnOrDestroy delay)을 쓰면 먼저 닿아 반환된 뒤 재사용된 투사체까지 반환할 수 있어 직접 센다
    private float _elapsed;

    // 풀에서 다시 꺼낼 때 처음 생성된 것처럼 초기화한다
    public void OnSpawned()
    {
        _isConsumed = false;
        _elapsed = 0f;

        // 월드 공간 꼬리 불꽃이 이전에 날아간 자리에 남지 않도록 파티클을 지우고 처음부터 재생한다
        PooledParticleEffect.GetOrAdd(gameObject).Play(false, default);
    }

    public void OnDespawned()
    {
    }

    private void Update()
    {
        if (_isConsumed) return;

        _elapsed += Time.deltaTime;
        if (_elapsed >= _lifetime)
        {
            // 빗나가 허공으로 날아간 경우이므로 착탄 VFX 없이 조용히 사라진다
            _isConsumed = true;
            ObjectSpawnManager.DespawnOrDestroy(gameObject);
            return;
        }

        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isConsumed) return;

        _isConsumed = true;

        if (other.CompareTag("Player"))
        {
            other.gameObject.GetComponent<IDamageable>()?.TakeDamage(new DamageInfo((int)_damage, attacker: gameObject));
        }

        // 날아온 방향으로 튀도록 진행 반대 방향을 바라보게 생성
        ObjectSpawnManager.SpawnVfx(_impactPrefab, transform.position, Quaternion.LookRotation(-transform.forward), _impactLifetime);

        // 풀에서 꺼냈으면 풀로 돌려보내고, 아니면(매니저가 없는 씬) 파괴한다
        ObjectSpawnManager.DespawnOrDestroy(gameObject);
    }
}
