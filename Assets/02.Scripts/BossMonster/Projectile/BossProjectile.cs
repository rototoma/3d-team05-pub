using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스 투사체의 공통 베이스. 생성한 쪽이 Launch(BossProjectileLaunch)로 발사 정보를 넘기면,
/// 하위 클래스가 정한 방식(직선·곡사·추적)으로 날아가다 닿은 자리에서 터진다.
///
/// 이동은 하위 클래스가 매 프레임 다음 위치를 돌려주면 이 클래스가 transform을 직접 옮기고,
/// 판정은 이전 위치 → 새 위치를 구체로 훑어서 한다 (빠르게 날아도 얇은 벽·바닥을 뚫지 않는다). Rigidbody·콜라이더는 쓰지 않는다.
/// Hit Layers에 닿으면 그 자리에서 터져 Explosion Radius 안의 Damage Layers 대상에게 한 번씩 피해를 준다.
/// Explosion Radius가 0이면 직접 닿은 대상에게만 피해를 준다. 공격자(보스) 자신의 콜라이더와 트리거는 무시한다.
///
/// 피해 속성(DamageInfo.Type)에 맞춰 구체와 착탄 이펙트의 색조를 속성 머티리얼의 Base Color 색조로 바꾼다.
/// 사라질 때 구체 본체(Orb Particle)와 Clear On Despawn 파티클은 바로 지우고, 나머지(꼬리 반짝이 등)는 흩어질 시간만큼 기다렸다가 풀로 돌아간다.
/// ObjectSpawnManager가 있으면 투사체와 착탄 이펙트를 풀에서 재사용하고, 없으면 기존처럼 생성·파괴한다.
/// </summary>
public abstract class BossProjectile : MonoBehaviour, ISpawnable
{
    private const int MaxHits = 16;
    protected const float MinDirectionSqr = 0.000001f;

    private static readonly RaycastHit[] SweepHits = new RaycastHit[MaxHits];
    private static readonly Collider[] OverlapColliders = new Collider[MaxHits * 2];
    private static readonly HashSet<IDamageable> DamagedTargets = new HashSet<IDamageable>();

    [Header("Hit")]
    [Tooltip("닿으면 터지는 레이어. 바닥·벽 등 막히는 대상도 포함한다")]
    [SerializeField] private LayerMask _hitLayers = ~0;
    [Tooltip("피해를 줄 레이어. 이 레이어의 IDamageable에만 피해를 준다")]
    [SerializeField] private LayerMask _damageLayers = ~0;
    [Tooltip("비행 중 충돌을 검사하는 구체 반지름 (m)")]
    [Min(0.01f)]
    [SerializeField] private float _collisionRadius = 0.25f;
    [Tooltip("착탄 지점의 폭발 반지름 (m). 0이면 직접 닿은 대상에게만 피해를 준다")]
    [Min(0f)]
    [SerializeField] private float _explosionRadius;

    [Header("Lifetime")]
    [Tooltip("아무것에도 닿지 않았을 때 사라지기까지의 시간 (초)")]
    [Min(0.1f)]
    [SerializeField] private float _maxLifetime = 5f;
    [Tooltip("사라지기 시작한 뒤 파괴하기까지의 시간 (초). 꼬리 반짝이가 흩어질 시간만큼 잡는다")]
    [Min(0f)]
    [SerializeField] private float _despawnDelay = 1f;

