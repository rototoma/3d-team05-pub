using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Space 회피. 최근 입력 방향(입력이 없으면 바라보는 방향)으로 몸을 돌려 구르며 짧은 시간 안에 빠르게 이동하고, 그동안 무적이다.
/// 최대 충전 횟수가 있고, 한 번에 1회씩 충전된다.
/// 수치는 기획 문서(플레이어 조작 & 전투 5번) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerMovement))]
public class PlayerDodge : MonoBehaviour
{
    private static readonly int DodgeHash = Animator.StringToHash("Dodge");
    private static readonly int DodgeSpeedHash = Animator.StringToHash("DodgeSpeed");

    [Header("Dodge")]
    [SerializeField] private float _inputGraceTime = 0.2f;
    [SerializeField] private float _distance = 4.2f;

    // 회피 시간과 무적 시간은 구르기 애니메이션 길이 ÷ 재생 배속으로 정해진다. (씬에 저장된 이전 값에 영향받지 않게 상수로 둔다)
    private const float ClipLength = 1.1667f;
    private const float PlaybackSpeed = 3f;
    private const float Duration = ClipLength / PlaybackSpeed;
    private const float InvincibleDuration = Duration;

    [Header("Charge")]
    [SerializeField] private int _maxCharges = 2;
    [SerializeField] private float _rechargeTime = 1.2f;

    private CharacterController _controller;
    private Animator _animator;
    private PlayerMovement _movement;
    private InputAction _dodgeAction;
    private DarkStrongAttack _darkStrongAttack;
    private DarkUltimateAttack _darkUltimateAttack;

    private int _charges;
    private float _rechargeTimer;
    private bool _isRecharging;
    private bool _isDodging;
    private float _dodgeEndTime;
    private float _invincibleEndTime;
    private Vector3 _dodgeDirection;

    public bool IsDodging => _isDodging;
    /// <summary>회피 시작 후 무적 시간 안인지. 피해를 받는 쪽에서 확인한다.</summary>
    public bool IsInvincible => Time.time < _invincibleEndTime;
    public int Charges => _charges;
    public int MaxCharges => _maxCharges;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _animator = GetComponent<Animator>();
        _movement = GetComponent<PlayerMovement>();
        _darkStrongAttack = GetComponent<DarkStrongAttack>();
        _darkUltimateAttack = GetComponent<DarkUltimateAttack>();

        _dodgeAction = new InputAction("Dodge", InputActionType.Button, "<Keyboard>/space");
        _charges = _maxCharges;
    }

    private void OnEnable()
    {
        _dodgeAction.Enable();
    }

    private void OnDisable()
    {
        _dodgeAction.Disable();
    }

    private void OnDestroy()
    {
        _dodgeAction.Dispose();
    }

    private void Update()
    {
        Recharge();

        if (_isDodging)
        {
            UpdateDodge();
            return;
        }

        // 돌진 중에는 회피를 시작하지 않는다. 둘 다 이동을 잠그고 직접 움직이기 때문이다.
        bool isDashing = _darkStrongAttack != null && _darkStrongAttack.IsDashing;
        // 그림자 난무로 사라져 있는 동안에도 회피하지 않는다.
        bool isVanished = _darkUltimateAttack != null && _darkUltimateAttack.IsActive;
        // 증강을 고르는 동안에도 회피하지 않는다.
        if (_dodgeAction.WasPressedThisFrame() && _charges > 0 && !isDashing && !isVanished
            && !PlayerManager.IsInputBlocked)
        {
            StartDodge();
        }
    }

    private void StartDodge()
    {
        // 최근 _inputGraceTime 이내에 이동 입력이 있었으면 그 방향, 없으면 바라보는(조준) 방향으로 회피한다.
        bool hasRecentInput = Time.time - _movement.LastMoveInputTime <= _inputGraceTime;
        _dodgeDirection = hasRecentInput
            ? _movement.LastMoveDirection
            : _movement.Facing * Vector3.forward;
        _dodgeDirection.y = 0f;
        _dodgeDirection.Normalize();

        // 즉시 회피 방향으로 몸을 돌리고, 구르기는 항상 앞으로 구른다.
        transform.rotation = Quaternion.LookRotation(_dodgeDirection, Vector3.up);

        _animator.SetFloat(DodgeSpeedHash, PlaybackSpeed);
        _animator.SetTrigger(DodgeHash);

        _charges--;
        _isRecharging = true;
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnDodgeUsed(_charges, _maxCharges, _rechargeTime);
        }

        _isDodging = true;
        _dodgeEndTime = Time.time + Duration;
        _invincibleEndTime = Time.time + InvincibleDuration;

        _movement.IsLocked = true;
    }

    public void Interrupt()
    {
        _invincibleEndTime = 0f;
        if (!_isDodging) return;

        _isDodging = false;
        _movement.IsLocked = false;
    }

    private void UpdateDodge()
    {
        if (Time.time >= _dodgeEndTime)
        {
            _isDodging = false;
            _movement.IsLocked = false;
            return;
        }

        // 공중(돌진으로 뜬 뒤 등)에서 회피해도 떠 있지 않도록 이동과 같은 중력을 적용한다.
        Vector3 velocity = _dodgeDirection * (_distance / Duration);
        velocity.y = _movement.UpdateVerticalVelocity();
        _controller.Move(velocity * Time.deltaTime);
    }

    // 충전은 여기서 직접 세고, 진행 상황은 다른 스킬과 같은 형식(SkillCooldownInfo)으로 PlayerManager에 알린다.
    // 충전 중에는 매 프레임, 모두 충전되면 남은 시간 0으로 한 번 알린다.
    private void Recharge()
    {
        if (_charges >= _maxCharges)
        {
            _rechargeTimer = 0f;
            if (_isRecharging)
            {
                _isRecharging = false;
            }

            return;
        }

        _isRecharging = true;
        _rechargeTimer += Time.deltaTime;
        if (_rechargeTimer >= _rechargeTime)
        {
            _charges++;
            _rechargeTimer = 0f;
        }
    }
}