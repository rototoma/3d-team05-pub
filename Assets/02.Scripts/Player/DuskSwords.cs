using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 증강 "황혼": 빛 → 어둠 전환 시 어둠의 검 여러 자루가 정해진 시간 동안 플레이어 주위를 돈다.
/// 검에 닿은 적은 어둠 피해를 받는다(어둠 공격이라 빛 폭발을 일으킨다).
/// 발동 조건과 재발동 대기는 PlayerAugmentation이 정하고, 이 컴포넌트는 검을 띄우고 판정만 한다.
/// 피해 배수는 증강 데이터(DuskSwordDamageMultiplier)에서 받고, 회전·판정 수치는 기획에 없어 인스펙터에서 조정한다.
/// </summary>
[RequireComponent(typeof(PlayerStatus))]
public class DuskSwords : MonoBehaviour
{
    [Header("Sword")]
    [Tooltip("플레이어 주위를 도는 검 프리팹. 손잡이가 원점, 칼날이 +Y 방향이어야 한다")]
    [SerializeField] private GameObject _swordPrefab;
    [Tooltip("궤도 위에서 칼날이 바깥(+Y)을 향하고 납작한 면이 위를 보는 기본 자세에 더할 회전(도)")]
    [SerializeField] private Vector3 _swordRotationOffset = Vector3.zero;

    [Header("Orbit")]
    [Tooltip("플레이어 중심에서 검 손잡이까지의 거리(m)")]
    [SerializeField] private float _orbitRadius = 1.2f;
    [Tooltip("검이 도는 높이(발밑 기준, m)")]
    [SerializeField] private float _orbitHeight = 1f;
    [Tooltip("회전 속도(도/초). 양수면 위에서 볼 때 시계 방향")]
    [SerializeField] private float _orbitSpeed = 360f;

    [Header("Hit")]
    [Tooltip("같은 적이 다시 피해를 받기까지의 간격(초). 여러 자루가 같은 적을 동시에 때려도 이 간격에 한 번만 들어간다. 기획 미정 값")]
    [SerializeField] private float _hitInterval = 0.5f;
    [Tooltip("판정 구의 중심. 손잡이에서 칼날 방향으로 떨어진 거리(m)")]
    [SerializeField] private float _hitOffset = 0.4f;
    [Tooltip("판정 구의 반경(m)")]
    [SerializeField] private float _hitRadius = 0.6f;
    [SerializeField] private LayerMask _hitMask = ~0;

    private readonly List<Transform> _swords = new List<Transform>();
    private readonly List<DamageableHit> _hits = new List<DamageableHit>();
    // 적마다 다음에 피해를 받을 수 있는 시각
    private readonly Dictionary<IDamageable, float> _nextHitTimes = new Dictionary<IDamageable, float>();

    private PlayerStatus _status;
    private DarkUltimateAttack _darkUltimateAttack;
    private bool _isHidden;
    private float _remainingTime;
    private float _angle;
    // 검 한 번 명중의 피해 = 공격력 × 이 값. 증강 데이터(DuskSwordDamageMultiplier)에서 Activate로 받는다.
    private float _damageMultiplier;

