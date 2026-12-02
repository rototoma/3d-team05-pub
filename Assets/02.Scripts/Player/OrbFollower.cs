using UnityEngine;

/// <summary>
/// 오브 무기의 위치를 플레이어 애니메이션 상태에 따라 정한다. 오브 자신의 회전은 바꾸지 않고 위치만 반영한다.
/// - Idle: 오른손 바닥(R_equip_joint)에서 손바닥 법선 방향으로 일정 거리 떨어진 곳에서 둥실둥실 떠다님
/// - 기본공격(상체 레이어 모션 중): 같은 손바닥 위치를 떠다니지 않고 그대로 따라감
/// - 뛰기(Move): 오른쪽 어깨 위에서 둥실둥실 떠다니되, 플레이어 오른쪽으로 조금 더 치우침
/// - 회피(Dodge): 플레이어 중심 기준 오른쪽 위에서 둥실둥실 떠다님
/// 위치 사이는 짧은 시간 동안 부드럽게 오간다. 애니메이션이 본을 움직인 뒤에 따라가도록 LateUpdate에서 갱신한다.
/// </summary>
public class OrbFollower : MonoBehaviour
{
    private const string UpperBodyLayerName = "UpperBody";
    private const string FullBodyLayerName = "FullBody";
    // 빛 기본공격(오른팔만 쓰는 마스크)이 재생되는 레이어
    private const string LightBasicLayerName = "LightBasicAttack";

    private static readonly int RunStateHash = Animator.StringToHash("Run");
    private static readonly int WalkStateHash = Animator.StringToHash("Walk");
    private static readonly int DodgeStateHash = Animator.StringToHash("Dodge");
    private static readonly int EmptyStateHash = Animator.StringToHash("Empty");

    private enum OrbPose
    {
        // Idle: 손바닥 위치에서 둥실둥실 떠다님
        Palm,
        Run,
        Dodge,
        // 기본공격 모션 중: 손바닥 위치를 그대로 따라감(떠다니지 않음)
        Attack
    }

    private const int PoseCount = 4;

    [Header("Palm")]
    [SerializeField] private Transform _target;
    // 대상 본에서 떨어진 거리(m)
    [SerializeField] private float _distance = 0.5f;
    // 손바닥에서 나오는 법선 방향. 대상 본의 로컬 축 기준이다(R_equip_joint는 손가락이 -Z, 손바닥 쪽이 +Y).
    [SerializeField] private Vector3 _palmNormalLocal = Vector3.up;

    [Header("Run")]
    [SerializeField] private Transform _shoulder;
    // 어깨 위로 띄우는 높이(m)
    [SerializeField] private float _hoverHeight = 0.45f;
    // 어깨 위치에서 플레이어 오른쪽으로 더 치우치는 거리(m)
    [SerializeField] private float _runRightOffset = 0.1f;

    [Header("Dodge")]
    // 플레이어 중심(CharacterController 중심)에서 오른쪽·위로 떨어지는 거리(m)
    [SerializeField] private float _dodgeRightOffset = 0.5f;
    [SerializeField] private float _dodgeUpOffset = 0.5f;

    [Header("Hover")]
    // Idle·뛰기·회피 중 떠다니는 폭(m)과 속도(Hz)
    [SerializeField] private float _bobAmplitude = 0.06f;
    [SerializeField] private float _bobFrequency = 1.2f;
    // Idle일 때의 속도(Hz). 뛰기·회피의 절반 주기(2배 빠름)이다.
    [SerializeField] private float _idleBobFrequency = 0.6f;

    [Header("Blend")]
    // 위치 사이를 오가는 데 걸리는 시간(초)
    [SerializeField] private float _transitionTime = 0.2f;

    [Header("Inertia")]
    // 움직임이 시작·멈출 때 오브 속도가 목표 속도를 뒤늦게 따라가는 시간(초). 0이면 관성 없이 바로 붙는다.
    [SerializeField] private float _followDelay = 0.1f;
    // 계속 움직이는 동안 남은 거리 차이를 메우는 시간(초). 작을수록 빨리 제 위치로 붙는다.
    [SerializeField] private float _catchUpTime = 0.08f;

