using UnityEngine;

/// <summary>
/// 보스의 이동·회전·그로기·페이즈 전환·사망 애니메이션을 관리한다. State는 애니메이터 파라미터 이름을 몰라도 되도록 이 모듈의 메서드만 호출한다.
/// (공격 패턴 애니메이션은 각 패턴이 SO의 트리거로 직접 재생한다)
///
/// 이동: NavMeshAgent의 실제 속도로 Walking을 켜고 끄며, 발이 미끄러지지 않도록 Walking State의 재생 속도를 이동 속도에 맞춘다.
/// 회전: 회전 자체는 코드(BossTurnState)가 하고, 클립은 발 동작만 보여준다.
///       회전 클립은 Root Transform Rotation을 Bake Into Pose하지 않고 Apply Root Motion도 끈 상태여야 한다
///       (그래야 클립의 회전량은 버려지고, 클립이 끝난 뒤 몸이 원래 방향으로 되돌아가지 않는다).
///       클립이 회전 시간에 맞게 끝나도록 재생 속도를 조절한다.
/// 초기화는 BossController가 Initialize()를 호출해 수행한다.
/// </summary>
public class BossAnimationModule : MonoBehaviour
{
    #region Hashes
    //Parameter Hash
    private static readonly int WalkingHash = Animator.StringToHash("Walking");
    private static readonly int MoveSpeedMultiplierHash = Animator.StringToHash("MoveSpeedMultiplier");
    private static readonly int TurnLeftHash = Animator.StringToHash("TurnLeft");
    private static readonly int TurnRightHash = Animator.StringToHash("TurnRight");
    private static readonly int TurnAroundHash = Animator.StringToHash("TurnAround");
    private static readonly int TurningHash = Animator.StringToHash("Turning");
    private static readonly int TurnMirrorHash = Animator.StringToHash("TurnMirror");
    private static readonly int TurnSpeedMultiplierHash = Animator.StringToHash("TurnSpeedMultiplier");
    private static readonly int GroggyHash = Animator.StringToHash("Groggy");
    private static readonly int ActionSpeedMultiplierHash = Animator.StringToHash("ActionSpeedMultiplier");

    //State Hash
    private static readonly int DeathStateHash = Animator.StringToHash("DeathMotion");   // 애니메이터 State 이름 (파라미터 아님)
    private static readonly int GroggyStartStateHash = Animator.StringToHash("GroggyStart");
    private static readonly int PhaseTransitionStateHash = Animator.StringToHash("Phase2_Enter");
    #endregion

    private const int BaseLayer = 0;
    private const float DefaultPhaseTransitionDuration = 1.2f;  // 포효 클립이 없을 때 쓰는 포효 시간(초). 기획 [1 ~ 1.5초]

    [Header("Walking")]
    [Tooltip("이 속도(m/s)보다 빠르게 움직이면 Walking 애니메이션을 재생한다")]
    [SerializeField, Min(0f)] private float _walkingSpeedThreshold = 0.1f;
    [Tooltip("클립의 이동 속도로 Walking 재생 속도를 맞추는 데 쓴다")]
    [SerializeField] private AnimationClip _walkClip;
    [Tooltip("Walking 재생 속도 보정 배율. 발이 미끄러지면(앞으로 밀리면 키우고, 제자리걸음이면 줄인다) 조절한다")]
    [SerializeField, Min(0.01f)] private float _walkSpeedCorrection = 1f;

    [Header("Turn Clips")]
    [Tooltip("재생 속도 계산에 클립 길이를 쓴다")]
    [SerializeField] private AnimationClip _turnLeftClip;
    [SerializeField] private AnimationClip _turnRightClip;
    [Tooltip("왼쪽으로 도는 클립. 오른쪽으로 돌 때는 미러링해서 재생한다")]
    [SerializeField] private AnimationClip _turnAroundClip;