    /// <summary>검이 떠 있는 동안 true</summary>
    public bool IsActive => _swords.Count > 0;

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();
        _darkUltimateAttack = GetComponent<DarkUltimateAttack>();
    }

    private void OnDisable()
    {
        Stop();
    }

    /// <summary>
    /// 검 count자루를 duration초 동안 띄운다. 이미 떠 있으면 지우고 새로 띄운다.
    /// damageMultiplier는 검 한 번 명중의 공격력 대비 피해 배수(0.5 = 공격력의 50%)이다.
    /// </summary>
    public void Activate(int count, float duration, float damageMultiplier)
    {
        Stop();
        if (_swordPrefab == null)
        {
            Debug.LogError($"[{nameof(DuskSwords)}] 검 프리팹이 연결되지 않았습니다.", this);
            return;
        }

        if (count <= 0 || duration <= 0f)
        {
            return;
        }

        _remainingTime = duration;
        _damageMultiplier = Mathf.Max(0f, damageMultiplier);
        _angle = transform.eulerAngles.y;
        for (int i = 0; i < count; i++)
        {
            _swords.Add(Instantiate(_swordPrefab).transform);
        }

        UpdateVisibility();
        UpdateSwordTransforms();
    }

    /// <summary>떠 있는 검을 모두 지운다. 런이 끝나거나 컴포넌트가 꺼질 때도 부른다.</summary>
    public void Stop()
    {
        foreach (Transform sword in _swords)
        {
            if (sword != null)
            {
                Destroy(sword.gameObject);
            }
        }

        _swords.Clear();
        _nextHitTimes.Clear();
        _remainingTime = 0f;
        _isHidden = false;
    }

    // 그림자 난무로 캐릭터가 사라진 동안 검도 숨긴다. 숨은 동안 지속 시간은 계속 흐르고, 적을 베지 않는다.
    private void UpdateVisibility()
    {
        bool shouldHide = _darkUltimateAttack != null && _darkUltimateAttack.IsVanished;
        if (shouldHide == _isHidden)
        {
            return;
        }

        _isHidden = shouldHide;
        foreach (Transform sword in _swords)
        {
            if (sword != null)
            {
                sword.gameObject.SetActive(!shouldHide);
            }
        }
    }

    private void Update()
    {
        if (!IsActive)
        {
            return;
        }

        _remainingTime -= Time.deltaTime;
        if (_remainingTime <= 0f)
        {
            Stop();
            return;
        }

        _angle = Mathf.Repeat(_angle + _orbitSpeed * Time.deltaTime, 360f);
        UpdateVisibility();
        UpdateSwordTransforms();
        if (!_isHidden)
        {
            HitEnemies();
        }
    }

    // 플레이어가 움직인 뒤 검이 뒤처져 보이지 않도록 이동이 끝난 프레임 끝에 한 번 더 맞춘다.
    private void LateUpdate()
    {
        if (IsActive)
        {
            UpdateSwordTransforms();
        }
    }

    private Vector3 Center => transform.position + Vector3.up * _orbitHeight;

    // i번째 검의 바깥 방향. 검들은 원을 같은 간격으로 나눠 선다.
    private Vector3 GetRadial(int index)
    {
        float angle = _angle + 360f * index / _swords.Count;
        return Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
    }

    private void UpdateSwordTransforms()
    {
        Vector3 center = Center;
        Quaternion offset = Quaternion.Euler(_swordRotationOffset);
        for (int i = 0; i < _swords.Count; i++)
        {
            Transform sword = _swords[i];
            if (sword == null)
            {
                continue;
            }

            Vector3 radial = GetRadial(i);
            sword.position = center + radial * _orbitRadius;
            // 칼날(+Y)이 바깥을, 납작한 면(+Z)이 위를 향한다.
            sword.rotation = Quaternion.LookRotation(Vector3.up, radial) * offset;
        }
    }

    private void HitEnemies()
    {
        float damage = _status.AttackPower * _damageMultiplier;
        float now = Time.time;
        Vector3 center = Center;

        for (int i = 0; i < _swords.Count; i++)
        {
            Vector3 radial = GetRadial(i);
            Vector3 hitCenter = center + radial * (_orbitRadius + _hitOffset);
            DamageableFinder.OverlapSphere(hitCenter, _hitRadius, _hitMask, transform, _hits);

            foreach (DamageableHit hit in _hits)
            {
                if (_nextHitTimes.TryGetValue(hit.Target, out float nextTime) && now < nextTime)
                {
                    continue;
                }

                // 검이 도는 방향(접선)으로 밀어 낸다.
                Vector3 tangent = Vector3.Cross(Vector3.up, radial) * Mathf.Sign(_orbitSpeed);
                DamageResult result = hit.Target.TakeDamage(new DamageInfo(damage, DamageType.Dark,
                    attacker: gameObject, hitPoint: hit.Collider.bounds.center, hitDirection: tangent));
                if (result.IsHit)
                {
                    _nextHitTimes[hit.Target] = now + _hitInterval;
                }
            }
        }
    }
}
