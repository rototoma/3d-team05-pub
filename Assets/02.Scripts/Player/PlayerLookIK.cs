using UnityEngine;

/// <summary>
/// 공격·스킬 모션 중에 상체와 머리가 카메라가 보는 정면을 향하도록 Animator Look At IK를 건다.
/// 옆으로 이동하면서 공격할 때 이동 애니메이션 때문에 상체가 정면을 안 보는 문제를 줄이기 위한 것이다.
/// Animator 컨트롤러에서 상체를 움직이는 레이어(UpperBody, FullBody)의 IK Pass가 켜져 있어야 OnAnimatorIK이 불린다.
/// 수치는 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(Animator), typeof(PlayerAim))]
public class PlayerLookIK : MonoBehaviour
{
    private const string UpperBodyLayerName = "UpperBody";
    private const string FullBodyLayerName = "FullBody";
    private const string LightBasicLayerName = "LightBasicAttack";
    // 상체 레이어에서 아무 동작도 하지 않는 상태, 전신 레이어의 회피 상태 이름
    private const string EmptyStateName = "Empty";
    private const string DodgeStateName = "Dodge";

    [Header("Weight")]
    // 전체 적용 비중. 공격·스킬 중에만 1로 올라간다.
    [SerializeField, Range(0f, 1f)] private float _weight = 1f;
    // 상체(척추)를 돌리는 비중
    [SerializeField, Range(0f, 1f)] private float _bodyWeight = 0.3f;
    // 머리를 돌리는 비중
    [SerializeField, Range(0f, 1f)] private float _headWeight = 0.7f;
    // 클수록 돌릴 수 있는 각도가 좁아진다. 0이면 제한 없음, 1이면 거의 돌지 않음
    [SerializeField, Range(0f, 1f)] private float _clampWeight = 0.5f;

    [Header("Look")]
    // 카메라 정면 방향으로 이만큼 떨어진 점을 바라본다. 가까운 조준점에 몸이 과하게 꺾이지 않도록 고정 거리를 쓴다.
    [SerializeField] private float _lookDistance = 30f;
    // 켜지고 꺼질 때 걸리는 시간(초)
    [SerializeField] private float _blendTime = 0.15f;

    private Animator _animator;
    private PlayerAim _aim;
    private int _upperBodyLayer = -1;
    private int _fullBodyLayer = -1;
    private int _lightBasicLayer = -1;
    private float _currentWeight;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _aim = GetComponent<PlayerAim>();
        _upperBodyLayer = _animator.GetLayerIndex(UpperBodyLayerName);
        _fullBodyLayer = _animator.GetLayerIndex(FullBodyLayerName);
        _lightBasicLayer = _animator.GetLayerIndex(LightBasicLayerName);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        // 레이어마다 불리지만 값은 한 번만 갱신한다.
        if (layerIndex == FirstIkLayer())
        {
            float target = IsActing() ? _weight : 0f;
            float step = _blendTime > 0f ? Time.deltaTime / _blendTime : 1f;
            _currentWeight = Mathf.MoveTowards(_currentWeight, target, step);
        }

        if (_currentWeight <= 0f)
        {
            return;
        }

        Transform cameraTransform = _aim.CameraTransform;
        Vector3 lookPoint = cameraTransform.position + cameraTransform.forward * _lookDistance;

        _animator.SetLookAtWeight(_currentWeight, _bodyWeight, _headWeight, 0f, _clampWeight);
        _animator.SetLookAtPosition(lookPoint);
    }

    // OnAnimatorIK이 가장 먼저 불리는 레이어 번호
    private int FirstIkLayer()
    {
        return _upperBodyLayer >= 0 ? _upperBodyLayer : _fullBodyLayer;
    }

    // 공격·스킬 모션이 재생 중이거나 막 넘어가는 중인지. 상체 레이어가 Empty가 아니거나 전신 레이어에서 회피가 아닌 모션이 돌면 참이다.
    private bool IsActing()
    {
        return IsLayerActing(_upperBodyLayer) || IsLayerActing(_fullBodyLayer) || IsLayerActing(_lightBasicLayer);
    }

    private bool IsLayerActing(int layer)
    {
        if (layer < 0)
        {
            return false;
        }

        AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(layer);
        if (_animator.IsInTransition(layer))
        {
            // 들어가는 중인 상태가 동작이면 미리 켠다.
            AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(layer);
            return !next.IsName(EmptyStateName) && !next.IsName(DodgeStateName);
        }

        return !current.IsName(EmptyStateName) && !current.IsName(DodgeStateName);
    }
}
