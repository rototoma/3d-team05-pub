using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController), typeof(PlayerAim), typeof(PlayerModeController))]
[RequireComponent(typeof(PlayerStatus), typeof(PlayerMovement), typeof(PlayerDodge))]
public class DarkUltimateAttack : MonoBehaviour
{
    private static readonly int IsDarkUltimateHash = Animator.StringToHash("IsDarkUltimate");

    private static readonly int DarkUltimateEndHash = Animator.StringToHash("DarkUltimateEnd");
    private static readonly int EmptyStateHash = Animator.StringToHash("Empty");
    private const string FullBodyLayerName = "FullBody";
    private const float MotionExitBlendTime = 0.05f;

    private enum Phase
    {
        None,
        Windup,
        Slash,
        Recovery
    }

    private const float NavMeshSampleDistance = 2f;

    [Header("Camera - Windup")]
    [Tooltip("시전 준비 동안 유지되는 FOV 변화(도). 음수 = 줌인")]
    [SerializeField] private float _windupZoom = -6f;
    [Tooltip("시전 준비 동안 유지되는 흔들림 세기(m)")]
    [SerializeField] private float _windupShake = 0.02f;

    [Header("Camera - Slash")]
    [Tooltip("사라지는 순간 흔들림 세기(m)")]
    [SerializeField] private float _slashStartShakeAmplitude = 0.1f;
    [SerializeField] private float _slashStartShakeDuration = 0.2f;
    [Tooltip("베는 동안 유지되는 FOV 변화(도). 양수 = 줌아웃")]
    [SerializeField] private float _slashZoom = 4f;
    [Tooltip("카메라가 지금 베는 적에게로 따라붙는 속도(1/초). 클수록 빨리 붙는다")]
    [SerializeField] private float _cameraFollowRate = 12f;

    [Header("Camera - Reappear")]
    [Tooltip("재등장 순간 흔들림 세기(m)")]
    [SerializeField] private float _endShakeAmplitude = 0.16f;
    [SerializeField] private float _endShakeDuration = 0.3f;
    [Tooltip("재등장 순간 FOV 변화(도). 음수 = 줌인")]
    [SerializeField] private float _endPunchFov = -8f;
    [SerializeField] private float _endPunchDuration = 0.45f;

    [Header("Cast")]
    [SerializeField] private float _cooldown = 8f;
    [SerializeField] private float _targetRange = 16f;
    [SerializeField] private float _maxAimAngle = 15f;

    [Header("Slash")]
    [SerializeField] private float _duration = 1.6f;
    [SerializeField] private float _tickInterval = 0.1f;
    [SerializeField] private float _searchRadius = 9f;
    [SerializeField] private float _damageRate = 0.9f;
    [SerializeField] private float _hitHeight = 1f;
    [SerializeField] private LayerMask _hitMask = ~0;

    [Header("Motion")]
    [SerializeField] private float _windupTime = 0.1f;
    [SerializeField] private float _recoveryTime = 0.1f;

    [Header("Reappear")]
    [SerializeField] private float _reappearDistance = 2.2f;
    [SerializeField] private float _extraInvincibleTime = 0.35f;
    [SerializeField] private LayerMask _groundMask = ~0;

    [Header("Effect")]
    [SerializeField] private DarkDashVFX _castVfx;
    [SerializeField] private GameObject _slashVfx;
    [Tooltip("베기 이펙트(_slashVfx)의 크기 배율")]
    [SerializeField] private float _slashVfxScale = 2f;
    [Tooltip("베기마다 주는 짧은 흔들림 세기(m)")]
    [SerializeField] private float _slashHitShakeAmplitude = 0.3f;
    [SerializeField] private float _slashHitShakeDuration = 0.18f;
    [Tooltip("베기마다 맞은 적 위치에 재생할 칼날 궤적 프리팹. 직전에 벤 곳 → 이번 적 방향(+Z)으로 놓인다")]
    [SerializeField] private GameObject _streakVfx;
    [Tooltip("그림자 난무가 끝나고 다시 나타날 때 발밑에 재생할 프리팹")]
    [SerializeField] private GameObject _appearVfx;
    [Tooltip("맞은 적의 애니메이터를 멈추는 시간(초, 실제 시간). 게임 전체 timeScale은 건드리지 않는다")]
    [SerializeField] private float _hitStopDuration = 0.07f;
    [Tooltip("Q를 눌러 시전하는 순간 카메라 자식으로 생성할 화면 양단 이펙트 프리팹. 위치·크기는 프리팹 설정을 따른다")]
    [SerializeField] private GameObject _screenSplitVfx;

