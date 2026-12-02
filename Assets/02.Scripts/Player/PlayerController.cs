using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 마우스 좌클릭 기본공격. 입력, 콤보 진행, 선입력, 누르고 있기를 처리하고 현재 모드의 공격(IBasicAttack)을 실행한다.
/// 콤보는 마지막 공격 후 일정 시간 안에 이어 눌러야 다음 타로 가고, 모드를 바꾸면 1타부터 다시 시작한다.
/// 수치는 기획 문서(플레이어 조작 & 전투 7·9번) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(PlayerModeController), typeof(PlayerDodge), typeof(PlayerStatus))]
public class PlayerController : MonoBehaviour
{
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int ComboIndexHash = Animator.StringToHash("ComboIndex");
    private static readonly int IsDarkHash = Animator.StringToHash("IsDark");
    private static readonly int DodgeHash = Animator.StringToHash("Dodge");
    private static readonly int IdleLightStateHash = Animator.StringToHash("Idle_Light");
    private static readonly int IdleDarkStateHash = Animator.StringToHash("Idle_Dark");
    private static readonly int EmptyStateHash = Animator.StringToHash("Empty");
    private static readonly int RespawnLightStateHash = Animator.StringToHash("Respawn_Light");
    private static readonly int RespawnDarkStateHash = Animator.StringToHash("Respawn_Dark");
    private const string FullBodyLayerName = "FullBody";
    // 리스폰 애니메이션(무릎 꿇은 자세)으로 넘어가는 블렌드 시간(초). 낙하 자세에서 거의 바로 바뀌게 짧게 둔다.
    private const float RespawnBlendTime = 0.05f;
    // ResetToIdle에서 Idle로 넘어가는 블렌드 시간(초). 0이면 한 프레임에 끊어서 바뀐다.
    private const float IdleBlendTime = 0.1f;

    [SerializeField] private float _comboResetTime = 0.9f;
    [SerializeField] private float _inputBufferTime = 0.25f;

    private PlayerModeController _mode;
    private PlayerDodge _dodge;
    private PlayerStatus _status;
    private Animator _animator;
    private IBasicAttack _lightAttack;
    private IBasicAttack _darkAttack;
    private LightStrongAttack _strongAttack;
    private DarkStrongAttack _darkStrongAttack;
    private DarkUltimateAttack _darkUltimateAttack;
    private LightOrbitalBeam _lightOrbitalBeam;
    private InputAction _attackAction;

    private int _comboIndex;
    private float _lastAttackTime;
    private float _nextAttackTime;
    private float _bufferedUntil;
    private bool _isInputArmed;
    private bool _manaFailureShownWhileHeld;

    private void Awake()
    {
        _mode = GetComponent<PlayerModeController>();
        _dodge = GetComponent<PlayerDodge>();
        _status = GetComponent<PlayerStatus>();
        _animator = GetComponent<Animator>();
        _lightAttack = GetComponent<LightBasicAttack>();
        _darkAttack = GetComponent<DarkBasicAttack>();
        _strongAttack = GetComponent<LightStrongAttack>();
        _darkStrongAttack = GetComponent<DarkStrongAttack>();
        _darkUltimateAttack = GetComponent<DarkUltimateAttack>();
        _lightOrbitalBeam = GetComponent<LightOrbitalBeam>();

        _attackAction = new InputAction("BasicAttack", InputActionType.Button, "<Mouse>/leftButton");
    }

    private void OnEnable()
    {
        _attackAction.Enable();
        _mode.ModeChanged += OnModeChanged;
        _animator.SetBool(IsDarkHash, _mode.CurrentMode == PlayerMode.Dark);
    }

    private void OnDisable()
    {
        _attackAction.Disable();
        _mode.ModeChanged -= OnModeChanged;
    }

    private void OnDestroy()
    {
        _attackAction.Dispose();
    }

    private void Update()
    {
        // 커서가 풀린 상태의 클릭은 카메라가 커서를 다시 잠그는 데 쓰이므로 공격으로 보지 않는다.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        // 증강을 고르는 동안에는 공격하지 않는다. 카드를 누른 클릭이 공격으로 이어지지 않도록 버튼을 한 번 뗀 뒤부터 다시 받는다.
        if (PlayerManager.IsInputBlocked)
        {
            _isInputArmed = false;
            _bufferedUntil = 0f;
            return;
        }

        if (!_attackAction.IsPressed())
        {
            _manaFailureShownWhileHeld = false;
        }

        // Play를 누른 클릭처럼 시작할 때 이미 눌려 있던 버튼은 공격으로 보지 않는다. 버튼이 한 번 떼어진 다음 프레임부터 입력을 받는다.
        if (!_isInputArmed)
        {
            _isInputArmed = !_attackAction.IsPressed();
            return;
        }

        if (_attackAction.WasPressedThisFrame())
        {
            _bufferedUntil = Time.time + _inputBufferTime;
        }

        if (Time.time - _lastAttackTime > _comboResetTime)
        {
            _comboIndex = 0;
        }

        bool wantsAttack = _attackAction.IsPressed() || Time.time <= _bufferedUntil;
        if (wantsAttack && Time.time >= _nextAttackTime && !_dodge.IsDodging && !_strongAttack.IsActive
            && !_darkStrongAttack.IsDashing && !(_darkUltimateAttack != null && _darkUltimateAttack.IsActive)
            && !(_lightOrbitalBeam != null && _lightOrbitalBeam.IsCasting))
        {
            Attack();
        }
    }

