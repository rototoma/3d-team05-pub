using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// 빛 모드 Q 궤도 광선. 조준점에 반경이 큰 빛기둥을 세우고, 기둥은 시전 순간의 조준 방향(수평)으로 천천히 전진한다.
/// 기둥 안의 적은 일정 간격으로 빛 피해를 받고(2번에 1번 빛 스택 +1), 플레이어는 주는 피해가 늘어난다.
/// 다시 쓰면 이전 기둥은 사라지고, 쿨타임은 모드와 상관없이 계속 흐른다.
/// 수치는 기획 문서(플레이어 조작 & 전투) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(PlayerAim), typeof(PlayerModeController), typeof(PlayerStatus))]
[RequireComponent(typeof(PlayerMovement), typeof(PlayerDodge))]
public class LightOrbitalBeam : MonoBehaviour
{
    // 같은 적에게 피해가 이만큼 들어갈 때마다 빛 스택 +1
    private const int HitsPerStack = 2;
    // 기둥 몸통이 바닥 아래로 내려가는 깊이(m). 경사진 곳에서도 발밑 적이 맞도록 한다.
    private const float PillarDepth = 1f;
    private const float NavMeshSampleDistance = 2f;

    private static readonly int OrbitalCastHash = Animator.StringToHash("OrbitalCast");

    private Coroutine _aftermathRoutine;

    [Header("Camera - 1. Cast Start (Q 입력)")]
    [Tooltip("시전을 시작하는 순간 흔들림 세기(m)")]
    [SerializeField] private float _castShakeAmplitude = 0.04f;
    [SerializeField] private float _castShakeDuration = 0.2f;
    [Tooltip("시전을 시작하는 순간 FOV 변화(도). 음수 = 줌인")]
    [SerializeField] private float _castPunchFov = -3f;
    [SerializeField] private float _castPunchDuration = 0.4f;

    [Header("Camera - 2. Pillar Spawn (기둥 생성)")]
    [Tooltip("기둥이 내리꽂히는 순간 흔들림 세기(m)")]
    [SerializeField] private float _slamShakeAmplitude = 0.18f;
    [SerializeField] private float _slamShakeDuration = 0.3f;

    [Header("Camera - 3. Pillar Aftermath (기둥 생성 직후 잔여 흔들림)")]
    [Tooltip("기둥 생성 직후 시작하는 흔들림 세기(m). 지속 시간 동안 0으로 줄어든다")]
    [SerializeField] private float _aftermathShake = 0.04f;
    [SerializeField] private float _aftermathDuration = 1f;

    [Header("Cast")]
    [SerializeField] private float _cooldown = 8f;
    // 조준점이 플레이어에게서 이 범위 안일 때만 그 자리에 세운다. 벗어나면 플레이어 앞 _fallbackDistance에 세운다.
    [SerializeField] private float _minCastDistance = 2.5f;
    [SerializeField] private float _maxCastDistance = 14f;
    [SerializeField] private float _fallbackDistance = 6f;

    [Header("Animation")]
    // 시전 애니메이션(Light_OrbitalCast, 60fps)에서 손이 바닥에 닿는 44프레임(약 0.73초)에 기둥이 나타난다.
    [SerializeField] private float _slamDelay = 44f / 60f;
    // 시전 애니메이션 전체 길이(초, 60fps 65프레임). 이 동안 이동이 느려진다. _slamDelay보다 길어야 한다.
    [SerializeField] private float _castAnimationTime = 65f / 60f;
    // 손을 머리 위로 든 10프레임부터 바닥에 내리꽂는 순간까지, 오브가 발광하며 떨린다. 이펙트를 비우면 떨림만 한다.
    [SerializeField] private GameObject _orbChargeVfx;
    [SerializeField] private float _chargeStartDelay = 10f / 60f;
    // 오브가 떨리는 폭(m)
    [SerializeField] private float _chargeShakeAmplitude = 0.04f;
    // 오브를 바닥에 내리꽂는 순간(_slamDelay) 플레이어 몸이 빛나고 빛 입자가 감싸는 이펙트. 비워 두면 같은 오브젝트에서 찾는다.
    [SerializeField] private LightCastVFX _castVfx;
    // 시전 애니메이션 동안의 이동속도 배율(일반 상태 = 1). 1이면 느려지지 않는다.
    [SerializeField] private float _castMoveSpeedRate = 0.1f;

