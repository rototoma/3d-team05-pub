using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 빛 모드 기본공격의 유도 광탄. 시작점 - 제어점 - 끝점의 2차 베지어 곡선을 따라 날아가며,
/// 끝점은 목표가 있으면 매 프레임 목표 위치로 갱신돼 목표를 쫓는다.
/// 곡선 끝에 도달하면 목표에게 피해를 주고 사라진다. 목표가 없으면 끝점에서 그냥 사라진다.
/// 증강 "광휘 연쇄"가 설정되면(SetBounce) 명중한 뒤 주변의 가장 가까운 다른 적에게 새 광탄을 튕겨 보낸다.
/// </summary>
public class LightMissile : MonoBehaviour
{
    private static readonly List<DamageableHit> BounceHits = new List<DamageableHit>();

    [SerializeField] private float _speed = 24f;
    [SerializeField] private float _minFlightTime = 0.22f;
    [SerializeField] private float _maxFlightTime = 0.9f;
    [SerializeField] private float _lingerTime = 1f;

    [Header("Bounce (증강 광휘 연쇄)")]
    [Tooltip("명중 지점에서 튕겨 갈 다른 적을 찾는 반경(m). 기획 미정 값")]
    [SerializeField] private float _bounceRange = 8f;
    [Tooltip("튕긴 광탄의 베지어 제어점 높이(m). 두 적 사이 가운데에서 이만큼 위")]
    [SerializeField] private float _bounceControlUp = 1.5f;

    private Vector3 _start;
    private Vector3 _control;
    private Vector3 _end;
    private Collider _target;
    private float _damage;
    private int _lightStackAmount;
    private GameObject _attacker;
    private float _flightTime;
    private float _elapsed;
    private float _startDelay;

    private LightMissile _bouncePrefab;
    private int _bounceCount;
    private float _bounceDamageMultiplier;
    // 튕긴 광탄의 피해 기준인 처음 광탄의 명중 피해. 여러 번 튕겨도 처음 피해를 기준으로 한다.
    private float _bounceBaseDamage;

    /// <param name="target">쫓아갈 목표. 없으면 null이고 end까지만 날아간다.</param>
    /// <param name="lightStackAmount">명중 시 목표에게 올릴 빛 스택 수. 스택을 올리지 않는 발은 0</param>
    /// <param name="attacker">광탄을 쏜 쪽</param>
    /// <param name="startDelay">출발까지 기다리는 시간(초). 기다리는 동안은 이펙트를 숨긴다.</param>
    public void Launch(Vector3 start, Vector3 control, Vector3 end, Collider target, float damage,
        int lightStackAmount, GameObject attacker, float startDelay = 0f)
    {
        _start = start;
        _control = control;
        _end = end;
        _target = target;
        _damage = damage;
        _lightStackAmount = lightStackAmount;
        _attacker = attacker;

        // 곡선 길이를 제어점을 지나는 꺾은선 길이로 어림잡아 비행 시간을 정한다.
        float pathLength = Vector3.Distance(start, control) + Vector3.Distance(control, end);
        _flightTime = Mathf.Clamp(pathLength / _speed, _minFlightTime, _maxFlightTime);

        transform.position = start;
        FaceDirection(control - start);

        _startDelay = 0.1f;
    }

    /// <summary>
    /// 증강 "광휘 연쇄": 명중하면 주변의 가장 가까운 다른 적에게 count번까지 튕긴다.
    /// 튕긴 광탄은 이 광탄 피해(Launch의 damage) × damageMultiplier를 주고, 이 광탄과 같은 수의 빛 스택을 올린다.
    /// Launch 다음에 부른다.
    /// </summary>
    /// <param name="prefab">튕겨 보낼 광탄 프리팹</param>
    public void SetBounce(LightMissile prefab, int count, float damageMultiplier)
    {
        SetBounce(prefab, count, damageMultiplier, _damage);
    }

