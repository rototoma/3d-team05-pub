using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// WASD 이동. 카메라 기준 8방향, 가속·감속 없음, 대각선은 정규화한다.
/// 캐릭터는 항상 카메라가 보는 방향(수평)을 바라보고, 이동 입력은 그 기준의 앞뒤좌우로 해석한다.
/// 수치는 기획 문서(플레이어 조작 & 전투 1·4번) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerStatus))]
public class PlayerMovement : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int IsWalkHash = Animator.StringToHash("IsWalk");

    // 바닥에 붙어 있는 동안 CharacterController.isGrounded가 유지되도록 아래로 누르는 속도
    private const float GroundedStickVelocity = -2f;
    // 8방향 블렌드 값이 급하게 바뀌지 않도록 하는 보간 시간
    private const float AnimatorDampTime = 0.1f;

    [Header("Move")]
    [SerializeField] private float _gravity = 26f;

    private CharacterController _controller;
    private PlayerStatus _status;
    private Animator _animator;
    private Transform _cameraTransform;
    private InputAction _moveAction;
    private float _verticalVelocity;
    private Vector3 _lastMoveDirection;
    private float _lastMoveInputTime = float.NegativeInfinity;
    // 지금 이동속도를 줄이고 있는 스킬과 그 배율. 스킬 감속은 한 번에 하나만 적용한다.
    private object _skillSlowSource;
    private float _skillSlowRate = 1f;

    #region Properties

    /// <summary>마지막으로 이동 입력이 있었던 시각(Time.time). 입력이 있었던 적이 없으면 음의 무한대.</summary>
    public float LastMoveInputTime => _lastMoveInputTime;

    /// <summary>true인 동안 이동 입력과 캐릭터 회전을 처리하지 않는다. 회피처럼 다른 동작이 몸을 직접 움직일 때 쓴다.</summary>
    public bool IsLocked { get; set; }
    /// <summary>
    /// 이동속도 배율. 스킬 사용으로 느려지는 동안(ApplySkillSlow)은 그 스킬의 배율, 아니면 1이다.
    /// 스킬 감속은 한 번에 하나만 적용된다.
    /// </summary>
    public float SpeedRate => _skillSlowSource != null ? _skillSlowRate : 1f;
    /// <summary>현재 이동 입력 (x = 오른쪽, y = 앞). 대각선은 정규화돼 있다.</summary>
    public Vector2 MoveInput => _moveAction.ReadValue<Vector2>();
    /// <summary>카메라가 보는 수평 방향. 캐릭터가 바라보는 조준 방향이기도 하다.</summary>
    public Quaternion Facing => Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f);
    /// <summary>마지막으로 이동 입력이 있었던 월드 방향(수평). 입력이 없으면 시작할 때 바라보던 방향이다.</summary>
    public Vector3 LastMoveDirection => _lastMoveDirection;

    #endregion

    /// <summary>
    /// 스킬 사용으로 이동속도를 줄인다. 스킬 감속은 한 번에 하나만 적용되므로, 다른 스킬의 감속이 걸려 있으면 이 감속으로 바뀐다.
    /// </summary>
    public void ApplySkillSlow(object source, float rate)
    {
        _skillSlowSource = source;
        _skillSlowRate = Mathf.Max(0f, rate);
    }

    /// <summary>
    /// source가 건 스킬 감속을 푼다. 그사이 다른 스킬의 감속으로 바뀌었다면 그 감속은 그대로 둔다.
    /// </summary>
    public void ReleaseSkillSlow(object source)
    {
        if (_skillSlowSource != source) return;

        _skillSlowSource = null;
        _skillSlowRate = 1f;
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _status = GetComponent<PlayerStatus>();
        _animator = GetComponent<Animator>();
        _cameraTransform = Camera.main.transform;
        _lastMoveDirection = Facing * Vector3.forward;

        _moveAction = new InputAction("Move", InputActionType.Value);
        _moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
    }

    private void OnEnable()
    {
        _moveAction.Enable();
    }

    private void OnDisable()
    {
        _moveAction.Disable();
    }

    private void OnDestroy()
    {
        _moveAction.Dispose();
    }

    private void Update()
    {
        if (IsLocked)
        {
            return;
        }

        // 증강을 고르는 동안에는 이동 입력을 무시한다.
        Vector2 input = PlayerManager.IsInputBlocked ? Vector2.zero : MoveInput;

        Quaternion facing = Facing;
        transform.rotation = facing;

        Vector3 moveDirection = facing * new Vector3(input.x, 0f, input.y);
        if (input.sqrMagnitude > 0f)
        {
            _lastMoveDirection = moveDirection;
            _lastMoveInputTime = Time.time;
        }

        Vector3 velocity = moveDirection * (_status.MoveSpeed * SpeedRate);
        velocity.y = UpdateVerticalVelocity();
        _controller.Move(velocity * Time.deltaTime);

        UpdateAnimator(input);
    }

    /// <summary>
    /// 중력을 이번 프레임만큼 적용하고 수직 속도를 돌려준다. 바닥에 있으면 바닥에 붙어 있도록 누르는 속도를 쓴다.
    /// 이동이 잠긴 동안 몸을 직접 움직이는 동작(회피 등)도 이 값을 함께 써서 낙하가 끊기지 않게 한다.
    /// </summary>
    public float UpdateVerticalVelocity()
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = GroundedStickVelocity;
        }
        else
        {
            _verticalVelocity -= _gravity * Time.deltaTime;
        }

        return _verticalVelocity;
    }

    /// <summary>
    /// 컷씬 등으로 플레이어를 즉시 멈출 때 PlayerManager가 부른다. 이동 잠금과 스킬 감속을 풀고,
    /// 이동 블렌드 값을 보간 없이 0으로 맞춰 바로 Idle 자세가 되게 한다. 공중이면 중력은 계속 적용된다.
    /// </summary>
    public void Interrupt()
    {
        IsLocked = false;
        _skillSlowSource = null;
        _skillSlowRate = 1f;

        _animator.SetFloat(SpeedHash, 0f);
        _animator.SetBool(IsWalkHash, false);
        _animator.SetFloat(MoveXHash, 0f);
        _animator.SetFloat(MoveYHash, 0f);
    }

    private void UpdateAnimator(Vector2 input)
    {
        _animator.SetFloat(SpeedHash, input.magnitude);
        // 이동속도 배율이 1보다 작아 평소보다 느릴 때는 Run 대신 Walk 모션을 쓴다.
        _animator.SetBool(IsWalkHash, SpeedRate < 1f);
        _animator.SetFloat(MoveXHash, input.x, AnimatorDampTime, Time.deltaTime);
        _animator.SetFloat(MoveYHash, input.y, AnimatorDampTime, Time.deltaTime);
    }
}