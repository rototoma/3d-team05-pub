using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 어둠 모드 우클릭 강공격: 돌진. 누른 순간의 조준점 방향(3D, 위아래 성분 제한)으로 짧은 시간 안에 직선 이동하며
/// 경로에 닿은 적을 한 번씩 벤다. 처음에 빠르고 끝에 느려지는 이동이고, 돌진 중에는 무적이며 몬스터를 통과한다.
/// 충전 횟수·충전 시간은 없고, 쓸 때마다 어둠 마나를 정해진 양만큼 쓴다. 마나가 그만큼 있으면 바로 다시 쓸 수 있다(6-2 마나).
/// 수치는 기획 문서(플레이어 조작 & 전투) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerAim), typeof(PlayerModeController))]
[RequireComponent(typeof(PlayerStatus), typeof(PlayerMovement), typeof(PlayerDodge))]
public class DarkStrongAttack : MonoBehaviour
{
    private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");

    private const int HitBufferSize = 32;

    // 위로 너무 수직이 되지 않도록 방향의 위아래 성분을 제한한다.
    private const float MinDirectionY = -0.7f;
    private const float MaxDirectionY = 0.45f;

    [Header("Camera")]
    [Tooltip("돌진 시작 순간 흔들림 세기(m)")]
    [SerializeField] private float _cameraShakeAmplitude = 0.2f;
    [SerializeField] private float _cameraShakeDuration = 0.4f;
    [Tooltip("돌진 시작 순간 FOV 변화(도). 양수 = 줌아웃, 음수 = 줌인")]
    [SerializeField] private float _cameraPunchFov = 16f;
    [SerializeField] private float _cameraPunchDuration = 0.4f;

    [Header("Dash")]
    [SerializeField] private float _distance = 16.2f;
    [SerializeField] private float _duration = 0.22f;
    [SerializeField] private float _chestHeight = 1f;

    [Header("Hit")]
    [Tooltip("이동 경로에서 이 거리 안(적 콜라이더 표면 기준)의 적이 맞는다.")]
    [SerializeField]
    private float _hitRadius = 0.7f;
    [SerializeField] private float _damageRate = 1.6f;
    [SerializeField] private float _stunDuration = 1.5f;

    [Header("Invincible")]
    [SerializeField] private float _extraInvincibleTime = 0.06f;

    [Header("VFX")]
    [Tooltip("돌진 잔상·꼬리·속도선 이펙트. 비우면 플레이어에서 찾는다.")]
    [SerializeField]
    private DarkDashVFX _dashVfx;

    [Header("Afterimage (증강 그림자 잔상)")]
    [Tooltip("돌진 자세를 본뜬 단색 실루엣 프리팹(ShadowAfterimage.prefab). 비우면 판정만 한다")]
    [SerializeField]
    private ShadowAfterimage _afterimagePrefab;
    [Tooltip("잔상이 돌진을 마친 뒤 투명해지며 사라지는 시간(초)")]
    [SerializeField]
    private float _afterimageFadeTime = 0.15f;

    [Header("Animation")]
    [Tooltip("돌진 중 앞으로 숙이는 각도. 모델(Animator 아래 메시 루트)을 발 기준으로 기울인다.")]
    [SerializeField]
    private float _leanAngle = 25f;
    [SerializeField] private float _leanSpeed = 240f;
    [Tooltip("기울일 모델 루트. 비우면 Animator 아래 첫 번째 SkinnedMeshRenderer의 최상위 자식을 쓴다.")]
    [SerializeField]
    private Transform _visual;

