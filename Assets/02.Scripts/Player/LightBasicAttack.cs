using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 빛 모드 좌클릭: 유도 광탄 3타 콤보. 클릭마다 광탄 여러 발이 곡선을 그리며 십자선에 가장 가까운 적을 쫓는다.
/// 광탄은 오브의 중심에서 나가고, 3타는 더 크게 퍼지는 강화탄이다.
/// 수치는 기획 문서(플레이어 조작 & 전투 7번) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(PlayerAim), typeof(PlayerStatus))]
public class LightBasicAttack : MonoBehaviour, IBasicAttack
{
    [Serializable]
    private struct Shot
    {
        public float damageRate;
        public float spread;
        public float interval;
        public float sizeScale;
        // 클릭 1회(광탄 여러 발)로 같은 적에게 올리는 빛 스택 수
        public int lightStack;
    }

    [SerializeField] private LightMissile _missilePrefab;
    [SerializeField] private int _missileCount = 3;
    [SerializeField] private float _missileInterval = 0.045f;

    // damageRate는 광탄 1발 계수. 기본 3발 합계가 같은 타 어둠 검 계수의 1/3이 되도록 맞춘다.
    private Shot[] _shots =
    {
        new Shot { damageRate = 0.4f / 9f, spread = 4.2f, interval = 0.26f, sizeScale = 1f, lightStack = 1 },
        new Shot { damageRate = 0.4f / 9f, spread = 4.2f, interval = 0.26f, sizeScale = 1f, lightStack = 1 },
        new Shot { damageRate = 2f / 27f, spread = 5.5f, interval = 0.42f, sizeScale = 1.2f, lightStack = 2 }
    };

    [Header("Target")]
    [SerializeField] private float _targetRange = 30f;
    [SerializeField] private float _maxAimAngle = 15f;
    [SerializeField] private float _noTargetDistance = 16f;

    [Header("Trajectory")]
    [SerializeField] private float _controlForward = 3.2f;
    [SerializeField] private float _controlUp = 2.4f;

    [Header("Dawn (증강 여명)")]
    [Tooltip("여명 광탄 프리팹. 기본 광탄을 절반 크기로 줄인 것")]
    [SerializeField] private LightMissile _dawnMissilePrefab;
    [Tooltip("여명 광탄 1발의 피해 = 공격력 × 값. 기획 미정 값")]
    [SerializeField] private float _dawnDamageRate = 0.3f;
    [Tooltip("여명 한 번에 대상에게 올리는 빛 스택 수(첫 발에만 싣는다). 기획 미정 값")]
    [SerializeField] private int _dawnLightStack = 1;
    [Tooltip("발사 위치의 발밑 기준 높이(m)")]
    [SerializeField] private float _dawnSpawnHeight = 1.2f;
    [Tooltip("광탄이 플레이어 주위로 퍼지는 거리(m). 베지어 제어점의 수평 거리")]
    [SerializeField] private float _dawnSpread = 3f;
    [Tooltip("베지어 제어점의 높이(m)")]
    [SerializeField] private float _dawnControlUp = 2.4f;

    private string[] _shotSfxKeys = { "PlayerLightBasicFirst", "PlayerLightBasicSecond", "PlayerLightBasicThird" };

    private readonly List<DamageableHit> _hits = new List<DamageableHit>();
    private PlayerAim _aim;
    private PlayerStatus _status;
    private Transform _rightHand;
    private OrbFollower _orb;

    public int ComboLength => _shots.Length;

    /// <summary>클릭마다 광탄이 쫓을 대상을 고른 직후 호출된다. 대상이 없으면 null (록온 표식 UI_LockOnMarker가 듣는다).</summary>
    public event Action<Collider> TargetSelected;

    // 광탄이 나가는 위치. 손바닥이 아니라 오브의 중심이며, 오브가 없을 때만 오른손으로 대신한다.
    private Vector3 Origin
    {
        get
        {
            if (_orb == null)
            {
                _orb = GetComponentInChildren<OrbFollower>();
            }

            return _orb != null ? _orb.transform.position : _rightHand.position;
        }
    }

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _status = GetComponent<PlayerStatus>();

