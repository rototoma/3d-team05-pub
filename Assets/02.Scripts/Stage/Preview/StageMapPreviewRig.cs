using UnityEngine;
using UnityEngine.InputSystem;

namespace Team05.StageMap
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class StageMapPreviewRig : MonoBehaviour
    {
        [SerializeField] private Camera _previewCamera;
        [SerializeField] private float _moveSpeed = 6f;
        [SerializeField] private float _aimTurnSharpness = 18f;
        private CharacterController _controller;
        private StageMapThirdPersonCamera _thirdPersonCamera;
        private Vector3 _startPosition;
        private float _verticalSpeed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _startPosition = transform.position;
            if (_previewCamera == null)
                _previewCamera = Camera.main;
            if (_previewCamera == null)
                return;
            _thirdPersonCamera = _previewCamera.GetComponent<StageMapThirdPersonCamera>();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                ResetPreview();
            var input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                input.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            }
            input = Vector2.ClampMagnitude(input, 1f);

            var yaw = _thirdPersonCamera != null ? _thirdPersonCamera.Yaw : 0f;
            var move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

            if (_thirdPersonCamera != null && _thirdPersonCamera.FacesCameraYaw && !_thirdPersonCamera.IsOverview)
            {
                // 어깨 너머 시점: 몸은 항상 조준 방향(수평)을 봄 (기획서 1-3). 좌우·뒤 이동은 옆걸음·뒷걸음.
                var aim = Quaternion.Euler(0f, yaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, aim, 1f - Mathf.Exp(-_aimTurnSharpness * Time.deltaTime));
            }
            else if (move.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 12f * Time.deltaTime);
            }
            if (_controller.isGrounded && _verticalSpeed < 0f)
                _verticalSpeed = -2f;
            _verticalSpeed = Mathf.Max(_verticalSpeed - 20f * Time.deltaTime, -35f);
            _controller.Move((move * _moveSpeed + Vector3.up * _verticalSpeed) * Time.deltaTime);
            if (transform.position.y < -8f)
                ResetPreview();
        }

        public void ResetPreview()
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(_startPosition, Quaternion.identity);
            _controller.enabled = true;
            _verticalSpeed = 0f;
            if (_thirdPersonCamera != null)
                _thirdPersonCamera.SnapToTarget();
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(16, 16, 980, 34), "MAP PREVIEW  |  WASD move   Mouse look   V view (shoulder/orbit)   Wheel zoom(orbit)   Esc cursor   Tab overview   R reset");
        }
    }
}
