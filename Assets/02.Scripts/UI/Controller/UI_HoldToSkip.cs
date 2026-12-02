using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// 키를 일정 시간 누르고 있으면 건너뛰기를 알리는 UI. 누른 시간은 원형 링으로 보여 준다.
// 키를 떼면 누른 시간이 0으로 돌아간다. 실제 시간 기준이라 시간 정지와 무관하다.
// 건너뛸 때 부를 함수는 인스펙터의 Completed에 연결한다. 꺼졌다 켜지면 다시 쓸 수 있다.
public class UI_HoldToSkip : MonoBehaviour
{
    // 링은 12시 방향에서 시작해 시계 방향으로 찬다.
    private const float RingStartAngle = 90f;

    [Tooltip("건너뛰기까지 눌러야 하는 시간(초)")]
    [Min(0.1f)]
    [SerializeField] private float _holdDuration = 2f;
    [Tooltip("누르고 있을 키")]
    [SerializeField] private Key _key = Key.Escape;

    [Header("표시")]
    [Tooltip("누른 시간을 보여 줄 진행 링")]
    [SerializeField] private UI_ArcGraphic _progressRing;
    [Tooltip("안내 UI 전체의 CanvasGroup")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("누르지 않을 때의 알파")]
    [Range(0f, 1f)]
    [SerializeField] private float _idleAlpha = 0.35f;
    [Tooltip("누르고 있을 때의 알파")]
    [Range(0f, 1f)]
    [SerializeField] private float _activeAlpha = 1f;
    [Tooltip("알파가 바뀌는 속도(초당)")]
    [Min(0f)]
    [SerializeField] private float _alphaSpeed = 4f;

    [Header("이벤트")]
    [Tooltip("키를 끝까지 누르면 한 번 부를 함수")]
    [SerializeField] private UnityEvent _completed = new UnityEvent();

    private float _heldTime;
    private bool _isCompleted;
    private bool _isInteractable = true;

    /// <summary>키를 _holdDuration 동안 누르면 한 번 발생한다.</summary>
    public UnityEvent Completed => _completed;

    /// <summary>끄면 입력을 무시하고 링을 비운다.</summary>
    public bool Interactable
    {
        get => _isInteractable;
        set
        {
            _isInteractable = value;
            if (!value)
            {
                _heldTime = 0f;
                ApplyProgress(0f);
            }
        }
    }

    private void OnEnable()
    {
        _heldTime = 0f;
        _isCompleted = false;
        ApplyProgress(0f);
        if (_group != null)
        {
            _group.alpha = _idleAlpha;
        }
    }

    private void Update()
    {
        bool isHeld = _isInteractable && !_isCompleted && IsKeyHeld();
        _heldTime = isHeld ? _heldTime + Time.unscaledDeltaTime : 0f;

        float progress = Mathf.Clamp01(_heldTime / _holdDuration);
        ApplyProgress(progress);
        UpdateAlpha(isHeld || _isCompleted);

        if (progress < 1f) return;

        _isCompleted = true;
        _completed.Invoke();
    }

    private bool IsKeyHeld()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard[_key].isPressed;
    }

    private void ApplyProgress(float progress)
    {
        if (_progressRing == null) return;

        _progressRing.enabled = progress > 0f;
        _progressRing.SetAngles(RingStartAngle, RingStartAngle - 360f * progress);
    }

    private void UpdateAlpha(bool isActive)
    {
        if (_group == null) return;

        float target = isActive ? _activeAlpha : _idleAlpha;
        _group.alpha = Mathf.MoveTowards(_group.alpha, target, _alphaSpeed * Time.unscaledDeltaTime);
    }
}