    [Header("Turn Playback")]
    [Tooltip("회전 클립 재생 속도의 하한·상한. 회전이 매우 빠르거나 느릴 때 동작이 어색해지지 않도록 제한한다")]
    [SerializeField] private Vector2 _turnSpeedMultiplierRange = new Vector2(0.5f, 3f);
    [Tooltip("회전 애니메이션이 섞여 들어오는 동안 코드 회전을 늦추는 시간(초). 애니메이터의 Any State → Turn 전환 시간과 맞춘다")]
    [SerializeField, Min(0f)] private float _turnStartDelay = 0.15f;

    [Header("Death")]
    [Tooltip("사망 시 현재 재생 중인 동작에서 DeathMotion State로 섞여 들어가는 시간(초)")]
    [SerializeField, Min(0f)] private float _deathCrossFadeDuration = 0.2f;

    [Header("Groggy")]
    [Tooltip("그로기 시작 시 현재 재생 중인 동작에서 GroggyStart State로 섞여 들어가는 시간(초)")]
    [SerializeField, Min(0f)] private float _groggyCrossFadeDuration = 0.15f;
    [Tooltip("그로기에서 일어나는 클립. 길이로 그로기 State가 끝나는 시점을 정한다")]
    [SerializeField] private AnimationClip _groggyEndClip;

    // MEMO : 지금은 2페이즈까지라 포효 모션이 하나다. 페이즈가 3개 이상이 되면 페이즈별로 모션을 나눠야 한다
    [Header("Phase Transition")]
    [Tooltip("페이즈 전환 시 현재 재생 중인 동작에서 Phase2_Enter State로 섞여 들어가는 시간(초)")]
    [SerializeField, Min(0f)] private float _phaseTransitionCrossFadeDuration = 0.15f;
    [Tooltip("페이즈 전환 포효 클립. 길이로 전환 State가 끝나는 시점을 정한다")]
    [SerializeField] private AnimationClip _phaseTransitionClip;

    #region Properties
    public float TurnStartDelay => _turnStartDelay;

    /// <summary>
    /// GroggyEnd 클립 길이(초). 클립이 없으면 0
    /// </summary>
    public float GroggyEndDuration => _groggyEndClip != null ? _groggyEndClip.length : 0f;

    /// <summary>
    /// 페이즈 전환 포효 클립 길이(초). 클립이 없으면 기본 포효 시간
    /// </summary>
    public float PhaseTransitionDuration => _phaseTransitionClip != null ? _phaseTransitionClip.length : DefaultPhaseTransitionDuration;
    #endregion

    private Animator _animator;
    private bool _hasActionSpeedParameter;
    private float _walkClipWorldSpeed = -1f;    // Walking 클립이 재생 속도 1일 때 보여주는 월드 이동 속도(m/s). 처음 쓸 때 계산한다

    /// <summary>
    /// BossController가 Awake에서 호출한다.
    /// </summary>
    /// <returns>필수 참조가 없으면 false</returns>
    public bool Initialize(Animator animator)
    {
        _animator = animator;

        if (_animator == null || _walkClip == null || _turnLeftClip == null || _turnRightClip == null || _turnAroundClip == null)
        {
            Debug.LogError($"[{nameof(BossAnimationModule)}] Animator 또는 Walking·회전 클립이 할당되지 않았습니다.", this);
            enabled = false;
            return false;
        }

        if (!_animator.HasState(BaseLayer, DeathStateHash))
        {
            Debug.LogError($"[{nameof(BossAnimationModule)}] 애니메이터 Base Layer에 'DeathMotion' State가 없습니다. 사망 모션이 재생되지 않습니다.", this);
        }

        if (!_animator.HasState(BaseLayer, GroggyStartStateHash))
        {
            Debug.LogError($"[{nameof(BossAnimationModule)}] 애니메이터 Base Layer에 'GroggyStart' State가 없습니다. 그로기 모션이 재생되지 않습니다.", this);
        }

        if (_groggyEndClip == null)
        {
            Debug.LogWarning($"[{nameof(BossAnimationModule)}] GroggyEnd 클립이 할당되지 않았습니다. 그로기가 GroggyEnd를 기다리지 않고 끝납니다.", this);
        }

        if (!_animator.HasState(BaseLayer, PhaseTransitionStateHash))
        {
            Debug.LogError($"[{nameof(BossAnimationModule)}] 애니메이터 Base Layer에 'Phase2_Enter' State가 없습니다. 페이즈 전환 모션이 재생되지 않습니다.", this);
        }

        if (_phaseTransitionClip == null)
        {
            Debug.LogWarning($"[{nameof(BossAnimationModule)}] 페이즈 전환 클립이 할당되지 않았습니다. 포효 시간을 기본값 {DefaultPhaseTransitionDuration}초로 씁니다.", this);
        }

        _hasActionSpeedParameter = HasFloatParameter(ActionSpeedMultiplierHash);
        if (!_hasActionSpeedParameter)
        {
            Debug.LogWarning($"[{nameof(BossAnimationModule)}] 애니메이터에 'ActionSpeedMultiplier' Float 파라미터가 없습니다. 페이즈별 행동 속도 배율이 패턴 애니메이션에 적용되지 않습니다.", this);
        }

        return true;
    }