    private Animator _animator;
    private CharacterController _controller;
    private int _upperBodyLayer = -1;
    private int _lightBasicLayer = -1;
    private int _fullBodyLayer = -1;
    // 각 위치의 비중. 현재 자세는 1로, 나머지는 0으로 향한다.
    private readonly float[] _weights = new float[PoseCount];
    private Vector3 _velocity;
    private Vector3 _smoothedPosition;
    private Vector3 _previousGoal;
    private bool _hasPosition;
    private float _shakeAmplitude;

    /// <summary>
    /// 오브를 제자리에서 떨리게 한다. amplitude는 떨리는 폭(m)이고 0이면 멈춘다.
    /// 떨림은 화면에 놓는 위치에만 더하고 따라가는 기준 위치에는 쌓이지 않는다.
    /// </summary>
    public void SetShake(float amplitude)
    {
        _shakeAmplitude = Mathf.Max(0f, amplitude);
    }

    private void OnEnable()
    {
        // 다시 켜질 때 이전 위치에서 끌려오지 않게 첫 프레임에 바로 놓는다.
        _hasPosition = false;
    }

    private void Awake()
    {
        _animator = GetComponentInParent<Animator>();
        _controller = GetComponentInParent<CharacterController>();
        if (_animator != null)
        {
            _upperBodyLayer = _animator.GetLayerIndex(UpperBodyLayerName);
            _lightBasicLayer = _animator.GetLayerIndex(LightBasicLayerName);
            _fullBodyLayer = _animator.GetLayerIndex(FullBodyLayerName);
        }

        _weights[(int)OrbPose.Palm] = 1f;
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            return;
        }