    private void SetBounce(LightMissile prefab, int count, float damageMultiplier, float baseDamage)
    {
        _bouncePrefab = prefab;
        _bounceCount = Mathf.Max(0, count);
        _bounceDamageMultiplier = damageMultiplier;
        _bounceBaseDamage = baseDamage;
    }

    private void Update()
    {
        if (_startDelay > 0f)
        {
            _startDelay -= Time.deltaTime;
            if (_startDelay > 0f)
            {
                return;
            }

            // 기다린 시간이 지나면 이펙트를 켜고, 남은 초과분만큼은 이미 날아간 것으로 본다.
            // 루트 파티클만 재생한다. SubEmitter1·wind는 루트 파티클이 생길 때 서브 이미터로 함께 나온다.
            GetComponent<ParticleSystem>().Play(false);
            _elapsed = -_startDelay;
            transform.position = _start;
        }

        if (_target != null)
        {
            _end = _target.bounds.center;
        }

        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _flightTime);
        Vector3 previous = transform.position;
        transform.position = EvaluateBezier(t);
        FaceDirection(transform.position - previous);

        if (t >= 1f)
        {
            Hit();
        }
    }

    private Vector3 EvaluateBezier(float t)
    {
        float inverse = 1f - t;
        return inverse * inverse * _start + 2f * inverse * t * _control + t * t * _end;
    }

    // 화살 이펙트의 +Z(화살촉)가 진행 방향을 보도록 회전시킨다.
    private void FaceDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.000001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void Hit()
    {
        IDamageable damageable = _target != null ? _target.GetComponentInParent<IDamageable>() : null;
        if (damageable != null)
        {
            DamageResult result = damageable.TakeDamage(new DamageInfo(_damage, DamageType.Light,
                _lightStackAmount, _attacker, transform.position, transform.forward));
            if (result.IsHit)
            {
                TryBounce(damageable);
            }
        }

        // 이동은 멈추고 파티클 방출만 끊어, 남은 꼬리가 자연스럽게 사라진 뒤 제거한다.
        enabled = false;
        foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>())
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        Destroy(gameObject, _lingerTime);
    }

    // 광휘 연쇄: 방금 맞힌 적(hitTarget)을 빼고 명중 지점에서 가장 가까운 적에게 새 광탄을 보낸다.
    // 튕길 적이 없으면 아무것도 하지 않는다.
    private void TryBounce(IDamageable hitTarget)
    {
        // 쏜 쪽(플레이어)은 튕길 대상에서 빼야 하므로, 쏜 쪽이 사라졌으면 튕기지 않는다.
        if (_bounceCount <= 0 || _bouncePrefab == null || _attacker == null)
        {
            return;
        }

        Vector3 start = transform.position;
        DamageableFinder.OverlapSphere(start, _bounceRange, ~0, _attacker.transform, BounceHits);

        Collider next = null;
        float bestDistance = float.PositiveInfinity;
        foreach (DamageableHit hit in BounceHits)
        {
            if (hit.Target == hitTarget)
            {
                continue;
            }

            float distance = (hit.Collider.bounds.center - start).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                next = hit.Collider;
            }
        }

        if (next == null)
        {
            return;
        }

        Vector3 end = next.bounds.center;
        Vector3 control = (start + end) * 0.5f + Vector3.up * _bounceControlUp;
        float damage = _bounceBaseDamage * _bounceDamageMultiplier;

        LightMissile bounce = Instantiate(_bouncePrefab, start, Quaternion.identity);
        // 빛 스택은 처음 광탄이 실었던 만큼 그대로 싣는다. 클릭당 첫 발에만 스택이 있으므로 튕긴 적에게도 클릭당 한 번만 오른다.
        bounce.Launch(start, control, end, next, damage, _lightStackAmount, _attacker);
        bounce.SetBounce(_bouncePrefab, _bounceCount - 1, _bounceDamageMultiplier, _bounceBaseDamage);
    }
    //
    // private void SetEffectsPlaying(bool playing)
    // {
    //     foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>())
    //     {
    //         if (playing)
    //         {
    //             particles.Play(true);
    //         }
    //         else
    //         {
    //             particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    //         }
    //     }
    // }
}