    /// <summary>
    /// 행동 속도 배율을 애니메이터의 ActionSpeedMultiplier 파라미터에 넣는다.
    /// 패턴 State가 이 파라미터를 Speed Multiplier로 쓰면 재생 속도가 배율만큼 빨라진다 (그로기·전환·사망 State에는 연결하지 않는다).
    /// </summary>
    public void SetActionSpeedMultiplier(float multiplier)
    {
        if (!_hasActionSpeedParameter) return;

        _animator.SetFloat(ActionSpeedMultiplierHash, multiplier);
    }

    private bool HasFloatParameter(int nameHash)
    {
        foreach (AnimatorControllerParameter parameter in _animator.parameters)
        {
            if (parameter.nameHash == nameHash && parameter.type == AnimatorControllerParameterType.Float) return true;
        }

        return false;
    }

    /// <summary>
    /// 이동 애니메이션을 현재 이동 속도에 맞춘다. 매 프레임 호출한다.
    /// </summary>
    public void UpdateLocomotion(float moveSpeed)
    {
        bool isWalking = moveSpeed > _walkingSpeedThreshold;
        _animator.SetBool(WalkingHash, isWalking);

        if (isWalking)
        {
            _animator.SetFloat(MoveSpeedMultiplierHash, moveSpeed / GetWalkClipWorldSpeed() * _walkSpeedCorrection);
        }
    }

    // Humanoid 클립의 averageSpeed는 아바타 기준(humanScale 1) 값이므로, 아바타 크기와 모델 스케일을 곱해 월드 속도로 바꾼다.
    // Animator가 초기화된 뒤에 읽어야 humanScale이 유효하므로 처음 쓸 때 계산한다.
    private float GetWalkClipWorldSpeed()
    {
        if (_walkClipWorldSpeed <= 0f)
        {
            float scale = _animator.isHuman ? _animator.humanScale : 1f;
            _walkClipWorldSpeed = Mathf.Max(_walkClip.averageSpeed.magnitude * scale * _animator.transform.lossyScale.y, 0.01f);
        }

        return _walkClipWorldSpeed;
    }

    /// <summary>
    /// 회전 애니메이션을 시작한다.
    /// </summary>
    /// <param name="turnAngle">회전량(도). 양수는 오른쪽, 음수는 왼쪽</param>
    /// <param name="isTurnAround">뒤돌기 클립을 쓸지</param>
    /// <param name="duration">회전 State가 끝날 때까지 걸릴 예상 시간(초). TurnStartDelay를 포함한다</param>
    public void PlayTurn(float turnAngle, bool isTurnAround, float duration)
    {
        bool isRight = turnAngle > 0f;

        AnimationClip clip;
        int triggerHash;
        if (isTurnAround)
        {
            clip = _turnAroundClip;
            triggerHash = TurnAroundHash;
        }
        else
        {
            clip = isRight ? _turnRightClip : _turnLeftClip;
            triggerHash = isRight ? TurnRightHash : TurnLeftHash;
        }

        float multiplier = duration > 0f ? clip.length / duration : _turnSpeedMultiplierRange.y;
        multiplier = Mathf.Clamp(multiplier, _turnSpeedMultiplierRange.x, _turnSpeedMultiplierRange.y);

        _animator.SetFloat(TurnSpeedMultiplierHash, multiplier);
        _animator.SetBool(TurnMirrorHash, isTurnAround && isRight);
        _animator.SetBool(TurningHash, true);
        _animator.SetTrigger(triggerHash);
    }