        OrbPose pose = GetPose();
        float step = _transitionTime > 0f ? Time.deltaTime / _transitionTime : 1f;
        for (int i = 0; i < PoseCount; i++)
        {
            _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)pose ? 1f : 0f, step);
        }

        Vector3 goal = BlendPosition();
        if (!_hasPosition)
        {
            // 첫 프레임은 목표 위치에 바로 놓는다.
            _hasPosition = true;
            _velocity = Vector3.zero;
            _previousGoal = goal;
            _smoothedPosition = goal;
            transform.position = goal;
            return;
        }

        // 관성은 위치가 아니라 속도에 건다. 움직이기 시작하거나 멈출 때만 오브가 뒤늦게 반응하고,
        // 같은 속도로 계속 움직이는 동안에는 오브 속도가 목표 속도와 같아져 뒤처짐이 쌓이지 않는다.
        // 오브는 플레이어의 자식이라 transform.position은 플레이어와 함께 움직이므로,
        // 이전 프레임에 계산해 둔 월드 위치(_smoothedPosition)에서 출발한다.
        float deltaTime = Time.deltaTime;
        if (deltaTime > 0f)
        {
            Vector3 goalVelocity = (goal - _previousGoal) / deltaTime;
            float velocityBlend = _followDelay > 0f ? 1f - Mathf.Exp(-deltaTime / _followDelay) : 1f;
            _velocity = Vector3.Lerp(_velocity, goalVelocity, velocityBlend);
            _smoothedPosition += _velocity * deltaTime;

            // 속도가 같아져도 남아 있는 거리 차이는 빠르게 메운다.
            float catchUpBlend = _catchUpTime > 0f ? 1f - Mathf.Exp(-deltaTime / _catchUpTime) : 1f;
            _smoothedPosition = Vector3.Lerp(_smoothedPosition, goal, catchUpBlend);
        }

        _previousGoal = goal;
        transform.position = _smoothedPosition + GetShakeOffset();
    }

    private Vector3 GetShakeOffset()
    {
        return _shakeAmplitude > 0f ? Random.insideUnitSphere * _shakeAmplitude : Vector3.zero;
    }

    // 비중을 부드럽게 한 뒤 가중 평균으로 위치를 섞는다.
    private Vector3 BlendPosition()
    {
        Vector3 sum = Vector3.zero;
        float total = 0f;
        for (int i = 0; i < PoseCount; i++)
        {
            float weight = Mathf.SmoothStep(0f, 1f, _weights[i]);
            if (weight <= 0f)
            {
                continue;
            }

            sum += GetPosition((OrbPose)i) * weight;
            total += weight;
        }

        return total > 0f ? sum / total : GetPosition(OrbPose.Palm);
    }

    private Vector3 GetPosition(OrbPose pose)
    {
        switch (pose)
        {
            case OrbPose.Run:
                return GetRunPosition();
            case OrbPose.Dodge:
                return GetDodgePosition();
            case OrbPose.Attack:
                return GetPalmPosition();
            default:
                return GetPalmPosition() + GetPlayerTransform().up * GetBob(_idleBobFrequency);
        }
    }

    private Vector3 GetPalmPosition()
    {
        Vector3 normal = _target.TransformDirection(_palmNormalLocal.normalized);
        return _target.position + normal * _distance;
    }

    private Vector3 GetRunPosition()
    {
        if (_shoulder == null)
        {
            return GetPalmPosition();
        }

        Transform player = GetPlayerTransform();
        return _shoulder.position + player.up * (_hoverHeight + GetBob()) + player.right * _runRightOffset;
    }

    private Vector3 GetDodgePosition()
    {
        Transform player = GetPlayerTransform();
        Vector3 center = _controller != null ? player.TransformPoint(_controller.center) : player.position;
        return center + player.right * _dodgeRightOffset + player.up * (_dodgeUpOffset + GetBob());
    }

    private Transform GetPlayerTransform()
    {
        return transform.parent != null ? transform.parent : transform;
    }

    private float GetBob()
    {
        return GetBob(_bobFrequency);
    }

    private float GetBob(float frequency)
    {
        return Mathf.Sin(Time.time * frequency * Mathf.PI * 2f) * _bobAmplitude;
    }

    // 회피 중이면 Dodge, 기본공격 모션 중이면 Attack, 그 밖에는 뛰는 중일 때만 Run(Idle은 Palm).
    private OrbPose GetPose()
    {
        if (_animator == null)
        {
            return OrbPose.Palm;
        }

        if (_fullBodyLayer >= 0 && IsInState(_fullBodyLayer, DodgeStateHash))
        {
            return OrbPose.Dodge;
        }

        if (_upperBodyLayer >= 0 && IsPlayingUpperBodyMotion())
        {
            return OrbPose.Attack;
        }

        return (IsInState(0, RunStateHash) || IsInState(0, WalkStateHash)) ? OrbPose.Run : OrbPose.Palm;
    }

    // 상체 레이어나 빛 기본공격 레이어가 Empty가 아닌 모션을 재생 중이거나 그쪽으로 넘어가는 중인지
    private bool IsPlayingUpperBodyMotion()
    {
        return IsPlayingMotion(_upperBodyLayer) || IsPlayingMotion(_lightBasicLayer);
    }

    private bool IsPlayingMotion(int layer)
    {
        if (layer < 0)
        {
            return false;
        }

        if (_animator.GetCurrentAnimatorStateInfo(layer).shortNameHash != EmptyStateHash)
        {
            return true;
        }

        return _animator.IsInTransition(layer)
               && _animator.GetNextAnimatorStateInfo(layer).shortNameHash != EmptyStateHash;
    }

    // 해당 레이어의 현재 상태, 또는 전환 중이면 다음 상태가 stateHash인지
    private bool IsInState(int layer, int stateHash)
    {
        if (_animator.GetCurrentAnimatorStateInfo(layer).shortNameHash == stateHash)
        {
            return true;
        }

        return _animator.IsInTransition(layer)
               && _animator.GetNextAnimatorStateInfo(layer).shortNameHash == stateHash;
    }
}