        Animator animator = GetComponent<Animator>();
        _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        _orb = GetComponentInChildren<OrbFollower>();
    }

    public float GetInterval(int comboIndex)
    {
        return _shots[comboIndex].interval;
    }

    // 클릭 1회마다 빛 마나를 PlayerBasicStatusSO.LightBasicManaCost만큼 쓴다(0이면 마나 없이도 공격한다).
    public bool TryPayCost()
    {
        return _status.TryConsumeMana(PlayerMode.Light, _status.BasicStatus.LightBasicManaCost);
    }

    public void Execute(int comboIndex, float attackPower)
    {
        Shot shot = _shots[comboIndex];
        Collider target = FindTarget();
        TargetSelected?.Invoke(target);
        float damage = attackPower * shot.damageRate;

        // 증강 "광탄 증식"으로 클릭마다 광탄이 늘어난다.
        int extraCount = Mathf.RoundToInt(_status.Augmentation.GetValue(AugmentationStatType.MissileExtraCount));
        int missileCount = Mathf.Max(1, _missileCount + extraCount);

        // 코루틴이 끊기거나 시간 배율의 영향을 받아 발사체가 빠지는 일이 없도록, 한 번에 모두 만들고
        // 발 사이 간격은 각 발사체가 스스로 기다린다.
        for (int i = 0; i < missileCount; i++)
        {
            FireMissile(shot, target, damage, i, missileCount);
        }

        // 빛 기본공격은 반대 모드인 어둠 마나를 채운다(6-2 마나). 광탄 증식의 추가 탄은 따로 채우지 않는다.
        _status.AddMana(PlayerMode.Dark, _status.BasicStatus.LightBasicDarkManaGain);

        if (comboIndex < _shotSfxKeys.Length && !string.IsNullOrEmpty(_shotSfxKeys[comboIndex]))
        {
            SoundManager.PlaySfx(_shotSfxKeys[comboIndex]);
            SoundManager.PlaySfx("PlayerLightBasicDoubling");
        }
    }

    private void FireMissile(Shot shot, Collider target, float damage, int missileIndex, int missileCount)
    {
        Vector3 start = Origin;
        Vector3 end = target != null ? target.bounds.center : start + _aim.GetAimDirection(start) * _noTargetDistance;
        Vector3 direction = (end - start).normalized;

        // 광탄을 좌·중·우로 벌린다. 한 발이면 가운데로 나간다.
        float side = missileCount > 1 ? missileIndex / (missileCount - 1f) * 2f - 1f : 0f;
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        Vector3 control = start + direction * _controlForward + right * (side * shot.spread) + Vector3.up * _controlUp;

        LightMissile missile = Instantiate(_missilePrefab, start, Quaternion.identity);
        missile.transform.localScale *= shot.sizeScale;
        // 빛 스택은 클릭당 한 번만 오르므로 첫 발에만 싣는다.
        int lightStack = missileIndex == 0 ? shot.lightStack : 0;
        missile.Launch(start, control, end, target, damage, lightStack, gameObject, missileIndex * _missileInterval);

        // 증강 "광휘 연쇄": 명중한 광탄이 주변의 다른 적에게 튕긴다. 광탄 증식의 추가 탄도 기본 공격 투사체라 같이 튕긴다.
        int bounceCount = Mathf.RoundToInt(_status.Augmentation.GetValue(AugmentationStatType.MissileBounceCount));
        if (bounceCount > 0)
        {
            missile.SetBounce(_missilePrefab, bounceCount,
                _status.Augmentation.GetValue(AugmentationStatType.MissileBounceDamageMultiplier));
        }
    }


    /// <summary>
    /// 증강 "여명": 플레이어 위치에서 광탄 count발을 플레이어 주위로 고르게 퍼뜨려 쏘고,
    /// 모두 플레이어와 가장 가까운 적 1명을 베지어 곡선으로 쫓게 한다.
    /// 마나를 쓰거나 채우지 않는다(6-2 마나: 증강이 만드는 추가 공격).
    /// _targetRange 안에 적이 없으면 쏘지 않고 false를 돌려준다.
    /// </summary>
    public bool FireDawn(int count)
    {
        LightMissile prefab = _dawnMissilePrefab != null ? _dawnMissilePrefab : _missilePrefab;
        if (count <= 0 || prefab == null)
        {
            return false;
        }

        Collider target = FindNearestTarget();
        if (target == null)
        {
            return false;
        }

        Vector3 start = transform.position + Vector3.up * _dawnSpawnHeight;
        float damage = _status.AttackPower * _dawnDamageRate;
        Vector3 toTarget = target.bounds.center - start;
        toTarget.y = 0f;
        float baseAngle = toTarget.sqrMagnitude > 0.0001f
            ? Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg
            : transform.eulerAngles.y;

        for (int i = 0; i < count; i++)
        {
            // 대상 방향을 기준으로 360도를 고르게 나눠 사방으로 퍼졌다가 대상에게 모인다.
            Vector3 radial = Quaternion.Euler(0f, baseAngle + 360f * i / count, 0f) * Vector3.forward;
            Vector3 control = start + radial * _dawnSpread + Vector3.up * _dawnControlUp;

            LightMissile missile = Instantiate(prefab, start, Quaternion.identity);
            // 빛 스택은 여명 한 번에 한 번만 오르도록 첫 발에만 싣는다.
            int lightStack = i == 0 ? _dawnLightStack : 0;
            missile.Launch(start, control, target.bounds.center, target, damage, lightStack, gameObject,
                i * _missileInterval);
        }

        return true;
    }

    // 플레이어와 가장 가까운 적. 플레이어에서 _targetRange 안에 있어야 한다.
    private Collider FindNearestTarget()
    {
        DamageableFinder.OverlapSphere(transform.position, _targetRange, ~0, transform, _hits);

        Collider best = null;
        float bestDistance = float.PositiveInfinity;
        foreach (DamageableHit hit in _hits)
        {
            float distance = (hit.Collider.bounds.center - transform.position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = hit.Collider;
            }
        }

        return best;
    }

    // 십자선에 가장 가까운 적. 플레이어에서 _targetRange 안, 카메라 정면에서 _maxAimAngle 안에 있어야 한다.
    private Collider FindTarget()
    {
        Transform cameraTransform = _aim.CameraTransform;
        DamageableFinder.OverlapSphere(transform.position, _targetRange, ~0, transform, _hits, distinct: false);

        Collider best = null;
        float bestAngle = _maxAimAngle;
        foreach (DamageableHit hit in _hits)
        {
            Collider collider = hit.Collider;
            Vector3 toTarget = collider.bounds.center - cameraTransform.position;
            float angle = Vector3.Angle(cameraTransform.forward, toTarget);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                best = collider;
            }
        }

        return best;
    }
}