    [Header("Push (시전 중 마법진이 주변 몬스터를 밀어냄)")]
    // 시전 애니메이션(Light_OrbitalCast) 동안 몸에서 떠오르는 마법진. 플레이어의 자식으로 붙는다. 비우면 밀어내기만 한다.
    [SerializeField] private GameObject _pushCircleVfx;
    // 마법진이 유지되며 몬스터를 미는 시간(초). 시전 애니메이션 전체 길이(60fps 65프레임)와 같다.
    [SerializeField] private float _pushDuration = 65f / 60f;
    // 미는 반경(m)
    [SerializeField] private float _pushRadius = 5f;
    // 플레이어 바로 옆에서 미는 속도(m/s). 반경 끝으로 갈수록 _pushEdgeRate 배까지 줄어든다.
    [SerializeField] private float _pushSpeed = 8f;
    [SerializeField, Range(0f, 1f)] private float _pushEdgeRate = 0.3f;
    [SerializeField] private LayerMask _pushMask = ~0;

    [Header("Sound")]
    [Tooltip("Q를 눌러 시전할 때 한 번 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _castSfxKey = "PlayerLightUlti";
    [Tooltip("Q를 눌러 시전할 때 재생할 기합 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _castVoiceSfxKey = "PlayerHuk";
    [Tooltip("거대 빛기둥이 스폰되는 순간 한 번 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _pillarSpawnSfxKey = "PlayerLightUltiSpawn";
    [Tooltip("빛기둥이 남아 있는 동안 반복 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _pillarLoopSfxKey = "PlayerLightUltiLoop";
    [Tooltip("빛기둥이 남아 있는 동안 위 반복음과 함께 겹쳐 반복 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _pillarLoopLayerSfxKey = "PlayerLightUltiLoopDoubling";

    [Header("Pillar")]
    [SerializeField] private float _radius = 4.68f;
    // 기둥 높이(m). 이 높이까지의 적이 판정에 들어온다.
    [SerializeField] private float _height = 8f;
    // 기둥이 최대 반경까지 펼쳐지는 데 걸리는 시간(초)
    [SerializeField] private float _expandTime = 0.35f;
    [SerializeField] private float _duration = 6f;
    [SerializeField] private float _moveSpeed = 3.5f;
    [SerializeField] private bool _stopAtNavMeshEdge = true;
    [SerializeField] private LayerMask _hitMask = ~0;
    [SerializeField] private LayerMask _groundMask = ~0;

    [Header("Enemy")]
    [SerializeField] private float _tickInterval = 0.25f;
    [SerializeField] private float _damageRate = 0.5f;

    [Header("Player")]
    // 기둥 안에 있는 동안 주는 피해 증가율(0.3 = +30%)
    [SerializeField] private float _damageBonusRate = 0.3f;
    // 기둥을 벗어난 뒤에도 피해 증가가 유지되는 시간(초)
    [SerializeField] private float _bonusLingerTime = 0.4f;

    [Header("Effect")]
    // 빛기둥 이펙트. 프리팹은 _vfxReferenceRadius 반경 기준으로 만든 것으로 보고 반경에 맞춰 가로 크기를 바꾼다.
    // 비워 두면 반투명 원통으로 대신한다.
    [SerializeField] private GameObject _pillarVfx;
    [SerializeField] private float _vfxReferenceRadius = 3.6f;
    [SerializeField] private Color _fallbackColor = new Color(1f, 0.85f, 0.3f, 0.35f);

    [Header("Slow Motion")]
    [Tooltip("Q를 눌러 시전한 직후 시간 배율 곡선. 가로축 0~1은 진행률, 세로축은 배율. 기본값은 0.1 × 10^x 지수 곡선")]
    [SerializeField] private AnimationCurve _slowMotionCurve = UltimateSlowMotionCurve.CreateExponentialRecovery();
    [Tooltip("시간 배율이 1로 돌아오기까지 걸리는 실제 시간(초)")]
    [SerializeField] private float _slowMotionDuration = 0.7f;

    private readonly List<DamageableHit> _hits = new List<DamageableHit>();
    private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();
    // 적마다 피격 이펙트를 띄울 위치(콜라이더 중심). DamageInfo에 실어 보낸다.
    private readonly Dictionary<IDamageable, Vector3> _hitPoints = new Dictionary<IDamageable, Vector3>();
    private readonly Dictionary<IDamageable, int> _hitCounts = new Dictionary<IDamageable, int>();

    private PlayerAim _aim;
    private PlayerModeController _mode;
    private PlayerStatus _status;
    private PlayerMovement _movement;
    private PlayerDodge _dodge;
    private Animator _animator;
    private InputAction _castAction;

    private bool _isCasting;
    private bool _pillarSpawned;
    private float _pushTimer;
    private bool _chargeStarted;
    private OrbFollower _orb;
    private LightOrbChargeVFX _chargeVfx;
    private float _castTimer;
    private LightStrongAttack _strongAttack;
    private Vector3 _pendingCenter;
    private Vector3 _pendingDirection;

    private bool _isActive;
    private Vector3 _center;
    private Vector3 _moveDirection;
    private float _age;
    private float _tickTimer;
    private bool _canClampToNavMesh;
    private bool _isBlocked;
    private float _currentRadius;
    private float _lastInsideTime = float.NegativeInfinity;
    private bool _isCoolingDown;
    private int _lightStacksPerHit;
    private GameObject _vfxInstance;
    private bool _isFallbackVfx;
    private TimeScaleHandle _slowMotionHandle;

    /// <summary>빛기둥이 서 있는 동안 true</summary>
    public bool IsActive => _isActive;
    /// <summary>시전 애니메이션이 재생되는 동안 true. 이 동안 우클릭 광선은 시작하지 않는다.</summary>
    public bool IsCasting => _isCasting;
    /// <summary>쿨타임이 도는 중이면 true. 남은 시간은 PlayerManager.OnSkillCooldownChanged로 전달된다.</summary>
    public bool IsCoolingDown => _isCoolingDown;
    /// <summary>쿨타임(초)</summary>
    public float CooldownDuration => _cooldown;

    /// <summary>
    /// 빛의 창 증강을 적용한다. 0보다 크면 2번에 1번 +1 대신 타격마다 그만큼 빛 스택을 준다.
    /// 증강이 초기화되면 0으로 부른다.
    /// </summary>
    public void SetLightStacksPerHit(int stacksPerHit)
    {
        _lightStacksPerHit = Mathf.Max(0, stacksPerHit);
    }

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _mode = GetComponent<PlayerModeController>();
        _status = GetComponent<PlayerStatus>();
        _movement = GetComponent<PlayerMovement>();
        _dodge = GetComponent<PlayerDodge>();
        _strongAttack = GetComponent<LightStrongAttack>();
        _animator = GetComponent<Animator>();
        if (_castVfx == null)
        {
            _castVfx = GetComponent<LightCastVFX>();
        }

        _castAction = new InputAction("OrbitalBeam", InputActionType.Button, "<Keyboard>/q");
    }

    private void OnEnable()
    {
        _castAction.Enable();
    }

    private void OnDisable()
    {
        _castAction.Disable();
        EndCast();
        EndPush();
        EndPillar();
        _status.SetDamageBonus(this, 0f);
        StopSlowMotion();
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 부른다. 시전 동작·밀어내기·빛기둥을 모두 끝내고
    /// 기둥 안 피해 증가도 없앤다. 쿨타임은 되돌리지 않는다.
    /// </summary>
    public void Interrupt()
    {
        EndCast();
        EndPush();
        EndPillar();
        _status.SetDamageBonus(this, 0f);
        _animator.ResetTrigger(OrbitalCastHash);
        StopSlowMotion();
    }

    private void OnDestroy()
    {
        _castAction.Dispose();
    }

    private void Update()
    {
        // 커서가 풀린 상태의 입력은 스킬로 보지 않는다.
        // 시전할 수 있을 때만 빛 마나를 쓴다(PlayerBasicStatusSO.LightUltimateManaCost, 0이면 마나 없이도 시전).
        if (Cursor.lockState == CursorLockMode.Locked && !PlayerManager.IsInputBlocked
                                                       && _castAction.WasPressedThisFrame() && CanCast()
                                                       && _status.TryConsumeMana(PlayerMode.Light,
                                                           _status.BasicStatus.LightUltimateManaCost))
        {
            Cast();
        }

        if (_isCasting)
        {
            UpdateCast();
        }

        if (_pushTimer > 0f)
        {
            UpdatePush();
        }

        if (_isActive)
        {
            UpdatePillar();
        }

        UpdateDamageBonus();
    }

    // 쿨타임은 PlayerManager의 코루틴이 세고, 끝나면 이 메서드로 알려 준다.
    private void OnCooldownFinished()
    {
        _isCoolingDown = false;
    }

    private void StartSlowMotion()
    {
        TimeScaleManager.Release(_slowMotionHandle);
        _slowMotionHandle = TimeScaleManager.Animate(_slowMotionCurve, _slowMotionDuration, this, "궤도 광선 시전");
    }

    private void StopSlowMotion()
    {
        TimeScaleManager.Release(_slowMotionHandle);
        _slowMotionHandle = null;
    }

    private bool CanCast()
    {
        return _mode.CurrentMode == PlayerMode.Light && !_dodge.IsDodging && !_isCoolingDown && !_isCasting;
    }

    // Q를 누른 순간. 기둥 위치와 방향을 정하고 시전 애니메이션을 시작하며 쿨타임을 돌린다.
    // 기둥은 손을 내리꽂는 시점(_slamDelay)에 나타난다.
    private void Cast()
    {
        // 광선을 쏘는 중이었으면 우클릭을 떼지 않아도 광선을 끝낸다. 광선과 궤도 광선 시전은 함께 쓰지 않는다.
        if (_strongAttack != null)
        {
            _strongAttack.Cancel();
        }

        _pendingCenter = FindCastPoint();
        _pendingDirection = _movement.Facing * Vector3.forward;

        StartPush();
        _isCasting = true;
        _castTimer = 0f;
        _pillarSpawned = false;
        _chargeStarted = false;
        _isCoolingDown = true;
        PlayerManager.Instance.StartCooldown(
            new SkillCooldownInfo(PlayerSkillType.LightUltimate, CooldownDuration, CooldownDuration),
            OnCooldownFinished);
        PlayerManager.Instance.OnUltimateUsed(PlayerMode.Light, CooldownDuration);

        _animator.SetTrigger(OrbitalCastHash);
        if (!string.IsNullOrEmpty(_castSfxKey))
        {
            SoundManager.PlaySfx(_castSfxKey);
        }

        PlayerVoice.Play(_castVoiceSfxKey);

        StartSlowMotion();

        // 시전 시작: 가볍게 흔들리며 시야가 살짝 좁아졌다가 돌아온다.
        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_castShakeAmplitude, _castShakeDuration);
            cameraController.Punch(_castPunchFov, _castPunchDuration);
        }

        // 무릎을 꿇는 자세라 시전 동안은 이동속도가 크게 줄어든다.
        _movement.ApplySkillSlow(this, _castMoveSpeedRate);
    }

    private void UpdateCast()
    {
        _castTimer += Time.deltaTime;

        if (!_chargeStarted && _castTimer >= _chargeStartDelay)
        {
            _chargeStarted = true;
            StartOrbCharge();
        }

        if (!_pillarSpawned && _castTimer >= _slamDelay)
        {
            _pillarSpawned = true;
            StopOrbCharge();
            SpawnPillar();
        }

        if (_castTimer >= _castAnimationTime)
        {
            EndCast();
        }
    }

    // 시전을 시작하면 몸에서 마법진이 떠오르고, _pushDuration 동안 주변 몬스터를 밀어낸다.
    private void StartPush()
    {
        _pushTimer = _pushDuration;
        if (_pushCircleVfx != null)
        {
            // 이펙트는 재생이 끝나면 스스로 파괴된다(파티클 Stop Action = Destroy).
            GameObject instance = Instantiate(_pushCircleVfx, transform);
            instance.transform.localPosition = Vector3.zero;
        }
    }

    private void UpdatePush()
    {
        _pushTimer -= Time.deltaTime;
        if (_pushTimer <= 0f)
        {
            EndPush();
            return;
        }

        Vector3 center = transform.position;
        DamageableFinder.OverlapSphere(center, _pushRadius, _pushMask, transform, _hits);
        foreach (DamageableHit hit in _hits)
        {
            // 일반 몬스터만 민다. 보스·수호자는 Monster가 아니면 제외된다.
            if (!(hit.Target is Monster monster) || monster == null || monster.State == monster.DeadState)
            {
                continue;
            }

            Vector3 away = monster.transform.position - center;
            away.y = 0f;
            float distance = away.magnitude;
            // 정확히 겹쳤다면 플레이어 앞쪽으로 민다.
            Vector3 direction = distance > 0.01f ? away / distance : transform.forward;
            float speed = Mathf.Lerp(_pushSpeed, _pushSpeed * _pushEdgeRate, Mathf.Clamp01(distance / _pushRadius));

            if (monster.Agent != null && monster.Agent.enabled && monster.Agent.isOnNavMesh)
            {
                monster.Agent.Move(direction * (speed * Time.deltaTime));
            }
        }
    }

    private void EndPush()
    {
        _pushTimer = 0f;
    }

    // 손을 머리 위로 든 순간부터 오브가 발광하며 떨린다. 오브를 따라다니도록 오브의 자식으로 붙인다.
    private void StartOrbCharge()
    {
        if (_orb == null)
        {
            _orb = GetComponentInChildren<OrbFollower>();
        }

        if (_orb == null)
        {
            return;
        }

        _orb.SetShake(_chargeShakeAmplitude);
        if (_orbChargeVfx != null)
        {
            GameObject instance = Instantiate(_orbChargeVfx, _orb.transform);
            instance.transform.localPosition = Vector3.zero;
            _chargeVfx = instance.GetComponent<LightOrbChargeVFX>();
        }
    }

    // 오브를 바닥에 내리꽂는 순간(또는 시전이 끊길 때) 떨림과 발광을 끝낸다.
    private void StopOrbCharge()
    {
        if (_orb != null)
        {
            _orb.SetShake(0f);
        }

        if (_chargeVfx != null)
        {
            _chargeVfx.Release();
            _chargeVfx = null;
        }
    }

    private void EndCast()
    {
        if (!_isCasting)
        {
            return;
        }

        StopOrbCharge();
        _isCasting = false;
        _movement.ReleaseSkillSlow(this);
    }

    // 손이 바닥에 닿는 순간. 이전 기둥을 지우고 새 기둥을 세운다.
    private void SpawnPillar()
    {
        EndPillar();

        // 오브를 바닥에 내리꽂는 순간, 몸이 밝게 빛나고 빛 입자가 몸을 감싼다.
        if (_castVfx != null)
        {
            _castVfx.Play();
        }

        // 내리꽂는 충격: 한 번 쿵 흔들린다.
        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_slamShakeAmplitude, _slamShakeDuration);
        }

        _aftermathRoutine = StartCoroutine(AftermathRoutine());

        _center = _pendingCenter;
        _moveDirection = _pendingDirection;
        _age = 0f;
        _tickTimer = 0f;
        _currentRadius = 0f;
        _isBlocked = false;
        _isActive = true;

        _canClampToNavMesh = _stopAtNavMeshEdge
                             && NavMesh.SamplePosition(_center, out _, NavMeshSampleDistance, NavMesh.AllAreas);

        CreateVfx();
        ApplyVfx();

        if (!string.IsNullOrEmpty(_pillarSpawnSfxKey))
        {
            SoundManager.PlaySfx(_pillarSpawnSfxKey);
        }

        if (!string.IsNullOrEmpty(_pillarLoopSfxKey))
        {
            SoundManager.PlayLoopSfx(_pillarLoopSfxKey);
        }

        if (!string.IsNullOrEmpty(_pillarLoopLayerSfxKey))
        {
            SoundManager.PlayLoopSfx(_pillarLoopLayerSfxKey);
        }
    }

    // 조준점이 시전 범위 안이면 그 자리, 아니면 플레이어 앞 _fallbackDistance. 높이는 그 자리의 바닥에 맞춘다.
    private Vector3 FindCastPoint()
    {
        Vector3 playerPosition = transform.position;
        Vector3 aimPoint = _aim.AimPoint;

        Vector3 offset = aimPoint - playerPosition;
        offset.y = 0f;
        float distance = offset.magnitude;

        Vector3 point;
        if (distance >= _minCastDistance && distance <= _maxCastDistance)
        {
            point = new Vector3(aimPoint.x, playerPosition.y, aimPoint.z);
        }
        else
        {
            point = playerPosition + _movement.Facing * Vector3.forward * _fallbackDistance;
        }

        point.y = GroundHeightFinder.Find(point, playerPosition.y, _groundMask, transform);
        return point;
    }

    private void UpdatePillar()
    {
        _age += Time.deltaTime;
        if (_age >= _duration)
        {
            EndPillar();
            return;
        }

        _currentRadius = _expandTime > 0f ? _radius * Mathf.Clamp01(_age / _expandTime) : _radius;

        Advance();
        ApplyVfx();

        _tickTimer += Time.deltaTime;
        while (_tickTimer >= _tickInterval)
        {
            _tickTimer -= _tickInterval;
            Tick();
        }
    }

    // 조준 방향으로 전진한다. 맵(NavMesh) 경계를 만나면 그 자리에서 멈춘다.
    private void Advance()
    {
        if (_isBlocked)
        {
            return;
        }

        Vector3 next = _center + _moveDirection * (_moveSpeed * Time.deltaTime);

        if (_canClampToNavMesh && NavMesh.Raycast(_center, next, out NavMeshHit edge, NavMesh.AllAreas))
        {
            next = new Vector3(edge.position.x, _center.y, edge.position.z);
            _isBlocked = true;
        }

        next.y = GroundHeightFinder.Find(next, _center.y, _groundMask, transform);
        _center = next;
    }

    private void Tick()
    {
        CollectTargets();

        float damage = _status.AttackPower * _damageRate;

        // 피해 중 몬스터가 죽어 파괴될 수 있으므로 복사본을 돈다.
        foreach (IDamageable target in new List<IDamageable>(_targets))
        {
            if (target is Object unityObject && unityObject == null)
            {
                continue;
            }

            _hitCounts.TryGetValue(target, out int hitCount);
            bool isStackTick = hitCount + 1 >= HitsPerStack;
            // 빛의 창: 2번에 1번 +1 대신 타격마다 정해진 수만큼 준다.
            int lightStack = _lightStacksPerHit > 0 ? _lightStacksPerHit : isStackTick ? 1 : 0;

            _hitPoints.TryGetValue(target, out Vector3 hitPoint);
            DamageResult result = target.TakeDamage(new DamageInfo(damage, DamageType.Light,
                lightStack, gameObject, hitPoint, Vector3.down));
            if (!result.IsHit)
            {
                continue;
            }

            _hitCounts[target] = isStackTick ? 0 : hitCount + 1;
        }

        // 기둥에서 벗어난 적의 누적은 이어 가지 않는다.
        if (_hitCounts.Count > _targets.Count)
        {
            List<IDamageable> outOfPillar = new List<IDamageable>();
            foreach (IDamageable damageable in _hitCounts.Keys)
            {
                if (!_targets.Contains(damageable))
                {
                    outOfPillar.Add(damageable);
                }
            }

            foreach (IDamageable damageable in outOfPillar)
            {
                _hitCounts.Remove(damageable);
            }
        }

        // TODO: 빛 수정(기둥이 지나가면 발동하는 오브젝트)이 생기면 여기서 닿은 수정을 발동시킨다.
    }

    // 기둥(원통) 안의 적을 모은다.
    private void CollectTargets()
    {
        _targets.Clear();
        _hitPoints.Clear();

        Vector3 bottom = _center + Vector3.up * (_currentRadius - PillarDepth);
        Vector3 top = _center + Vector3.up * (_height - _currentRadius);
        DamageableFinder.OverlapCapsule(bottom, top, _currentRadius, _hitMask, transform, _hits);
        foreach (DamageableHit hit in _hits)
        {
            _targets.Add(hit.Target);
            _hitPoints[hit.Target] = hit.Collider.bounds.center;
        }
    }

    private bool IsPlayerInside()
    {
        if (!_isActive)
        {
            return false;
        }

        Vector3 offset = transform.position - _center;
        offset.y = 0f;
        return offset.sqrMagnitude <= _currentRadius * _currentRadius;
    }

    // 기둥 안에 있는 동안, 그리고 벗어난 뒤 _bonusLingerTime 동안 주는 피해를 늘린다.
    private void UpdateDamageBonus()
    {
        if (IsPlayerInside())
        {
            _lastInsideTime = Time.time;
        }

        bool hasBonus = Time.time - _lastInsideTime <= _bonusLingerTime;
        _status.SetDamageBonus(this, hasBonus ? _damageBonusRate : 0f);
    }

    private void EndPillar()
    {
        StopAftermath();
        _isActive = false;
        SoundManager.StopLoopSfx(_pillarLoopSfxKey);
        SoundManager.StopLoopSfx(_pillarLoopLayerSfxKey);
        _targets.Clear();
        _hitPoints.Clear();
        _hitCounts.Clear();

        if (_vfxInstance != null)
        {
            // 빛기둥 이펙트는 서서히 걷히고 스스로 사라진다. 그 밖의 이펙트는 바로 지운다.
            if (_vfxInstance.TryGetComponent(out LightPillarVFX pillarVfx))
            {
                pillarVfx.Release();
            }
            else
            {
                Destroy(_vfxInstance);
            }

            _vfxInstance = null;
        }
    }

    // 기둥이 생긴 직후 흔들림과 줌이 _aftermathDuration 동안 점점 작아지며 사라진다.
    private IEnumerator AftermathRoutine()
    {
        float elapsed = 0f;
        while (elapsed < _aftermathDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float remain = 1f - Mathf.Clamp01(elapsed / _aftermathDuration);

            CameraController cameraController = CameraController.Instance;
            if (cameraController != null)
            {
                cameraController.SetSustainedShake(_aftermathShake * remain);
            }

            yield return null;
        }

        _aftermathRoutine = null;
    }

    private void StopAftermath()
    {
        if (_aftermathRoutine == null)
        {
            return;
        }

        StopCoroutine(_aftermathRoutine);
        _aftermathRoutine = null;

        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.SetSustainedShake(0f);
        }
    }

    private void CreateVfx()
    {
        if (_pillarVfx != null)
        {
            _vfxInstance = Instantiate(_pillarVfx, _center, Quaternion.identity);
            _isFallbackVfx = false;
            return;
        }

        _vfxInstance = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _vfxInstance.name = "LightOrbitalBeam_Pillar";
        _isFallbackVfx = true;

        Destroy(_vfxInstance.GetComponent<Collider>());

        Renderer renderer = _vfxInstance.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = _fallbackColor };
    }

    // 기둥 이펙트를 현재 위치와 반경에 맞춘다.
    private void ApplyVfx()
    {
        if (_vfxInstance == null)
        {
            return;
        }

        if (_isFallbackVfx)
        {
            // 기본 원통은 지름 1, 높이 2이다.
            float length = _height + PillarDepth;
            _vfxInstance.transform.position = _center + Vector3.up * ((_height - PillarDepth) * 0.5f);
            _vfxInstance.transform.localScale = new Vector3(_currentRadius * 2f, length * 0.5f, _currentRadius * 2f);
            return;
        }

        float horizontalScale = _currentRadius / Mathf.Max(0.01f, _vfxReferenceRadius);
        _vfxInstance.transform.position = _center;
        _vfxInstance.transform.localScale = new Vector3(horizontalScale, 1f, horizontalScale);
    }

    private void OnDrawGizmosSelected()
    {
        if (!_isActive)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(_center, _currentRadius);
        Gizmos.DrawLine(_center, _center + Vector3.up * _height);
    }
}
