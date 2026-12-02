using UnityEngine;
using UnityEngine.InputSystem;

namespace Team05.StageMap
{
    // 스테이지 맵 테스트용 카메라.
    // OverShoulder: Risk of Rain 2 방식. 카메라 위치 = 피벗 + Euler(pitch, yaw) × (어깨, 0, -거리).
    //   카메라는 조준 방향을 그대로 바라보고 피벗 주위를 돈다. 수치는 상세기획서 1번 문서 3항 값.
    //   벽에 막히면 즉시 당기고(최소 거리까지), 벽이 사라지면 천천히 원래 거리로 돌아간다.
    // Orbit: 캐릭터를 중심으로 도는 기존 3인칭 시점.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class StageMapThirdPersonCamera : MonoBehaviour
    {
        public enum ViewStyle
        {
            Orbit,
            OverShoulder,
        }

        [SerializeField] private Transform _target;
        [SerializeField] private ViewStyle _style = ViewStyle.OverShoulder;
        [SerializeField] private float _lookSensitivity = 0.14f;
        [SerializeField] private float _followSmoothTime = 0.08f;
        [SerializeField] private float _zoomSmoothTime = 0.12f;
        [SerializeField] private float _fovSharpness = 10f;
        [SerializeField] private float _collisionRadius = 0.25f;
        [SerializeField] private float _collisionPadding = 0.15f;
        [SerializeField] private LayerMask _collisionMask = Physics.DefaultRaycastLayers;

        [Header("Orbit")]
        [SerializeField] private Vector3 _targetOffset = new Vector3(0f, 1.35f, 0f);
        [SerializeField] private float _distance = 6.5f;
        [SerializeField] private float _minDistance = 2.5f;
        [SerializeField] private float _maxDistance = 12f;
        [SerializeField] private float _shoulderOffset = 0.35f;
        [SerializeField] private float _zoomSensitivity = 0.01f;
        [SerializeField] private Vector2 _pitchLimits = new Vector2(-15f, 70f);
        [SerializeField] private float _initialPitch = 22f;
        [SerializeField] private float _orbitFov = 65f;

        // 상세기획서 1번 문서 3항의 [임시값]. 밸런스 확정 전까지 인스펙터에서 조정한다.
        [Header("Over Shoulder (기획서 1-3)")]
        [Tooltip("바라보는 기준점 높이 [1.9m]")]
        [SerializeField] private Vector3 _shoulderPivotOffset = new Vector3(0f, 1.9f, 0f);
        [Tooltip("오른쪽 어깨 쪽 [0.85m]")]
        [SerializeField] private float _shoulderSide = 0.85f;
        [Tooltip("플레이어 뒤 [6.8m]")]
        [SerializeField] private float _shoulderDistance = 6.8f;
        [Tooltip("벽에 막혔을 때 최소 거리 [0.9m]")]
        [SerializeField] private float _shoulderMinDistance = 0.9f;
        [Tooltip("위아래 회전 [-26° ~ 60°]. 양수 = 아래를 봄")]
        [SerializeField] private Vector2 _shoulderPitchLimits = new Vector2(-26f, 60f);
        [SerializeField] private float _shoulderInitialPitch = 10f;
        [Tooltip("벽이 사라진 뒤 원래 거리로 돌아가는 시간")]
        [SerializeField] private float _shoulderRecoverTime = 0.5f;
        [SerializeField] private float _shoulderFov = 60f;
        [Tooltip("조준 레이 최대 거리 [90m]")]
        [SerializeField] private float _aimMaxDistance = 90f;
        [SerializeField] private bool _showCrosshair = true;

        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private Camera _camera;
        private Vector3 _pivot;
        private Vector3 _followVelocity;
        private Vector3 _overviewPosition;
        private Quaternion _overviewRotation;
        private bool _overviewOrthographic;
        private float _overviewSize;
        private float _yaw;
        private float _pitch;
        private float _zoomDistance;
        private float _zoomVelocity;
        private float _resolvedDistance;
        private float _collisionVelocity;
        private bool _overview;
        private bool _cursorCaptured;
        private bool _captureBeforeOverview;
        private bool _initialized;

        public float Yaw => _yaw;
        public bool IsOverview => _overview;
        public ViewStyle Style => _style;
        // OverShoulder에서는 캐릭터가 조준 방향(카메라 yaw)을 바라본다.
        public bool FacesCameraYaw => _style == ViewStyle.OverShoulder;
        // 화면 중앙 십자선으로 나가는 광선.
        public Ray AimRay => _camera != null
            ? _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(transform.position, transform.forward);

        // 십자선 방향으로 처음 닿는 지점 (없으면 최대 거리 지점). 공격 방향 = 손 위치 → 이 지점.
        public Vector3 GetAimPoint()
        {
            var ray = AimRay;
            var count = Physics.RaycastNonAlloc(ray, _hits, _aimMaxDistance, _collisionMask, QueryTriggerInteraction.Ignore);
            var best = _aimMaxDistance;
            for (var i = 0; i < count; i++)
            {
                if (_target != null && (_hits[i].transform == _target || _hits[i].transform.IsChildOf(_target)))
                    continue;
                best = Mathf.Min(best, _hits[i].distance);
            }
            return ray.GetPoint(best);
        }

        private Vector2 PitchLimits => _style == ViewStyle.OverShoulder ? _shoulderPitchLimits : _pitchLimits;
        private Vector3 PivotOffset => _style == ViewStyle.OverShoulder ? _shoulderPivotOffset : _targetOffset;
        private float TargetFov => _style == ViewStyle.OverShoulder ? _shoulderFov : _orbitFov;
        private float RecoverTime => _style == ViewStyle.OverShoulder ? _shoulderRecoverTime : _zoomSmoothTime;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_target == null)
            {
                Debug.LogWarning("Stage map camera needs a player target.", this);
                enabled = false;
                return;
            }
            _overviewPosition = transform.position;
            _overviewRotation = transform.rotation;
            _overviewOrthographic = _camera.orthographic;
            _overviewSize = _camera.orthographicSize;
            _yaw = _target.eulerAngles.y;
            _pitch = _style == ViewStyle.OverShoulder ? _shoulderInitialPitch : _initialPitch;
            _distance = Mathf.Clamp(_distance, _minDistance, _maxDistance);
            _camera.orthographic = false;
            _camera.fieldOfView = TargetFov;
            _camera.nearClipPlane = 0.1f;
            _initialized = true;
        }

        private void Start()
        {
            if (!_initialized)
                return;
            CaptureCursor(true);
            SnapToTarget();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
                ToggleOverview();
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                CaptureCursor(false);
            if (_overview)
                return;
            if (keyboard != null && keyboard.vKey.wasPressedThisFrame)
                SetStyle(_style == ViewStyle.OverShoulder ? ViewStyle.Orbit : ViewStyle.OverShoulder);
            if (mouse == null)
                return;
            if (!_cursorCaptured && mouse.leftButton.wasPressedThisFrame && Application.isFocused)
                CaptureCursor(true);
            if (_cursorCaptured || mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue();
                var limits = PitchLimits;
                _yaw = Mathf.Repeat(_yaw + delta.x * _lookSensitivity, 360f);
                _pitch = Mathf.Clamp(_pitch - delta.y * _lookSensitivity, limits.x, limits.y);
            }
            if (_style == ViewStyle.Orbit)
                _distance = Mathf.Clamp(_distance - mouse.scroll.ReadValue().y * _zoomSensitivity, _minDistance, _maxDistance);
        }

        private void LateUpdate()
        {
            if (!_initialized || _target == null || _overview)
                return;
            var targetPivot = _target.position + PivotOffset;
            if (Vector3.Distance(_pivot, targetPivot) > 15f)
            {
                _pivot = targetPivot;
                _followVelocity = Vector3.zero;
            }
            _pivot = Vector3.SmoothDamp(_pivot, targetPivot, ref _followVelocity, _followSmoothTime);
            _zoomDistance = Mathf.SmoothDamp(_zoomDistance, _distance, ref _zoomVelocity, _zoomSmoothTime);

            ComputeBoom(out var origin, out var direction, out var wantedDistance);
            var allowedDistance = ClampToMinDistance(GetClearDistance(origin, direction, wantedDistance));
            if (allowedDistance < _resolvedDistance)
            {
                _resolvedDistance = allowedDistance;
                _collisionVelocity = 0f;
            }
            else
            {
                _resolvedDistance = Mathf.SmoothDamp(_resolvedDistance, allowedDistance, ref _collisionVelocity, RecoverTime);
            }
            ApplyPose(origin, direction);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, TargetFov, 1f - Mathf.Exp(-_fovSharpness * Time.deltaTime));
        }

        // 카메라가 놓일 선분(시작점, 방향, 원하는 길이)을 계산한다.
        private void ComputeBoom(out Vector3 origin, out Vector3 direction, out float distance)
        {
            var look = Quaternion.Euler(_pitch, _yaw, 0f);
            // 두 시점 모두 피벗 기준 궤도: 피벗 + 회전 × 로컬 오프셋. 아래를 보면 카메라가 뒤쪽 위로 올라간다.
            var local = _style == ViewStyle.OverShoulder
                ? new Vector3(_shoulderSide, 0f, -_shoulderDistance)
                : new Vector3(_shoulderOffset, 0f, -_zoomDistance);
            var offset = look * local;
            origin = _pivot;
            direction = offset.normalized;
            distance = offset.magnitude;
        }

        private void ApplyPose(Vector3 origin, Vector3 direction)
        {
            transform.position = origin + direction * _resolvedDistance;
            transform.rotation = _style == ViewStyle.OverShoulder
                ? Quaternion.Euler(_pitch, _yaw, 0f)
                : Quaternion.LookRotation(_pivot - transform.position, Vector3.up);
        }

        private float GetClearDistance(Vector3 origin, Vector3 direction, float distance)
        {
            var count = Physics.SphereCastNonAlloc(origin, _collisionRadius, direction, _hits, distance, _collisionMask, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (_hits[i].transform == _target || _hits[i].transform.IsChildOf(_target))
                    continue;
                distance = Mathf.Min(distance, Mathf.Max(0.1f, _hits[i].distance - _collisionPadding));
            }
            return distance;
        }

        private float ClampToMinDistance(float distance) =>
            _style == ViewStyle.OverShoulder ? Mathf.Max(distance, _shoulderMinDistance) : distance;

        public void SetStyle(ViewStyle style)
        {
            if (_style == style)
                return;
            _style = style;
            var limits = PitchLimits;
            _pitch = Mathf.Clamp(_pitch, limits.x, limits.y);
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (!_initialized || _target == null)
                return;
            _pivot = _target.position + PivotOffset;
            _followVelocity = Vector3.zero;
            _zoomVelocity = 0f;
            _collisionVelocity = 0f;
            _zoomDistance = _distance;
            _resolvedDistance = 0f;
            if (_overview)
                return;
            ComputeBoom(out var origin, out var direction, out var wantedDistance);
            _resolvedDistance = ClampToMinDistance(GetClearDistance(origin, direction, wantedDistance));
            ApplyPose(origin, direction);
            _camera.fieldOfView = TargetFov;
        }

        private void ToggleOverview()
        {
            _overview = !_overview;
            if (_overview)
            {
                _captureBeforeOverview = _cursorCaptured;
                CaptureCursor(false);
                _camera.orthographic = _overviewOrthographic;
                _camera.orthographicSize = _overviewSize;
                transform.SetPositionAndRotation(_overviewPosition, _overviewRotation);
            }
            else
            {
                _camera.orthographic = false;
                CaptureCursor(_captureBeforeOverview);
                SnapToTarget();
            }
        }

        private void CaptureCursor(bool capture)
        {
            _cursorCaptured = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private void OnGUI()
        {
            if (!_initialized || _overview || !_showCrosshair || _style != ViewStyle.OverShoulder)
                return;
            const float gap = 4f, length = 7f, thickness = 2f;
            var cx = Screen.width * 0.5f;
            var cy = Screen.height * 0.5f;
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            var tex = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(cx - gap - length, cy - thickness * 0.5f, length, thickness), tex);
            GUI.DrawTexture(new Rect(cx + gap, cy - thickness * 0.5f, length, thickness), tex);
            GUI.DrawTexture(new Rect(cx - thickness * 0.5f, cy - gap - length, thickness, length), tex);
            GUI.DrawTexture(new Rect(cx - thickness * 0.5f, cy + gap, thickness, length), tex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), tex);
            GUI.color = previous;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CaptureCursor(false);
        }

        private void OnDisable()
        {
            if (_initialized)
                CaptureCursor(false);
        }
    }
}