    [Header("Slow Motion")]
    [Tooltip("Q를 눌러 시전한 직후 시간 배율 곡선. 가로축 0~1은 진행률, 세로축은 배율. 기본값은 0.1 × 10^x 지수 곡선")]
    [SerializeField] private AnimationCurve _slowMotionCurve = UltimateSlowMotionCurve.CreateExponentialRecovery();
    [Tooltip("시간 배율이 1로 돌아오기까지 걸리는 실제 시간(초)")]
    [SerializeField] private float _slowMotionDuration = 0.7f;

    [Header("Sound")]
    [Tooltip("그림자 난무를 시전할 때 재생할 기합 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _humSfxKey = "PlayerHuk";
    [Tooltip("캐릭터가 사라지며 난무가 시작될 때 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _vanishSfxKey = "PlayerDarkUlti";
    [Tooltip("난무 중 적을 한 번 벨 때마다 재생할 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _slashTickSfxKey = "PlayerDarkUltiTick";

    private readonly List<DamageableHit> _candidates = new List<DamageableHit>();
    private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
    private readonly List<ParticleSystem> _particleBuffer = new List<ParticleSystem>();
    private readonly List<Animator> _animatorBuffer = new List<Animator>();
    private readonly List<FrozenAnimator> _frozenAnimators = new List<FrozenAnimator>();

    private class FrozenAnimator
    {
        public Animator Animator;
        public float OriginalSpeed;
        public float EndTime;
    }

    private CharacterController _controller;
    private Animator _animator;
    private PlayerAim _aim;
    private PlayerModeController _mode;
    private PlayerStatus _status;
    private PlayerMovement _movement;
    private PlayerDodge _dodge;
    private DarkStrongAttack _darkStrongAttack;
    private CameraController _camera;
    private InputAction _castAction;
    private TimeScaleHandle _slowMotionHandle;

    private Transform _cameraFocus;
    private Transform _savedCameraTarget;

    private Phase _phase;
    private float _phaseTimer;
    private bool _isCoolingDown;
    private float _tickTimer;
    private Component _anchor;
    private Vector3 _anchorPosition;
    private bool _hasSlashed;
    private Vector3 _lastSlashPosition;
    private Component _cameraTarget;
    private Vector3 _cameraTargetPosition;

    private float _damageBonus;
    private float _rangeBonus;
    private float _endInvincibilityDuration;
    private float _cooldownReductionPerKill;

    public bool IsActive => _phase != Phase.None;

    /// <summary>베는 동안 캐릭터가 사라져 있으면 true. 시전 준비·재등장 뒤 마무리 동안은 false</summary>
    public bool IsVanished => _phase == Phase.Slash;

    /// <summary>
    /// 증강 수치를 적용한다. damageBonus와 rangeBonus는 심연의 검 피해·범위 증가율(그림자 난무에도 적용)이다.
    /// endInvincibilityDuration은 그림자 은신의 종료 후 무적 시간(초)이며,
    /// 기본 추가 무적(_extraInvincibleTime)과 겹치면 긴 쪽이 적용된다.
    /// cooldownReductionPerKill은 폭풍 난무의 처치당 남은 쿨타임 감소(초)이다.
    /// </summary>
    public void SetAugment(float damageBonus, float rangeBonus, float endInvincibilityDuration,
        float cooldownReductionPerKill)
    {
        _damageBonus = Mathf.Max(0f, damageBonus);
        _rangeBonus = Mathf.Max(0f, rangeBonus);
        _endInvincibilityDuration = Mathf.Max(0f, endInvincibilityDuration);
        _cooldownReductionPerKill = Mathf.Max(0f, cooldownReductionPerKill);
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _animator = GetComponent<Animator>();
        if (_castVfx == null)
        {
            _castVfx = GetComponentInChildren<DarkDashVFX>(true);
        }

        _aim = GetComponent<PlayerAim>();
        _mode = GetComponent<PlayerModeController>();
        _status = GetComponent<PlayerStatus>();
        _movement = GetComponent<PlayerMovement>();
        _dodge = GetComponent<PlayerDodge>();
        _darkStrongAttack = GetComponent<DarkStrongAttack>();

        _cameraFocus = new GameObject("DarkUltimateCameraFocus").transform;
        _castAction = new InputAction("DarkUltimateAttack", InputActionType.Button, "<Keyboard>/q");
    }

    private void Start()
    {
        _camera = CameraController.Instance;
    }

    private void OnEnable()
    {
        _castAction.Enable();
    }

    private void OnDisable()
    {
        _castAction.Disable();

        if (IsActive)
        {
            Abort();
        }

        ReleaseHitStop();
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 부른다. 그림자 난무를 중단하고
    /// 사라져 있었다면 시전한 자리에 다시 나타나게 한다(재등장 지점으로 옮기지 않음). 적에게 건 히트스톱도 푼다.
    /// 쿨타임은 되돌리지 않는다.
    /// </summary>
    public void Interrupt()
    {
        if (IsActive)
        {
            Abort();
        }

        _animator.ResetTrigger(DarkUltimateEndHash);
        ReleaseHitStop();
    }

    private void OnDestroy()
    {
        _castAction.Dispose();
        if (_cameraFocus != null)
        {
            Destroy(_cameraFocus.gameObject);
        }
    }

    private void Update()
    {
        if (IsActive)
        {
            if (_anchor != null)
            {
                _anchorPosition = _anchor.transform.position;
            }

            if (_cameraTarget != null)
            {
                _cameraTargetPosition = _cameraTarget.transform.position;
            }

            UpdateUltimate();
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked && !PlayerManager.IsInputBlocked
                                                       && _castAction.WasPressedThisFrame() && CanCast())
        {
            Cast();
        }
    }

    private void LateUpdate()
    {
        UpdateHitStop();

        if (_phase == Phase.Slash)
        {
            float rate = 1f - Mathf.Exp(-_cameraFollowRate * Time.deltaTime);
            _cameraFocus.position = Vector3.Lerp(_cameraFocus.position, _cameraTargetPosition, rate);
        }
    }

    private void OnCooldownFinished()
    {
        _isCoolingDown = false;
    }

    private bool CanCast()
    {
        bool isDashing = _darkStrongAttack != null && _darkStrongAttack.IsDashing;
        return _mode.CurrentMode == PlayerMode.Dark && !_dodge.IsDodging && !isDashing && !_isCoolingDown;
    }

    private void Cast()
    {
        Component target = FindTarget();
        if (target == null)
        {
            // TODO: UI 알림 "주변에 대상이 없다"
            Debug.Log("주변에 대상이 없다");
            return;
        }

        // 대상이 있어 실제로 발동할 때만 어둠 마나를 쓴다(PlayerBasicStatusSO.DarkUltimateManaCost, 0이면 마나 없이도 시전).
        if (!_status.TryConsumeMana(PlayerMode.Dark, _status.BasicStatus.DarkUltimateManaCost))
        {
            return;
        }

        _isCoolingDown = true;
        PlayerManager.Instance.StartCooldown(
            new SkillCooldownInfo(PlayerSkillType.DarkUltimate, _cooldown, _cooldown), OnCooldownFinished);
        PlayerManager.Instance.OnUltimateUsed(PlayerMode.Dark, _cooldown);

        _phase = Phase.Windup;
        _phaseTimer = 0f;
        _hasSlashed = false;
        _anchor = target;
        _anchorPosition = target.transform.position;
        _cameraTarget = target;
        _cameraTargetPosition = _anchorPosition;

        _movement.IsLocked = true;
        _status.GrantInvincibility(_windupTime + _duration);
        _animator.SetBool(IsDarkUltimateHash, true);

        StartSlowMotion();

        if (_screenSplitVfx != null)
        {
            Instantiate(_screenSplitVfx, _aim.CameraTransform, false);
        }

        if (_castVfx != null)
        {
            _castVfx.PlayAura();
        }

        PlayerVoice.Play(_humSfxKey);

        SetSustainedCamera(_windupZoom, _windupShake);
    }

    private void StartSlowMotion()
    {
        TimeScaleManager.Release(_slowMotionHandle);
        _slowMotionHandle = TimeScaleManager.Animate(_slowMotionCurve, _slowMotionDuration, this, "그림자 난무 시전");
    }

    private void UpdateUltimate()
    {
        _phaseTimer += Time.deltaTime;
        if (_phase == Phase.Windup && _phaseTimer >= _windupTime)
        {
            StartSlash();
        }
        else if (_phase == Phase.Slash)
        {
            UpdateSlash();
        }
        else if (_phase == Phase.Recovery && _phaseTimer >= _recoveryTime)
        {
            ResetToIdle();
        }
    }

    private void StartSlash()
    {
        _phase = Phase.Slash;
        _phaseTimer = 0f;
        _tickTimer = 0f;
        Vanish();
        if (!string.IsNullOrEmpty(_vanishSfxKey))
        {
            SoundManager.PlaySfx(_vanishSfxKey);
        }

        _camera.Shake(_slashStartShakeAmplitude, _slashStartShakeDuration);
        SetSustainedCamera(_slashZoom, 0f);

        if (_castVfx != null)
        {
            _castVfx.StopAura();
        }
    }

    private void UpdateSlash()
    {
        _tickTimer += Time.deltaTime;

        while (_phase == Phase.Slash && _tickTimer >= _tickInterval)
        {
            _tickTimer -= _tickInterval;
            Slash();
        }

        if (_phase == Phase.Slash && _phaseTimer >= _duration)
        {
            EndSlash();
        }
    }

    private void Slash()
    {
        float searchRadius = _searchRadius * (1f + _rangeBonus);
        DamageableFinder.OverlapSphere(_anchorPosition, searchRadius, _hitMask, transform, _candidates);

        float damage = _status.AttackPower * _damageRate * (1f + _damageBonus);
        while (_candidates.Count > 0)
        {
            int index = Random.Range(0, _candidates.Count);
            IDamageable candidate = _candidates[index].Target;
            _candidates.RemoveAt(index);

            Component component = candidate as Component;
            if (component == null)
            {
                continue;
            }

            Vector3 position = component.transform.position;
            Vector3 hitPoint = position + Vector3.up * _hitHeight;
            Vector3 origin = _hasSlashed ? _lastSlashPosition : transform.position;
            Vector3 direction = hitPoint - (origin + Vector3.up * _hitHeight);
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;

            DamageResult result = candidate.TakeDamage(
                new DamageInfo(damage, DamageType.Dark, 0, gameObject, hitPoint, direction));
            if (!result.IsHit)
            {
                if (component == _anchor)
                {
                    _anchor = null;
                }

                continue;
            }

            if (result.IsKilled)
            {
                ReduceCooldownOnKill();
            }

            _hasSlashed = true;
            _lastSlashPosition = position;
            _cameraTarget = component;
            _cameraTargetPosition = position;

            if (_anchor == null || component == _anchor)
            {
                _anchor = result.IsKilled ? null : component;
                _anchorPosition = position;
            }

            PlaySlashEffects(component, origin + Vector3.up * _hitHeight, hitPoint, direction);

            if (!string.IsNullOrEmpty(_slashTickSfxKey))
            {
                SoundManager.PlaySfx(_slashTickSfxKey);
            }

            return;
        }

        EndSlash();
    }

    // 폭풍 난무: 그림자 난무의 베기로 적을 처치할 때마다 이번 쿨타임의 남은 시간을 줄인다.
    private void ReduceCooldownOnKill()
    {
        if (_cooldownReductionPerKill <= 0f)
        {
            return;
        }

        if (PlayerManager.Instance.ReduceCooldown(PlayerSkillType.DarkUltimate, _cooldownReductionPerKill))
        {
            PlayerManager.Instance.OnUltimateCooldownReduced(PlayerMode.Dark, _cooldownReductionPerKill);
        }
    }

    private void PlaySlashEffects(Component target, Vector3 from, Vector3 hitPoint, Vector3 direction)
    {
        Vector3 streakDirection = hitPoint - from;
        if (_streakVfx != null && streakDirection.sqrMagnitude > 0.0001f)
        {
            Instantiate(_streakVfx, hitPoint, Quaternion.LookRotation(streakDirection));
        }

        HitStop(target);

        if (_slashVfx != null)
        {
            Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            GameObject vfx = Instantiate(_slashVfx, hitPoint, rotation);
            ScaleSlashVfx(vfx);
        }

        _camera.Shake(_slashHitShakeAmplitude, _slashHitShakeDuration);
    }

    private void ScaleSlashVfx(GameObject vfx)
    {
        if (Mathf.Approximately(_slashVfxScale, 1f))
        {
            return;
        }

        vfx.GetComponentsInChildren(_particleBuffer);
        foreach (ParticleSystem particle in _particleBuffer)
        {
            ParticleSystem.MainModule main = particle.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        vfx.transform.localScale *= _slashVfxScale;
    }

    private Component FindTarget()
    {
        Transform cameraTransform = _aim.CameraTransform;
        float targetRange = _targetRange * (1f + _rangeBonus);
        DamageableFinder.OverlapSphere(transform.position, targetRange, _hitMask, transform, _candidates,
            distinct: false);

        Component aimed = null;
        float bestAngle = _maxAimAngle;
        Component nearest = null;
        float bestDistance = float.PositiveInfinity;

        foreach (DamageableHit hit in _candidates)
        {
            Component component = hit.Target as Component;
            if (component == null)
            {
                continue;
            }

            Collider collider = hit.Collider;
            float angle = Vector3.Angle(cameraTransform.forward, collider.bounds.center - cameraTransform.position);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                aimed = component;
            }

            float distance = (component.transform.position - transform.position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = component;
            }
        }

        return aimed != null ? aimed : nearest;
    }

    private void EndSlash()
    {
        if (_hasSlashed)
        {
            MoveToReappearPoint();
        }

        Appear();
        // GrantInvincibility는 더 긴 쪽을 남기므로, 그림자 은신이 있으면 그 시간이 기본 추가 무적을 덮는다.
        _status.GrantInvincibility(_extraInvincibleTime);
        if (_endInvincibilityDuration > 0f)
        {
            _status.GrantInvincibility(_endInvincibilityDuration);
        }

        SetSustainedCamera(0f, 0f);
        _camera.Shake(_endShakeAmplitude, _endShakeDuration);
        _camera.Punch(_endPunchFov, _endPunchDuration);

        _animator.SetBool(IsDarkUltimateHash, false);
        _animator.SetTrigger(DarkUltimateEndHash);
        _phase = Phase.Recovery;
        _phaseTimer = 0f;

        if (_castVfx != null)
        {
            _castVfx.PlayAuraFadeOut();
        }

        if (_appearVfx != null)
        {
            Instantiate(_appearVfx, transform.position, Quaternion.identity);
        }
    }

    // 맞은 적(target)의 애니메이터를 잠깐 멈춘다. 이미 멈춰 있으면 멈춤 시간만 늘린다.
    private void HitStop(Component target)
    {
        if (target == null || _hitStopDuration <= 0f) return;

        target.GetComponentsInChildren(_animatorBuffer);
        float endTime = Time.unscaledTime + _hitStopDuration;
        foreach (Animator animator in _animatorBuffer)
        {
            FrozenAnimator existing = _frozenAnimators.Find(frozen => frozen.Animator == animator);
            if (existing != null)
            {
                existing.EndTime = endTime;
                continue;
            }

            _frozenAnimators.Add(new FrozenAnimator
            {
                Animator = animator,
                OriginalSpeed = animator.speed,
                EndTime = endTime
            });
            animator.speed = 0f;
        }
    }

    private void UpdateHitStop()
    {
        for (int i = _frozenAnimators.Count - 1; i >= 0; i--)
        {
            FrozenAnimator frozen = _frozenAnimators[i];
            if (frozen.Animator != null && Time.unscaledTime < frozen.EndTime)
            {
                continue;
            }

            if (frozen.Animator != null)
            {
                frozen.Animator.speed = frozen.OriginalSpeed;
            }

            _frozenAnimators.RemoveAt(i);
        }
    }

    private void ReleaseHitStop()
    {
        foreach (FrozenAnimator frozen in _frozenAnimators)
        {
            if (frozen.Animator != null)
            {
                frozen.Animator.speed = frozen.OriginalSpeed;
            }
        }

        _frozenAnimators.Clear();
    }

    private void ResetToIdle()
    {
        _phase = Phase.None;
        _anchor = null;
        _cameraTarget = null;
        _movement.IsLocked = false;

        _animator.SetBool(IsDarkUltimateHash, false);
        _animator.ResetTrigger(DarkUltimateEndHash);
        int layer = _animator.GetLayerIndex(FullBodyLayerName);
        if (layer >= 0)
        {
            _animator.CrossFadeInFixedTime(EmptyStateHash, MotionExitBlendTime, layer);
        }
    }

    private void Abort()
    {
        if (_phase == Phase.Slash)
        {
            Appear();
        }

        ResetToIdle();
        SetSustainedCamera(0f, 0f);
        TimeScaleManager.Release(_slowMotionHandle);
        _slowMotionHandle = null;

        if (_castVfx != null)
        {
            _castVfx.StopAura();
        }
    }

    private void Vanish()
    {
        _hiddenRenderers.Clear();
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            if (_castVfx != null && _castVfx.IsAuraRenderer(renderer))
            {
                continue;
            }

            if (renderer.enabled)
            {
                renderer.enabled = false;
                _hiddenRenderers.Add(renderer);
            }
        }

        _controller.enabled = false;

        _cameraFocus.position = transform.position;
        _savedCameraTarget = _camera.Target;
        _camera.Target = _cameraFocus;
    }

    private void Appear()
    {
        foreach (Renderer renderer in _hiddenRenderers)
        {
            if (renderer != null)
            {
                renderer.enabled = true;
            }
        }

        _hiddenRenderers.Clear();
        _controller.enabled = true;
        _camera.Target = _savedCameraTarget;
    }

    private void SetSustainedCamera(float zoom, float shake)
    {
        _camera.SetSustainedZoom(zoom);
        _camera.SetSustainedShake(shake);
    }

    private void MoveToReappearPoint()
    {
        Vector3 point = _lastSlashPosition - _movement.Facing * Vector3.forward * _reappearDistance;

        if (NavMesh.SamplePosition(point, out NavMeshHit navHit, NavMeshSampleDistance, NavMesh.AllAreas))
        {
            point = navHit.position;
        }
        else
        {
            point.y = GroundHeightFinder.Find(point, _lastSlashPosition.y, _groundMask, transform);
        }

        transform.position = point;
    }
}