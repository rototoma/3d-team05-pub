using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(PlayerStatus))]
public class DarkBasicAttack : MonoBehaviour, IBasicAttack
{
    [Serializable]
    private struct Swing
    {
        public float damageRate;
        public float radius;
        public float angle;
        public float interval;
        public float advance;
    }

    private Swing[] _swings =
    {
        new Swing { damageRate = 0.4f, radius = 3.3f, angle = 120f, interval = 0.3f, advance = 0.5f },
        new Swing { damageRate = 0.4f, radius = 3.2f, angle = 120f, interval = 0.3f, advance = 0.5f },
        new Swing { damageRate = 2f / 3f, radius = 3.8f, angle = 200f, interval = 0.8f, advance = 1.2f }
    };

    [SerializeField] private float _heightRange = 1.1f;
    [SerializeField] private float _chestHeight = 1f;
    [SerializeField] private float _advanceDuration = 0.1f;
    [Tooltip("2타의 판정 지연(초). 베기 이펙트가 나오는 시점(_slashSwingTimes[1] / 2)에 맞춘다.")]
    [SerializeField] private float _secondHitDelay = 0.19f;
    [SerializeField] private float _firstHitDelay = 0.12f;
    [Tooltip("3타(전신 베기)의 판정 지연(초). 베기 이펙트가 나오는 시점(_slashSwingTimes[2] / 2)에 맞춘다.")]
    [SerializeField] private float _lastHitDelay = 0.2f;

    [Header("Slash VFX")]
    [SerializeField] private GameObject _slashPrefab;
    [SerializeField] private float _slashLifetime = 1.5f;
    [SerializeField] private float _slashYawOffset = 90f;
    [Tooltip("삼격봉인 적용 중 베기 이펙트를 두껍게 보이도록 겹쳐 그리는 이펙트의 크기 배율(원래 이펙트 = 1). 값 1개당 1개를 더 그린다. 작을수록 띠가 안쪽으로 넓어진다.")]
    [SerializeField] private float[] _sealedSlashLayerScales = { 0.85f, 0.7f };

    [SerializeField] private float[] _slashSwingTimes = { 0.3f, 0.38f, 0.4f };
    [SerializeField] private float _slashMaxWait = 1f;

    [Header("Movement")]
    [Tooltip("3타(전신 베기) 애니메이션이 재생되는 동안의 이동속도 배율(평소 = 1)")]
    [SerializeField] private float _lastSwingMoveSpeedRate = 0.5f;

    [Header("Sound")]
    private string[] _swingSfxKeys = { "PlayerDarkBasicFirst", "PlayerDarkBasicSecond", "PlayerDarkBasicThird" };
    private string[] _voiceSfxKeys = { "PlayerHup", "PlayerHup", "PlayerHa" };

    private const string UpperBodyLayer = "UpperBody";
    private const string FullBodyLayer = "FullBody";
    private const string AttackStatePrefix = "DarkAttack";
    // 3타(마지막 타)는 하체까지 쓰는 전신 레이어에서 재생된다.
    private static readonly int LastSwingStateHash = Animator.StringToHash(AttackStatePrefix + "3");

    // 타마다 베기 이펙트의 크기와 기울기(정면 축 기준 회전), 위치. 공격 애니메이션의 칼끝 궤적에 맞춘 값이다.
    // 1타는 오른쪽 위 → 왼쪽 아래, 2타는 왼쪽 → 오른쪽 수평, 3타는 오른쪽 → 왼쪽으로 넓게 벤다.
    // roll이 180° 근처면 휘두르는 방향이 반대(왼쪽 → 오른쪽)가 된다. roll에 180°를 더하면 같은 기울기로 방향만 뒤집힌다.
    // speed는 이펙트 재생 속도 배율(1 = 기본, 0.5 = 2배 느림).
    // offset은 호의 중심 위치(플레이어 기준 오른쪽, 위, 앞, m)이다.
    private readonly (float scale, float roll, float speed, Vector3 offset)[] _slashStyles =
    {
        (1.72f, 35f, 1f, new Vector3(-0.2f, 1.5f, 1f)),
        (1.64f, 170f, 1f, new Vector3(0f, 1.4f, 0.6f)),
        (2.0f, -10f, 1f, new Vector3(0.1f, 1.3f, 0.5f))
    };

    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    private readonly List<DamageableHit> _hits = new List<DamageableHit>();
    private CharacterController _controller;
    private Animator _animator;
    private PlayerStatus _status;
    private PlayerMovement _movement;
    private int _fullBodyLayer = -1;
    private bool _isSlowedByLastSwing;