    [Header("Effects")]
    [Tooltip("구체 본체 파티클. 재생은 이 파티클에서 자식까지 함께 하고, 사라질 때는 바로 지운다. 비워 두면 자식에서 처음 찾은 파티클을 쓴다")]
    [SerializeField] private ParticleSystem _orbParticle;
    [Tooltip("사라질 때 구체와 함께 바로 지울 파티클 (구체 속도를 물려받아 같이 날아가는 바람·위성 등). 넣지 않은 파티클은 방출만 멈추고 흩어지게 둔다")]
    [SerializeField] private ParticleSystem[] _clearOnDespawn;
    [Tooltip("착탄 지점에 생성하는 이펙트 프리팹")]
    [SerializeField] private GameObject _impactPrefab;
    [Tooltip("생성한 착탄 이펙트를 파괴하기까지의 시간 (초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _impactLifetime = 3f;

    [Header("Color")]
    [Tooltip("속성별 머티리얼. 발사 시 피해 속성 머티리얼의 Base Color 색조로 이펙트 색조를 바꾼다. 비어 있으면 원본 색을 쓴다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;

    private ParticleSystem[] _particles;
    private ParticleHueTint _tint;

    private DamageInfo _damageInfo;
    private bool _hasColor;
    private Color _color;

    private float _elapsed;
    private bool _isLaunched;
    private bool _isDespawning;

    /// <summary>닿은 자리에서 터질 때 터진 위치를 넘긴다. 수명이 다해 사라질 때는 발생하지 않는다</summary>
    public event Action<Vector3> Exploded;

    #region Properties
    /// <summary>착탄 폭발 반지름 (m)</summary>
    public float ExplosionRadius => _explosionRadius;
    protected ParticleSystem OrbParticle => _orbParticle;
    /// <summary>발사 뒤 지난 시간 (초). GetNextPosition을 부르기 전에 이번 프레임만큼 늘어나 있다</summary>
    protected float Elapsed => _elapsed;
    protected bool IsLaunched => _isLaunched;
    /// <summary>현재 속도 (m/s). 투사체가 이 방향을 바라본다</summary>
    protected abstract Vector3 CurrentVelocity { get; }
    #endregion

    protected virtual void Awake()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
        _tint = new ParticleHueTint(_particles);

        if (_orbParticle == null)
        {
            _orbParticle = GetComponentInChildren<ParticleSystem>(true);
        }

        if (_impactPrefab == null)
        {
            Debug.LogWarning($"[{GetType().Name}] Impact Prefab이 비어 있어 착탄 이펙트를 생성하지 않습니다.", this);
        }
    }

    // 풀에서 재사용될 때 이전 발사의 상태를 지운다. 나머지는 바로 이어지는 Launch가 다시 잡는다
    public void OnSpawned()
    {
        _isLaunched = false;
        _isDespawning = false;
        _elapsed = 0f;
    }

    // 풀로 돌아갈 때 남은 꼬리 파티클을 지워 다음 발사에 잔상이 남지 않게 한다
    public void OnDespawned()
    {
        _isLaunched = false;
        StopParticles(ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>
    /// 현재 위치에서 투사체를 발사한다. 생성 직후 한 번 부른다.
    /// </summary>
    public void Launch(in BossProjectileLaunch launch)
    {
        _damageInfo = launch.Damage;
        _hasColor = TryGetEffectColor(launch.Damage.Type, out _color);
        _elapsed = 0f;

        OnLaunch(launch);

        // 파티클은 방출 순간의 방향(오브젝트 정면)으로 날아가므로 재생 전에 회전을 맞춘다
        FaceDirection(CurrentVelocity);

        StopParticles(ParticleSystemStopBehavior.StopEmittingAndClear);
        if (_hasColor)
        {
            _tint.Apply(_color);
        }
        else
        {
            _tint.Restore();
        }

        PlayParticles();
        _isLaunched = true;
    }

    /// <summary>발사 정보로 이동을 준비한다. 이 뒤에 CurrentVelocity 방향으로 회전하고 파티클을 재생한다</summary>
    protected abstract void OnLaunch(in BossProjectileLaunch launch);

    /// <summary>이번 프레임에 옮겨 갈 월드 위치. 충돌은 이 클래스가 현재 위치 → 반환 위치로 검사한다</summary>
    protected abstract Vector3 GetNextPosition(float deltaTime);

    /// <summary>착탄 이펙트가 바라볼 방향. 기본은 닿은 면의 법선 (면에서 튀어 오른다)</summary>
    protected virtual Vector3 GetImpactForward(RaycastHit hit)
    {
        return hit.normal;
    }

    private void Update()
    {
        if (!_isLaunched || _isDespawning) return;

        float deltaTime = Time.deltaTime;
        _elapsed += deltaTime;
        if (_elapsed >= _maxLifetime)
        {
            Despawn();
            return;
        }

        Vector3 previous = transform.position;
        Vector3 next = GetNextPosition(deltaTime);

        if (TrySweep(previous, next, out RaycastHit hit))
        {
            transform.position = hit.point;
            Explode(hit);
            return;
        }

        transform.position = next;
        FaceDirection(CurrentVelocity);
    }

    #region Helpers
    /// <summary>발사 방향이 0이면 투사체 정면을 쓴다</summary>
    protected Vector3 ResolveDirection(Vector3 direction)
    {
        return direction.sqrMagnitude > MinDirectionSqr ? direction.normalized : transform.forward;
    }

    /// <summary>파티클의 시작 수명 (초). Trail 수명은 이 값에 곱하는 배율이라 꼬리 길이를 맞출 때 쓴다. 0 이하면 계산하지 않는다</summary>
    protected static float GetStartLifetime(ParticleSystem.MainModule main)
    {
        return main.startLifetime.mode == ParticleSystemCurveMode.Constant
            ? main.startLifetime.constant
            : main.startLifetime.constantMax;
    }
    #endregion

    #region Hit
    // 이전 위치 → 새 위치를 구체로 훑어 가장 가까운 충돌을 찾는다. 공격자 자신과 트리거는 무시한다
    private bool TrySweep(Vector3 from, Vector3 to, out RaycastHit closest)
    {
        closest = default;
        Vector3 move = to - from;
        float distance = move.magnitude;
        if (distance < Mathf.Epsilon) return false;

        int count = Physics.SphereCastNonAlloc(from, _collisionRadius, move / distance, SweepHits, distance,
            _hitLayers, QueryTriggerInteraction.Ignore);

        bool found = false;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = SweepHits[i];
            if (IsAttacker(hit.collider)) continue;

            // 시작부터 겹쳐 있던 콜라이더는 거리 0, 위치 (0,0,0)으로 들어오므로 현재 위치에서 닿은 것으로 본다
            if (hit.distance <= 0f)
            {
                hit.point = from;
            }

            if (!found || hit.distance < closest.distance)
            {
                closest = hit;
                found = true;
            }
        }

        return found;
    }

    private void Explode(RaycastHit hit)
    {
        Vector3 center = hit.point;
        DamagedTargets.Clear();

        if (_explosionRadius > 0f)
        {
            int count = Physics.OverlapSphereNonAlloc(center, _explosionRadius, OverlapColliders, _damageLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                TryDamage(OverlapColliders[i], center, true);
            }
        }
        else if (hit.collider.gameObject.IsInLayerMask(_damageLayers))
        {
            TryDamage(hit.collider, center, false);
        }

        DamagedTargets.Clear();
        Exploded?.Invoke(center);
        SpawnImpact(center, GetImpactForward(hit));
        Despawn();
    }

    // 한 대상이 여러 콜라이더로 잡혀도 한 번만 피해를 준다.
    // 폭발이면 폭발 중심 → 대상 방향, 직접 맞으면 진행 방향으로 밀어낸다
    private void TryDamage(Collider target, Vector3 center, bool isExplosion)
    {
        if (IsAttacker(target)) return;

        IDamageable damageable = target.GetComponentInParent<IDamageable>();
        if (damageable == null || !DamagedTargets.Add(damageable)) return;

        Vector3 direction = isExplosion ? target.bounds.center - center : CurrentVelocity;
        direction = direction.sqrMagnitude > MinDirectionSqr ? direction.normalized : Vector3.up;

        damageable.TakeDamage(new DamageInfo(_damageInfo.Amount, _damageInfo.Type, _damageInfo.LightStackAmount,
            _damageInfo.Attacker, center, direction, isExplosion || _damageInfo.IsExplosion));
    }

    private bool IsAttacker(Collider other)
    {
        GameObject attacker = _damageInfo.Attacker;
        return attacker != null && other.transform.IsChildOf(attacker.transform);
    }
    #endregion

    #region Effects
    private void SpawnImpact(Vector3 position, Vector3 forward)
    {
        if (_impactPrefab == null) return;

        if (forward.sqrMagnitude <= MinDirectionSqr)
        {
            forward = Vector3.up;
        }

        // 재사용한 이펙트에 이전 색이 남지 않도록 색이 없을 때도 원본 색으로 되돌린다
        ObjectSpawnManager.SpawnVfx(_impactPrefab, position, Quaternion.LookRotation(forward), _impactLifetime, _hasColor, _color);
    }

    // 이동과 판정을 멈추고 구체만 바로 지운다. 이미 나온 꼬리 반짝이는 흩어지도록 둔 채 잠시 뒤 풀로 돌려보낸다
    private void Despawn()
    {
        if (_isDespawning) return;

        _isDespawning = true;
        StopParticles(ParticleSystemStopBehavior.StopEmitting);

        if (_orbParticle != null)
        {
            _orbParticle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (_clearOnDespawn != null)
        {
            foreach (ParticleSystem particle in _clearOnDespawn)
            {
                if (particle == null) continue;

                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        ObjectSpawnManager.DespawnOrDestroy(gameObject, _despawnDelay);
    }

    private bool TryGetEffectColor(DamageType attribute, out Color color)
    {
        color = Color.white;
        if (_attributeVisual == null) return false;

        return _attributeVisual.TryGetEffectColor(attribute, out color);
    }

    private void FaceDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude > MinDirectionSqr)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    // 서브 이미터는 따로 재생하면 제자리에서 방출되므로, 구체 본체에서 자식까지 함께 재생한다
    private void PlayParticles()
    {
        if (_orbParticle == null) return;

        _orbParticle.Play(true);
    }

    private void StopParticles(ParticleSystemStopBehavior behavior)
    {
        foreach (ParticleSystem particle in _particles)
        {
            if (particle == null) continue;

            particle.Stop(false, behavior);
        }
    }
    #endregion
}