    [Header("Sound")]
    [Tooltip("돌진을 시작할 때 재생할 기합 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _humSfxKey = "PlayerHuk";
    [Tooltip("돌진을 시작할 때 재생할 돌진 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _dashSfxKey = "PlayerDarkStrong";

    private readonly RaycastHit[] _hitBuffer = new RaycastHit[HitBufferSize];
    private readonly Collider[] _overlapBuffer = new Collider[HitBufferSize];
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    // 돌진 중 통과하도록 충돌을 꺼 둔 콜라이더. 돌진이 끝나면 되돌린다.
    private readonly List<Collider> _ignoredColliders = new List<Collider>();

    private CharacterController _controller;
    private PlayerAim _aim;
    private PlayerModeController _mode;
    private PlayerStatus _status;
    private PlayerMovement _movement;
    private PlayerDodge _dodge;
    private DarkUltimateAttack _ultimate;
    private InputAction _dashAction;
    private Animator _animator;
    private float _currentLean;

    private bool _isInputArmed;

    private bool _isDashing;
    private float _elapsed;
    private float _previousProgress;
    private Vector3 _direction;
    private float _damage;
    // 이번 돌진에서 지금까지 채운 빛 마나
    private float _lightManaGained;
    // 증강 "그림자 가속" 버프가 걸려 있는지와 끝나는 시각
    private bool _isShadowAccelerating;
    private float _shadowAccelerationEndTime;
    private float _dashDistance;
    private Vector3 _dashStart;
    // 돌진을 시작할 때 플레이어가 보던 방향. 그림자 잔상이 같은 방향을 보며 출발한다.
    private Quaternion _dashStartRotation;
    // 아직 돌진을 마치지 않은 잔상. 돌진이 끊기면(Interrupt·비활성화) 바로 지운다.
    private readonly List<ShadowAfterimage> _afterimages = new List<ShadowAfterimage>();

    public bool IsDashing => _isDashing;
    /// <summary>돌진 1회에 쓰는 어둠 마나</summary>
    public float ManaCost => _status != null ? _status.BasicStatus.DarkDashManaCost : 0f;

    // 아래 둘은 충전식이던 때의 UI(PlayerHUD)가 아직 읽고 있어 남겨 둔 값이다. UI가 마나 기준으로 바뀌면 지운다.
    /// <summary>지금 돌진할 마나가 있으면 1, 없으면 0. 충전 횟수는 더 이상 없다.</summary>
    public int Charges => _status != null && _status.HasMana(PlayerMode.Dark, ManaCost) ? 1 : 0;
    /// <summary>충전 횟수는 더 이상 없으므로 항상 1</summary>
    public int MaxCharges => 1;

    /// <summary>증강 "그림자 가속"이 걸려 있는 동안 기본공격 속도 증가율(0.15 = +15%). 걸려 있지 않으면 0</summary>
    public float ShadowAccelerationAttackSpeedRate => _isShadowAccelerating
        ? _status.Augmentation.GetValue(AugmentationStatType.ShadowAccelerationBasicAttackSpeedRate)
        : 0f;

    // 심연의 검: 어둠 기술 범위 증가율을 돌진·잔상의 타격 판정 반경에 반영한다.
    private float HitRadius => _hitRadius * (1f + _status.Augmentation.GetValue(AugmentationStatType.SwordRangeRate));

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _aim = GetComponent<PlayerAim>();
        _mode = GetComponent<PlayerModeController>();
        _status = GetComponent<PlayerStatus>();
        _movement = GetComponent<PlayerMovement>();
        _dodge = GetComponent<PlayerDodge>();
        _ultimate = GetComponent<DarkUltimateAttack>();
        _animator = GetComponent<Animator>();
        if (_visual == null)
        {
            SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null)
            {
                _visual = skin.transform;
                while (_visual.parent != null && _visual.parent != transform)
                {
                    _visual = _visual.parent;
                }
            }
        }

        if (_dashVfx == null)
        {
            _dashVfx = GetComponentInChildren<DarkDashVFX>(true);
        }

        _dashAction = new InputAction("DarkStrongAttack", InputActionType.Button, "<Mouse>/rightButton");
    }

    private void OnEnable()
    {
        _dashAction.Enable();
    }

    private void OnDisable()
    {
        _dashAction.Disable();
        if (_isDashing)
        {
            EndDash();
        }

        _currentLean = 0f;
        ApplyLean();
        StopShadowAcceleration();
        // 비활성화되면 코루틴도 멈추므로 돌던 잔상을 같이 지운다.
        ClearAfterimages();
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 부른다. 돌진을 그 자리에서 끝내고(잔상·그림자 가속은 남기지 않음),
    /// 남아 있는 그림자 잔상과 그림자 가속 버프도 없앤다. 숙인 몸은 바로 편다.
    /// 돌진 때 받은 무적은 남은 시간만큼 그대로 유지된다.
    /// </summary>
    public void Interrupt()
    {
        if (_isDashing)
        {
            EndDash();
        }

        StopAllCoroutines();
        ClearAfterimages();
        StopShadowAcceleration();
        _currentLean = 0f;
        ApplyLean();
        _isInputArmed = false;
    }

    private void OnDestroy()
    {
        _dashAction.Dispose();
    }

    private void Update()
    {
        UpdateLean();

        if (_isShadowAccelerating && Time.time >= _shadowAccelerationEndTime)
        {
            StopShadowAcceleration();
        }

        if (_isDashing)
        {
            UpdateDash();
            return;
        }

        // 커서가 풀린 상태의 클릭은 카메라가 커서를 다시 잠그는 데 쓰이므로 스킬 입력으로 보지 않는다.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        // 증강을 고르는 동안에는 돌진하지 않고, 끝난 뒤 버튼을 한 번 뗀 다음부터 다시 받는다.
        if (PlayerManager.IsInputBlocked)
        {
            _isInputArmed = false;
            return;
        }

        // 시작할 때 이미 눌려 있던 버튼은 무시한다. 한 번 떼어진 다음 프레임부터 입력을 받는다.
        if (!_isInputArmed)
        {
            _isInputArmed = !_dashAction.IsPressed();
            return;
        }

        bool isVanished = _ultimate != null && _ultimate.IsActive;
        bool canDash = _mode.CurrentMode == PlayerMode.Dark && !_dodge.IsDodging && !isVanished;
        // 마나는 다른 조건을 모두 통과하고 실제로 돌진할 때만 쓴다.
        if (canDash && _dashAction.WasPressedThisFrame())
        {
            if (_status.TryConsumeMana(PlayerMode.Dark, ManaCost))
            {
                StartDash();
            }
            else if (PlayerManager.Instance != null)
            {
                PlayerManager.Instance.OnAttackFailedNoMana(PlayerMode.Dark);
            }
        }
    }

    private void StartDash()
    {
        Vector3 chest = ChestPosition();
        _direction = GetDashDirection(chest);

        // 증강 "심연 질주"는 돌진 거리를, "심연의 검"은 어둠 기술 피해를 늘린다.
        _dashDistance = _distance * (1f + _status.Augmentation.GetValue(AugmentationStatType.DashDistanceRate));
        _damage = _status.AttackPower * _damageRate
            * (1f + _status.Augmentation.GetValue(AugmentationStatType.SwordDamageRate));
        _dashStart = chest;
        _dashStartRotation = transform.rotation;

        _isDashing = true;
        _elapsed = 0f;
        _previousProgress = 0f;
        _hitTargets.Clear();
        _lightManaGained = 0f;

        _movement.IsLocked = true;
        _animator.SetBool(IsDashingHash, true);
        _status.GrantInvincibility(_duration + _extraInvincibleTime);

        // 시작 위치에 이미 겹쳐 있는 적은 스윕에 잡히지 않으므로 먼저 처리한다.
        IgnoreOverlapping(chest);
        HitOverlapping(chest);

        if (_dashVfx != null)
        {
            _dashVfx.Play(_direction);
        }

        PlayerVoice.Play(_humSfxKey);

        if (!string.IsNullOrEmpty(_dashSfxKey))
        {
            SoundManager.PlaySfx(_dashSfxKey);
        }

        // 속도감: 짧게 흔들리며 시야가 살짝 넓어졌다가 돌아온다.
        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_cameraShakeAmplitude, _cameraShakeDuration);
            cameraController.Punch(_cameraPunchFov, _cameraPunchDuration);
        }
    }

    private void UpdateDash()
    {
        _elapsed += Time.deltaTime;
        float time = Mathf.Clamp01(_elapsed / _duration);

        // 처음에 빠르고 끝에 느려지는 이동. 이번 프레임에 가야 할 몫만 나눠서 옮긴다.
        float progress = 1f - (1f - time) * (1f - time);
        float step = (progress - _previousProgress) * _dashDistance;
        _previousProgress = progress;

        Vector3 previous = ChestPosition();

        // 이번 프레임에 지나갈 구간의 적은 막히지 않도록 미리 충돌을 끈다.
        IgnoreAlongPath(previous, previous + _direction * step);
        _controller.Move(_direction * step);
        Vector3 current = ChestPosition();

        HitAlongPath(previous, current);

        if (time >= 1f)
        {
            EndDash();
            StartAfterimage(_dashStart, current);
            StartShadowAcceleration();
        }
    }

    // 증강 "그림자 가속": 돌진이 끝나면 정해진 시간 동안 이동속도·기본공격 속도가 오른다. 명중 여부와 관계없다.
    // 버프가 남아 있을 때 다시 돌진을 끝내면 지속시간을 처음부터 다시 센다(겹쳐서 늘어나지 않는다).
    private void StartShadowAcceleration()
    {
        PlayerAugmentation augmentation = _status.Augmentation;
        float duration = augmentation.GetValue(AugmentationStatType.ShadowAccelerationDuration);
        if (duration <= 0f) return;

        _isShadowAccelerating = true;
        _shadowAccelerationEndTime = Time.time + duration;
        _status.SetMoveSpeedBuff(augmentation.GetValue(AugmentationStatType.ShadowAccelerationMoveSpeedRate));
    }

    private void StopShadowAcceleration()
    {
        if (!_isShadowAccelerating) return;

        _isShadowAccelerating = false;
        _status.SetMoveSpeedBuff(0f);
    }

    // 증강 "그림자 잔상": 돌진이 끝나고 정해진 시간 뒤 잔상이 같은 경로를 같은 속도로 다시 돌진하며,
    // 경로에 닿은 적을 한 번씩 벤다. 피해는 이번 돌진 피해 × 배수이며 어둠 공격이라 빛 폭발을 일으킨다.
    // 증강이 만든 추가 공격이라 빛 마나를 채우지 않고(6-2 마나), 기획에 없어 적을 멈추지도 않는다.
    private void StartAfterimage(Vector3 start, Vector3 end)
    {
        PlayerAugmentation augmentation = _status.Augmentation;
        float damageMultiplier = augmentation.GetValue(AugmentationStatType.AfterimageDashDamageMultiplier);
        if (damageMultiplier <= 0f)
        {
            return;
        }

        float delay = augmentation.GetValue(AugmentationStatType.AfterimageDashDelay);
        float damage = _damage * damageMultiplier;

        StartCoroutine(AfterimageRoutine(start, end, _direction, _dashStartRotation, damage, delay));
    }

    private IEnumerator AfterimageRoutine(Vector3 start, Vector3 end, Vector3 direction, Quaternion rotation,
        float damage, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        // 잔상이 여러 개 겹쳐 돌 수 있으므로 코루틴마다 따로 둔다.
        List<DamageableHit> hits = new List<DamageableHit>();
        HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

        // 프리팹의 원점은 플레이어 발밑이므로, 가슴 높이로 계산한 경로에서 그만큼 내려 둔다.
        Vector3 footOffset = Vector3.down * _chestHeight;
        ShadowAfterimage afterimage = null;
        if (_afterimagePrefab != null)
        {
            afterimage = Instantiate(_afterimagePrefab, start + footOffset, rotation);
            _afterimages.Add(afterimage);
        }

        float elapsed = 0f;
        Vector3 previous = start;
        while (true)
        {
            elapsed += Time.deltaTime;
            float time = Mathf.Clamp01(elapsed / _duration);
            // 플레이어 돌진과 같은 움직임: 처음에 빠르고 끝에 느려진다.
            float progress = 1f - (1f - time) * (1f - time);
            Vector3 current = Vector3.Lerp(start, end, progress);

            DamageableFinder.OverlapCapsule(previous, current, HitRadius, ~0, transform, hits);
            foreach (DamageableHit hit in hits)
            {
                if (hitTargets.Add(hit.Target))
                {
                    hit.Target.TakeDamage(new DamageInfo(damage, DamageType.Dark, attacker: gameObject,
                        hitPoint: hit.Collider.bounds.center, hitDirection: direction));
                }
            }

            if (afterimage != null)
            {
                afterimage.transform.position = current + footOffset;
            }

            previous = current;
            if (time >= 1f)
            {
                break;
            }

            yield return null;
        }

        if (afterimage != null)
        {
            _afterimages.Remove(afterimage);
            afterimage.FadeOutAndDestroy(_afterimageFadeTime);
        }
    }

    private void ClearAfterimages()
    {
        foreach (ShadowAfterimage afterimage in _afterimages)
        {
            if (afterimage != null)
            {
                Destroy(afterimage.gameObject);
            }
        }

        _afterimages.Clear();
    }

    private void EndDash()
    {
        _isDashing = false;
        _movement.IsLocked = false;
        _animator.SetBool(IsDashingHash, false);
        RestoreCollisions();

        if (_dashVfx != null)
        {
            _dashVfx.Stop();
        }
    }

    // 돌진 중에는 몸을 앞으로 숙이고, 끝나면 천천히가 아니라 빠르게 펴 준다.
    private void UpdateLean()
    {
        float target = _isDashing ? _leanAngle : 0f;
        if (Mathf.Approximately(_currentLean, target))
        {
            return;
        }

        _currentLean = Mathf.MoveTowards(_currentLean, target, _leanSpeed * Time.deltaTime);
        ApplyLean();
    }

    private void ApplyLean()
    {
        if (_visual != null)
        {
            _visual.localRotation = Quaternion.Euler(_currentLean, 0f, 0f);
        }
    }

    // 조준점 방향 그대로. 위아래 성분만 제한한다.
    private Vector3 GetDashDirection(Vector3 chest)
    {
        Vector3 direction = _aim.GetAimDirection(chest);
        direction.y = Mathf.Clamp(direction.y, MinDirectionY, MaxDirectionY);

        if (direction.sqrMagnitude < 0.0001f)
        {
            return transform.forward;
        }

        return direction.normalized;
    }

    // 이전 위치에서 현재 위치까지 가슴 높이 선분을 따라 캡슐을 훑어, 아직 맞지 않은 적에게만 피해를 준다.
    private void HitAlongPath(Vector3 previous, Vector3 current)
    {
        Vector3 segment = current - previous;
        float length = segment.magnitude;
        if (length < 0.0001f)
        {
            return;
        }

        int count = Physics.CapsuleCastNonAlloc(previous, previous, HitRadius, segment / length, _hitBuffer,
            length, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Hit(_hitBuffer[i].collider);
        }
    }

    private void HitOverlapping(Vector3 position)
    {
        int count = Physics.OverlapSphereNonAlloc(position, HitRadius, _overlapBuffer, ~0,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Hit(_overlapBuffer[i]);
        }
    }

    private void Hit(Collider collider)
    {
        if (!DamageableFinder.TryGet(collider, transform, out IDamageable target) || !_hitTargets.Add(target))
        {
            return;
        }

        DamageResult result = target.TakeDamage(new DamageInfo(_damage, DamageType.Dark, attacker: gameObject,
            hitPoint: collider.bounds.center, hitDirection: _direction));
        if (result.IsHit)
        {
            GainLightMana(target);
        }

        // 수호자·문지기는 IStunnable을 구현하지 않거나 Stun을 무시하도록
        if (target is IStunnable stunnable)
        {
            stunnable.Stun(_stunDuration);
        }

        // TODO: 연계 — 빛 폭발이 일어나면 히트스톱 [0.05초](빛 폭발 [0.085초]), 카메라 흔들림, 보라 잔상 (8번 문서)
    }

    // 적을 벤 순간 빛 마나를 채운다(6-2 마나). 한 돌진에서 같은 적은 한 번만 베이고, 수호자·문지기는 여러 명으로 센다.
    private void GainLightMana(IDamageable target)
    {
        PlayerBasicStatusSO stats = _status.BasicStatus;
        float amount = stats.DarkDashLightManaGainPerTarget * ManaGainTarget.GetWeight(target, stats.BossManaGainWeight);
        amount = Mathf.Min(amount, stats.DarkDashMaxLightManaGain - _lightManaGained);
        if (amount <= 0f) return;

        _lightManaGained += amount;
        _status.AddMana(PlayerMode.Light, amount);
    }

    // 돌진 중 적(IDamageable)은 막지 않고 통과한다. 레이어 대신 경로에서 만난 콜라이더를 개별로 충돌 무시한다.
    private void IgnoreAlongPath(Vector3 from, Vector3 to)
    {
        Vector3 segment = to - from;
        float length = segment.magnitude;
        if (length < 0.0001f)
        {
            return;
        }

        int count = Physics.CapsuleCastNonAlloc(from, from, _hitRadius, segment / length, _hitBuffer,
            length, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            IgnoreCollider(_hitBuffer[i].collider);
        }
    }

    private void IgnoreOverlapping(Vector3 position)
    {
        int count = Physics.OverlapSphereNonAlloc(position, _hitRadius, _overlapBuffer, ~0,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            IgnoreCollider(_overlapBuffer[i]);
        }
    }

    private void IgnoreCollider(Collider collider)
    {
        if (!DamageableFinder.TryGet(collider, transform, out _) || _ignoredColliders.Contains(collider))
        {
            return;
        }

        Physics.IgnoreCollision(_controller, collider, true);
        _ignoredColliders.Add(collider);
    }

    private void RestoreCollisions()
    {
        foreach (Collider collider in _ignoredColliders)
        {
            // 돌진 중 사라진 콜라이더는 건너뛴다.
            if (collider != null)
            {
                Physics.IgnoreCollision(_controller, collider, false);
            }
        }

        _ignoredColliders.Clear();
    }

    private Vector3 ChestPosition()
    {
        return transform.position + Vector3.up * _chestHeight;
    }
}
