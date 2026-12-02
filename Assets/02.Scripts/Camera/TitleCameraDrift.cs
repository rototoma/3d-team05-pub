using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 타이틀 화면 카메라를 천천히 흔들고 마우스 위치에 따라 살짝 기울여 정지 화면처럼 보이지 않게 한다.
/// </summary>
public class TitleCameraDrift : MonoBehaviour
{
    [Header("흔들림")]
    [SerializeField] private Vector3 _driftAmplitude = new Vector3(0.25f, 0.12f, 0f);
    [SerializeField] private Vector3 _driftFrequency = new Vector3(0.05f, 0.07f, 0f);

    [Header("마우스 시차")]
    [Tooltip("마우스가 화면 끝에 있을 때 기우는 각도(도). x는 좌우, y는 위아래.")]
    [SerializeField] private Vector2 _mouseTiltDegrees = new Vector2(1.2f, 0.6f);
    [SerializeField] private float _mouseFollowSpeed = 1.5f;

    private Vector3 _basePosition;
    private Quaternion _baseRotation;
    private Vector2 _currentTilt;

    private void Awake()
    {
        _basePosition = transform.localPosition;
        _baseRotation = transform.localRotation;
    }

    private void LateUpdate()
    {
        float time = Time.unscaledTime;
        Vector3 offset = new Vector3(
            Mathf.Sin(time * _driftFrequency.x * Mathf.PI * 2f) * _driftAmplitude.x,
            Mathf.Sin(time * _driftFrequency.y * Mathf.PI * 2f) * _driftAmplitude.y,
            0f);

        Vector2 targetTilt = Vector2.zero;
        Mouse mouse = Mouse.current;
        if (mouse != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 position = mouse.position.ReadValue();
            Vector2 normalized = new Vector2(position.x / Screen.width, position.y / Screen.height) * 2f - Vector2.one;
            normalized = Vector2.ClampMagnitude(normalized, 1f);
            targetTilt = new Vector2(normalized.x * _mouseTiltDegrees.x, -normalized.y * _mouseTiltDegrees.y);
        }

        _currentTilt = Vector2.Lerp(_currentTilt, targetTilt, 1f - Mathf.Exp(-_mouseFollowSpeed * Time.unscaledDeltaTime));

        transform.localPosition = _basePosition + _baseRotation * offset;
        transform.localRotation = _baseRotation * Quaternion.Euler(_currentTilt.y, _currentTilt.x, 0f);
    }
}