    /// <summary>
    /// 회전 애니메이션을 끝내고 Idle로 돌아가게 한다. 사용하지 않은 트리거도 정리한다.
    /// </summary>
    public void StopTurn()
    {
        _animator.SetBool(TurningHash, false);
        _animator.ResetTrigger(TurnLeftHash);
        _animator.ResetTrigger(TurnRightHash);
        _animator.ResetTrigger(TurnAroundHash);
    }

    /// <summary>
    /// 재생 중인 모든 동작을 끊고 사망 모션을 재생한다.
    /// 남은 트리거(패턴·회전·돌진 단계)로 사망 후 다른 State로 넘어가지 않도록 모든 트리거와 이동·회전 Bool을 정리한다.
    /// Any State 전환은 진행 중인 전환에 막힐 수 있으므로 CrossFade로 강제로 DeathMotion State에 진입한다.
    /// </summary>
    public void PlayDeath()
    {
        ClearActionParameters();
        _animator.SetBool(GroggyHash, false);

        _animator.CrossFadeInFixedTime(DeathStateHash, _deathCrossFadeDuration, BaseLayer);
    }

    /// <summary>
    /// 재생 중인 동작을 끊고 그로기 시작 모션을 재생한다. GroggyStart가 끝나면 애니메이터가 Groggy 루프로 넘어간다.
    /// 사망과 같은 이유로 트리거와 이동·회전 Bool을 정리하고 CrossFade로 강제 진입한다.
    /// </summary>
    public void PlayGroggyStart()
    {
        ClearActionParameters();
        _animator.SetBool(GroggyHash, true);

        _animator.CrossFadeInFixedTime(GroggyStartStateHash, _groggyCrossFadeDuration, BaseLayer);
    }

    /// <summary>
    /// Groggy 루프를 끝내고 GroggyEnd를 재생하게 한다. GroggyEnd가 끝나면 애니메이터가 Idle로 돌아간다.
    /// </summary>
    public void PlayGroggyEnd()
    {
        _animator.SetBool(GroggyHash, false);
    }

    /// <summary>
    /// 재생 중인 동작을 끊고 페이즈 전환 포효 모션을 재생한다. 포효가 끝나면 애니메이터가 Idle로 돌아간다.
    /// 사망과 같은 이유로 트리거와 이동·회전 Bool을 정리하고 CrossFade로 강제 진입한다.
    /// </summary>
    public void PlayPhaseTransition()
    {
        ClearActionParameters();

        _animator.CrossFadeInFixedTime(PhaseTransitionStateHash, _phaseTransitionCrossFadeDuration, BaseLayer);
    }

    // 남은 트리거(패턴·회전·돌진 단계)와 이동·회전 Bool로 강제 진입한 State에서 다른 State로 넘어가지 않도록 정리한다
    private void ClearActionParameters()
    {
        int count = _animator.parameterCount;

        for (int i = 0; i < count; i++)
        {
            AnimatorControllerParameter parameter = _animator.GetParameter(i);
            if (parameter.type == AnimatorControllerParameterType.Trigger)
            {
                _animator.ResetTrigger(parameter.nameHash);
            }
        }

        _animator.SetBool(WalkingHash, false);
        _animator.SetBool(TurningHash, false);
        _animator.SetBool(TurnMirrorHash, false);
    }
}
