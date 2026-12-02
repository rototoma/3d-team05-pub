using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이어 뒤쪽 위에 고정되는 숄더뷰 3인칭 카메라.
/// 마우스 이동으로 시점(좌우 무제한, 상하 제한)을 돌리고, 카메라는 항상 그 방향을 바라본다.
/// 지형·장애물에 막히면 플레이어 쪽으로 당겨진다.
/// 수치는 기획 문서(플레이어 조작 & 전투 3번) 기준이며 모두 미확정 값이다.
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform _target;
    [Tooltip("바라보는 기준점의 높이 (타겟 발 기준)")]
    [SerializeField] private float _pivotHeight = 1.9f;

    [Header("Shoulder View")]
    [Tooltip("기준점에서 뒤로 떨어진 거리")]
    [SerializeField] private float _distance = 3.4f;
    [Tooltip("오른쪽 어깨 쪽으로 치우친 거리")]
    [SerializeField] private float _shoulderOffset = 0.85f;

    [Header("Look")]
    [Tooltip("마우스 1px당 회전량 (rad)")]
    [SerializeField] private float _sensitivity = 0.0024f;
    [Tooltip("양수 = 아래를 내려다봄")]
    [SerializeField] private float _minPitch = -26f;
    [SerializeField] private float _maxPitch = 60f;

    [Header("Collision")]
    [SerializeField] private LayerMask _collisionMask = ~0;
    [SerializeField] private float _collisionRadius = 0.2f;
    [Tooltip("장애물에 막혀도 기준점에서 이보다 가까워지지 않는다")]
    [SerializeField] private float _minDistance = 0.9f;

    [Header("Skill Feedback")]
    [Tooltip("흔들림 속도. 클수록 잘게 떤다")]
    [SerializeField] private float _shakeFrequency = 28f;
    [Tooltip("줌이 목표 값을 따라가는 속도")]
    [SerializeField] private float _zoomSmoothing = 12f;

    [Header("Motion Blur")]
    [Tooltip("순간 흔들림과 함께 켜는 모션 블러 Volume. 비워 두면 카메라 자식에서 찾고, 없으면 블러 없이 흔들기만 한다")]
    [SerializeField] private VFXVolumeController _motionBlurVolume;
    [Tooltip("순간 흔들림이 시작될 때 흔들림 지속 시간만큼 모션 블러를 켠다")]
    [SerializeField] private bool _motionBlurOnShake = true;

    private const int HitBufferSize = 8;

    private readonly RaycastHit[] _hits = new RaycastHit[HitBufferSize];
    private float _yaw;
    private float _pitch;

    private Camera _cam;
    private float _baseFov;

    // 순간 흔들림(시간이 지나며 약해짐)과 지속 흔들림(해제할 때까지 유지)
    private float _shakeAmplitude;
    private float _shakeDuration;
    private float _shakeTimer;
    private float _sustainedShake;

    // FOV 변화량(도). 음수 = 줌인. 지속값은 따라가고, 순간값은 시간이 지나며 0으로 돌아온다.
    private float _sustainedZoom;
    private float _currentSustainedZoom;
    private float _punchStart;
    private float _punchDuration;
    private float _punchTimer;

    #region Properties
    /// <summary>씬의 카메라. 스킬이 흔들림·줌을 요청할 때 쓴다.</summary>
    public static CameraController Instance { get; private set; }

    /// <summary>시점의 좌우 각도(도). 플레이어가 조준 방향을 바라볼 때 사용한다.</summary>
    public float Yaw => _yaw;
    /// <summary>시점의 상하 각도(도). 양수 = 아래.</summary>
    public float Pitch => _pitch;
    /// <summary>카메라가 따라가는 대상. 스킬 연출처럼 잠시 다른 곳을 비출 때 바꾸고, 끝나면 원래 대상으로 되돌린다.</summary>
    public Transform Target
    {
        get => _target;
        set => _target = value;
    }
    #endregion

    /// <summary>
    /// 순간 흔들림. 세기(m)가 시간에 따라 줄어든다. 더 센 흔들림이 진행 중이면 그쪽을 유지한다.
    /// 흔들림이 새로 적용되면 같은 시간 동안 모션 블러 Volume도 켠다(남은 블러 시간은 덮어쓴다).
    /// </summary>
    public void Shake(float amplitude, float duration)
    {
        if (duration <= 0f || amplitude <= CurrentShake())
        {
            return;
        }

        _shakeAmplitude = amplitude;
        _shakeDuration = duration;
        _shakeTimer = duration;

        if (_motionBlurOnShake && _motionBlurVolume != null)
        {
            _motionBlurVolume.Activate(duration);
        }
    }

    /// <summary>지속 흔들림. 0을 주면 멈춘다. 광선처럼 유지되는 스킬에 쓴다.</summary>
    public void SetSustainedShake(float amplitude)
    {
        _sustainedShake = Mathf.Max(0f, amplitude);
    }

    /// <summary>순간 줌. fovDelta가 음수면 줌인, 양수면 줌아웃. 빠르게 변한 뒤 duration 동안 원래대로 돌아온다.</summary>
    public void Punch(float fovDelta, float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        _punchStart = fovDelta;
        _punchDuration = duration;
        _punchTimer = duration;
    }

    /// <summary>지속 줌. 0을 주면 원래대로 돌아온다.</summary>
    public void SetSustainedZoom(float fovDelta)
    {
        _sustainedZoom = fovDelta;
    }

    private float CurrentShake()
    {
        return _shakeTimer > 0f ? _shakeAmplitude * (_shakeTimer / _shakeDuration) : 0f;
    }

    private void Awake()
    {
        Instance = this;
        _cam = GetComponent<Camera>();
        if (_cam != null)
        {
            _baseFov = _cam.fieldOfView;
        }

        if (_motionBlurVolume == null)
        {
            _motionBlurVolume = GetComponentInChildren<VFXVolumeController>(true);
        }

        if (_target == null)
        {
            Debug.LogError($"[{nameof(CameraController)}] Target이 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        Vector3 euler = transform.eulerAngles;
        _yaw = euler.y;
        _pitch = Mathf.Clamp(NormalizeAngle(euler.x), _minPitch, _maxPitch);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        LockCursor();
    }

    private void LateUpdate()
    {
        HandleLook();
        ApplyPosition();
    }

    private void HandleLook()
    {
        // 증강을 고르는 동안에는 시점을 돌리지 않고, 카드를 누르는 클릭으로 커서를 다시 고정하지도 않는다.
        if (PlayerManager.IsInputBlocked)
        {
            return;
        }

        // 커서 고정이 풀린 상태(ESC 등)에서는 시점을 돌리지 않고, 클릭하면 다시 고정한다.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
            return;
        }

        if (Mouse.current == null)
        {
            return;
        }

        Vector2 delta = Mouse.current.delta.ReadValue();
        float step = _sensitivity * Mathf.Rad2Deg;

        _yaw += delta.x * step;
        _pitch = Mathf.Clamp(_pitch - delta.y * step, _minPitch, _maxPitch);
    }

    private void ApplyPosition()
    {
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 pivot = _target.position + Vector3.up * _pivotHeight;

        // 어깨 오프셋과 뒤쪽 거리를 카메라 방향 기준으로 적용한다. 회전은 시점과 같아서 화면 중앙이 조준 방향이 된다.
        Vector3 offset = rotation * new Vector3(_shoulderOffset, 0f, -_distance);
        float length = offset.magnitude;
        Vector3 direction = offset / length;

        float allowed = ClampByObstacle(pivot, direction, length);

        transform.SetPositionAndRotation(pivot + direction * allowed + rotation * ShakeOffset(), rotation);
        ApplyZoom();
    }

    // 화면 가로·세로로만 흔든다. 회전은 건드리지 않아 조준 방향과 십자선은 그대로다.
    private Vector3 ShakeOffset()
    {
        float dt = Time.unscaledDeltaTime;
        _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);

        float amplitude = Mathf.Max(CurrentShake(), _sustainedShake);
        if (amplitude <= 0f)
        {
            return Vector3.zero;
        }

        float t = Time.unscaledTime * _shakeFrequency;
        float x = Mathf.PerlinNoise(t, 0.37f) * 2f - 1f;
        float y = Mathf.PerlinNoise(0.91f, t) * 2f - 1f;
        return new Vector3(x, y, 0f) * amplitude;
    }

    private void ApplyZoom()
    {
        if (_cam == null)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;
        _currentSustainedZoom = Mathf.Lerp(_currentSustainedZoom, _sustainedZoom, 1f - Mathf.Exp(-_zoomSmoothing * dt));

        // 순간 줌은 앞 20% 동안 목표까지 빠르게 가고, 나머지 시간 동안 부드럽게 돌아온다.
        float punch = 0f;
        if (_punchTimer > 0f)
        {
            _punchTimer = Mathf.Max(0f, _punchTimer - dt);
            float progress = 1f - _punchTimer / _punchDuration;
            const float attack = 0.2f;
            float weight = progress < attack
                ? progress / attack
                : Mathf.SmoothStep(1f, 0f, (progress - attack) / (1f - attack));
            punch = _punchStart * weight;
        }

        _cam.fieldOfView = _baseFov + _currentSustainedZoom + punch;
    }

    // 기준점에서 카메라 방향으로 구를 쏴서, 타겟 자신을 제외하고 처음 닿는 곳까지로 거리를 줄인다.
    private float ClampByObstacle(Vector3 pivot, Vector3 direction, float length)
    {
        int count = Physics.SphereCastNonAlloc(
            pivot, _collisionRadius, direction, _hits, length, _collisionMask, QueryTriggerInteraction.Ignore);

        float nearest = length;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.transform.IsChildOf(_target))
            {
                continue;
            }
            if (hit.distance > 0f && hit.distance < nearest)
            {
                nearest = hit.distance;
            }
        }

        return Mathf.Max(nearest, Mathf.Min(_minDistance, length));
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 0~360 범위의 오일러 각을 -180~180으로 바꾼다.
    private static float NormalizeAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }
}