    /// <summary>콤보 타수. 증강 "삼격봉인"을 가지면 줄어든다.</summary>
    public int ComboLength
    {
        get
        {
            float sealedCount = Augmentation.GetValue(AugmentationStatType.BasicComboCount);
            return sealedCount > 0f ? Mathf.Clamp(Mathf.RoundToInt(sealedCount), 1, _swings.Length) : _swings.Length;
        }
    }

    // 휘두를 때마다 어둠 마나를 쓴다. 기본 소모량(PlayerBasicStatusSO.DarkBasicManaCost)에
    // 삼격봉인 증강의 소모량(DarkBasicAttackManaCost)을 더한다. 합이 0이면 마나 없이도 공격한다(6-2 마나).
    public bool TryPayCost()
    {
        float cost = _status.BasicStatus.DarkBasicManaCost
                     + Augmentation.GetValue(AugmentationStatType.DarkBasicAttackManaCost);
        return _status.TryConsumeMana(PlayerMode.Dark, cost);
    }

    private PlayerAugmentation Augmentation => _status.Augmentation;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _animator = GetComponent<Animator>();
        _status = GetComponent<PlayerStatus>();
        _movement = GetComponent<PlayerMovement>();
        if (_animator != null)
        {
            _fullBodyLayer = _animator.GetLayerIndex(FullBodyLayer);
        }
    }

    private void Update()
    {
        bool isLastSwingPlaying = _fullBodyLayer >= 0
                                  && TryGetStateTime(_fullBodyLayer, LastSwingStateHash, out _);
        SetLastSwingSlow(isLastSwingPlaying);
    }

    private void OnDisable()
    {
        SetLastSwingSlow(false);
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 부른다.
    /// 아직 판정이 나지 않은 베기, 베기 이펙트, 전진을 모두 취소하고 3타 감속을 푼다.
    /// </summary>
    public void Interrupt()
    {
        StopAllCoroutines();
        SetLastSwingSlow(false);
    }

    // 3타 애니메이션이 재생되는 동안만 이동속도를 줄인다.
    // 그사이 다른 스킬의 감속으로 바뀌었으면 그 감속은 풀지 않는다.
    private void SetLastSwingSlow(bool isSlowed)
    {
        if (_movement == null || isSlowed == _isSlowedByLastSwing) return;

        _isSlowedByLastSwing = isSlowed;
        if (isSlowed)
        {
            _movement.ApplySkillSlow(this, _lastSwingMoveSpeedRate);
        }
        else
        {
            _movement.ReleaseSkillSlow(this);
        }
    }

    public float GetInterval(int comboIndex)
    {
        // 삼격봉인: 기본 공격의 공격속도가 빨라진다(+50%면 간격 ÷ 1.5).
        float attackSpeedRate = Augmentation.GetValue(AugmentationStatType.BasicAttackSpeedRate);
        return _swings[comboIndex].interval / (1f + Mathf.Max(0f, attackSpeedRate));
    }

    public void Execute(int comboIndex, float attackPower)
    {
        Swing swing = ApplyAugment(_swings[comboIndex]);
        float damage = attackPower * swing.damageRate;

        float hitDelay = comboIndex == 0 ? _firstHitDelay
            : comboIndex == _swings.Length - 1 ? _lastHitDelay
            : _secondHitDelay;
        StartCoroutine(HitAfterDelay(swing, damage, hitDelay));
        StartCoroutine(PlaySlashAtSwing(comboIndex));
        StartCoroutine(Advance(transform.forward * swing.advance));

        // 어둠 기본공격은 반대 모드인 빛 마나를 채운다(6-2 마나).
        _status.AddMana(PlayerMode.Light, _status.BasicStatus.DarkBasicLightManaGain);
    }

    // 증강을 반영한 베기 수치. 심연의 검은 피해·범위를, 삼격봉인은 범위를 늘린다.
    private Swing ApplyAugment(Swing swing)
    {
        swing.damageRate *= 1f + Augmentation.GetValue(AugmentationStatType.SwordDamageRate);
        swing.radius *= RangeScale;
        return swing;
    }

    // 베기 범위 배율. 판정 반경과 베기 이펙트 크기에 함께 쓴다.
    private float RangeScale
    {
        get
        {
            float rangeMultiplier = Augmentation.GetValue(AugmentationStatType.BasicAttackRangeMultiplier);
            float scale = 1f + Augmentation.GetValue(AugmentationStatType.SwordRangeRate);
            return rangeMultiplier > 0f ? scale * rangeMultiplier : scale;
        }
    }

    private IEnumerator HitAfterDelay(Swing swing, float damage, float delay)
    {
        yield return new WaitForSeconds(delay);
        Hit(swing, transform.forward, damage);
    }

    // 공격 애니메이션이 칼을 휘두르는 지점(클립 재생 시간)에 도달했을 때 이펙트와 효과음을 재생한다.
    // 다음 타가 먼저 들어와 애니메이션이 끊기면 휘두르지 않은 것이므로 재생하지 않는다.
    private IEnumerator PlaySlashAtSwing(int comboIndex)
    {
        if (_animator == null)
        {
            yield break;
        }

        // 3타(마지막 타)는 하체까지 쓰는 전신 레이어에서 재생된다.
        int layer = _animator.GetLayerIndex(comboIndex == _swings.Length - 1 ? FullBodyLayer : UpperBodyLayer);
        int stateHash = Animator.StringToHash(AttackStatePrefix + (comboIndex + 1));
        float swingTime = _slashSwingTimes[Mathf.Clamp(comboIndex, 0, _slashSwingTimes.Length - 1)];
        float giveUpAt = Time.time + _slashMaxWait;
        bool hasEntered = false;

        while (Time.time < giveUpAt)
        {
            yield return null;

            if (TryGetStateTime(layer, stateHash, out float stateTime))
            {
                hasEntered = true;
                if (stateTime >= swingTime / 2)
                {
                    PlaySlash(comboIndex);
                    PlaySwingSfx(comboIndex);
                    yield break;
                }
            }
            else if (hasEntered)
            {
                yield break;
            }
        }
    }

    // 해당 상태가 현재(또는 전환 중인 다음) 상태일 때 그 상태의 재생 시간(초)을 돌려준다.
    private bool TryGetStateTime(int layer, int stateHash, out float stateTime)
    {
        AnimatorStateInfo info = _animator.IsInTransition(layer)
            ? _animator.GetNextAnimatorStateInfo(layer)
            : _animator.GetCurrentAnimatorStateInfo(layer);

        stateTime = info.length * info.normalizedTime;
        return info.shortNameHash == stateHash;
    }

    private void PlaySwingSfx(int comboIndex)
    {
        if (comboIndex >= 0 && comboIndex < _voiceSfxKeys.Length)
        {
            PlayerVoice.Play(_voiceSfxKeys[comboIndex]);
        }

        if (comboIndex < 0 || comboIndex >= _swingSfxKeys.Length) return;
        if (string.IsNullOrEmpty(_swingSfxKeys[comboIndex])) return;

        SoundManager.PlaySfx(_swingSfxKeys[comboIndex]);
    }

    // 플레이어 정면 가슴 높이에서 베기 이펙트를 재생한다.
    private void PlaySlash(int comboIndex)
    {
        if (_slashPrefab == null)
        {
            return;
        }

        (float scale, float roll, float speed, Vector3 offset) style =
            _slashStyles[Mathf.Clamp(comboIndex, 0, _slashStyles.Length - 1)];

        Quaternion look = Quaternion.LookRotation(transform.forward);
        Quaternion facing = look * Quaternion.Euler(0f, _slashYawOffset, 0f);
        Quaternion tilt = Quaternion.AngleAxis(style.roll, transform.forward);
        Vector3 position = transform.position + look * style.offset;
        float scale = style.scale * RangeScale;

        SpawnSlash(position, tilt * facing, scale, style.speed, isLayer: false);

        // 삼격봉인: 이펙트는 고리 모양이라 크기만 키우면 띠도 같은 비율로 커져 얇아 보인다.
        // 같은 중심에 조금 작은 이펙트를 겹쳐 띠가 안쪽으로 넓어지게(두껍게) 그린다.
        if (Augmentation.GetValue(AugmentationStatType.BasicAttackRangeMultiplier) > 0f)
        {
            foreach (float layerScale in _sealedSlashLayerScales)
            {
                SpawnSlash(position, tilt * facing, scale * layerScale, style.speed, isLayer: true);
            }
        }
    }

    // 베기 이펙트 1개를 만들어 재생한다. 겹쳐 그리는 이펙트(isLayer)는 조명이 겹쳐 밝아지지 않도록 조명을 끈다.
    private void SpawnSlash(Vector3 position, Quaternion rotation, float scale, float speed, bool isLayer)
    {
        GameObject slash = Instantiate(_slashPrefab, position, rotation);
        slash.transform.localScale = Vector3.one * scale;
        foreach (ParticleSystem particle in slash.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particle.main;
            main.simulationSpeed *= speed;
        }

        if (isLayer)
        {
            foreach (Light slashLight in slash.GetComponentsInChildren<Light>(true))
            {
                slashLight.enabled = false;
            }
        }

        slash.GetComponent<ParticleSystem>()?.Play(true);
        Destroy(slash, _slashLifetime / speed);
    }

    private void Hit(Swing swing, Vector3 forward, float damage)
    {
        Vector3 origin = transform.position + Vector3.up * _chestHeight;
        // 콜라이더마다 부채꼴을 따로 판정하므로 distinct를 끈다. 같은 적은 _hitTargets로 한 번만 때린다.
        DamageableFinder.OverlapSphere(origin, swing.radius, ~0, transform, _hits, distinct: false);

        _hitTargets.Clear();
        foreach (DamageableHit hit in _hits)
        {
            IDamageable target = hit.Target;
            Collider collider = hit.Collider;
            if (_hitTargets.Contains(target) || !IsInSector(collider, origin, forward, swing))
            {
                continue;
            }

            _hitTargets.Add(target);
            target.TakeDamage(new DamageInfo(damage, DamageType.Dark, attacker: gameObject,
                hitPoint: collider.bounds.center, hitDirection: forward));
        }
    }

    // 수평 거리·각도가 부채꼴 안이고, 높이 차가 허용 범위(+적 크기) 안이면 맞은 것으로 본다.
    private bool IsInSector(Collider collider, Vector3 origin, Vector3 forward, Swing swing)
    {
        Bounds bounds = collider.bounds;
        if (Mathf.Abs(bounds.center.y - origin.y) > _heightRange + bounds.extents.y)
        {
            return false;
        }

        Vector3 toTarget = collider.ClosestPoint(origin) - origin;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < Mathf.Epsilon)
        {
            return true;
        }

        return toTarget.magnitude <= swing.radius && Vector3.Angle(forward, toTarget) <= swing.angle * 0.5f;
    }

    private IEnumerator Advance(Vector3 offset)
    {
        float elapsed = 0f;
        while (elapsed < _advanceDuration)
        {
            float step = Mathf.Min(Time.deltaTime, _advanceDuration - elapsed);
            _controller.Move(offset * (step / _advanceDuration));
            elapsed += step;
            yield return null;
        }
    }
}