    private void Attack()
    {
        bool isDark = _mode.CurrentMode == PlayerMode.Dark;
        IBasicAttack attack = isDark ? _darkAttack : _lightAttack;

        // 증강(삼격봉인)으로 콤보 타수가 줄었으면 범위 밖 콤보는 처음부터 다시 시작한다.
        if (_comboIndex >= attack.ComboLength)
        {
            _comboIndex = 0;
        }

        // 마나가 모자라면(삼격봉인 중 어둠 마나 부족) 이번 공격은 나가지 않는다.
        // 콤보 진행·마지막 공격 시각은 그대로 두므로 콤보 이어짐 규칙(_comboResetTime)도 그대로 적용된다.
        if (!attack.TryPayCost())
        {
            if (!_manaFailureShownWhileHeld && PlayerManager.Instance != null)
            {
                PlayerManager.Instance.OnAttackFailedNoMana(isDark ? PlayerMode.Dark : PlayerMode.Light);
                _manaFailureShownWhileHeld = true;
            }

            return;
        }

        _manaFailureShownWhileHeld = false;

        _animator.SetBool(IsDarkHash, isDark);
        _animator.SetInteger(ComboIndexHash, _comboIndex);
        _animator.SetTrigger(AttackHash);

        attack.Execute(_comboIndex, _status.AttackPower);

        _lastAttackTime = Time.time;
        // 증강 "그림자 가속"이 걸려 있으면 기본공격 속도가 오른다(+15%면 간격 ÷ 1.15). 빛·어둠 기본공격 모두에 적용한다.
        float attackSpeedRate = _darkStrongAttack != null ? _darkStrongAttack.ShadowAccelerationAttackSpeedRate : 0f;
        _nextAttackTime = Time.time + attack.GetInterval(_comboIndex) / (1f + attackSpeedRate);
        _bufferedUntil = 0f;
        _comboIndex = (_comboIndex + 1) % attack.ComboLength;
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 각 스킬을 끝낸 뒤 부른다.
    /// 콤보와 선입력을 지우고, 애니메이터의 남은 트리거를 지운 뒤 모든 레이어를 현재 모드의 Idle로 바로 되돌린다.
    /// </summary>
    public void ResetToIdle()
    {
        _comboIndex = 0;
        _bufferedUntil = 0f;
        _isInputArmed = false;

        _animator.ResetTrigger(AttackHash);
        _animator.ResetTrigger(DodgeHash);
        _animator.SetBool(IsDarkHash, _mode.CurrentMode == PlayerMode.Dark);

        for (int layer = 0; layer < _animator.layerCount; layer++)
        {
            // 베이스 레이어는 모드별 Idle, 나머지(상체·전신·빛 기본공격) 레이어는 아무 동작도 없는 Empty 상태로 보낸다.
            int stateHash = layer == 0
                ? _mode.CurrentMode == PlayerMode.Dark ? IdleDarkStateHash : IdleLightStateHash
                : EmptyStateHash;
            if (_animator.HasState(layer, stateHash))
            {
                _animator.CrossFadeInFixedTime(stateHash, IdleBlendTime, layer);
            }
        }
    }

    /// <summary>
    /// 낙하 리스폰 때 무릎 꿇은 자세에서 현재 모드의 Idle 자세로 일어서는 애니메이션을 전신 레이어에서 재생한다.
    /// 끝나면 애니메이터 전이로 Empty로 돌아가 베이스 레이어의 Idle이 보인다.
    /// </summary>
    public void PlayRespawn()
    {
        int layer = _animator.GetLayerIndex(FullBodyLayerName);
        int stateHash = _mode.CurrentMode == PlayerMode.Dark ? RespawnDarkStateHash : RespawnLightStateHash;
        if (layer < 0 || !_animator.HasState(layer, stateHash)) return;

        _animator.CrossFadeInFixedTime(stateHash, RespawnBlendTime, layer);
    }

    private void OnModeChanged(PlayerMode mode)
    {
        _comboIndex = 0;

        // 기본 상태(Idle)가 모드에 맞게 바뀌도록, 공격하지 않아도 모드 전환 즉시 IsDark를 갱신한다.
        _animator.SetBool(IsDarkHash, mode == PlayerMode.Dark);
    }
}
