using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// 튜토리얼에서 ESC를 길게 누르면 건너뛴다(엔딩 크레딧과 같은 UI_HoldToSkip).
/// 같은 ESC가 게임 중 설정 창(UI_GameSettingsPopup)도 여므로, 설정 창 코드는 고치지 않고 이 컴포넌트가 먼저 ESC를 본다.
/// - 짧게 눌렀다 떼면(_tapThreshold 미만) 뗄 때 설정 창을 연다.
/// - 계속 누르고 있으면 설정 창을 열지 않고 건너뛰기 링이 찬다. 다 차면 튜토리얼을 건너뛴다.
/// - 설정 창이 열려 있으면 ESC는 설정 창이 닫는 데 쓰고, 그 ESC를 뗄 때까지 건너뛰기는 세지 않는다.
/// 설정 창의 Update보다 먼저 돌아야 눌린 프레임에 설정 창을 잠시 꺼 둘 수 있으므로 실행 순서를 앞당긴다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class TutorialSkipInput : MonoBehaviour
{
    [SerializeField] private TutorialDirector _director;
    [SerializeField] private UI_HoldToSkip _holdToSkip;
    [Tooltip("비우면 씬에서 찾는다")]
    [SerializeField] private UI_GameSettingsPopup _settingsPopup;
    [Tooltip("이 시간(초, 실제 시간)보다 짧게 눌렀다 떼면 건너뛰기 대신 설정 창을 연다")]
    [SerializeField, Min(0f)] private float _tapThreshold = 0.25f;

    private bool _isPressing;
    private float _pressStartTime;
    // 설정 창을 닫는 데 쓴 ESC를 아직 누르고 있으면 건너뛰기로 세지 않는다.
    private bool _waitForRelease;

    private void Awake()
    {
        if (_settingsPopup == null)
        {
            _settingsPopup = FindFirstObjectByType<UI_GameSettingsPopup>(FindObjectsInactive.Include);
        }
    }

    private void OnEnable()
    {
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.AddListener(HandleSkipCompleted);
        }
    }

    private void OnDisable()
    {
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.RemoveListener(HandleSkipCompleted);
        }

        SetPopupInputEnabled(true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        KeyControl escape = keyboard.escapeKey;

        // 설정 창이 열려 있으면 ESC는 설정 창 몫이다.
        if (_settingsPopup != null && _settingsPopup.IsOpen)
        {
            _isPressing = false;
            _waitForRelease = true;
            SetPopupInputEnabled(true);
            SetSkipInteractable(false);
            return;
        }

        if (_waitForRelease)
        {
            if (escape.isPressed) return;

            _waitForRelease = false;
        }

        if (escape.wasPressedThisFrame)
        {
            // 이번 프레임에 설정 창이 ESC를 보고 바로 열지 않도록 잠시 끈다. 떼는 순간 짧았으면 대신 연다.
            _isPressing = true;
            _pressStartTime = Time.unscaledTime;
            SetPopupInputEnabled(false);
        }

        SetSkipInteractable(!_waitForRelease && CanSkip());

        if (_isPressing && !escape.isPressed)
        {
            _isPressing = false;
            SetPopupInputEnabled(true);

            bool isTap = Time.unscaledTime - _pressStartTime < _tapThreshold;
            if (isTap && CanOpenPopup())
            {
                _settingsPopup.Open();
            }
        }
    }

    // 증강 선택·컷신처럼 조작할 수 없는 동안에는 건너뛰지 않는다.
    private static bool CanSkip()
    {
        return !PlayerManager.IsInputBlocked;
    }

    // UI_GameSettingsPopup이 스스로 열 때와 같은 조건
    private static bool CanOpenPopup()
    {
        return !TimeScaleManager.IsPaused && !PlayerManager.IsInputBlocked;
    }

    private void SetPopupInputEnabled(bool isEnabled)
    {
        if (_settingsPopup != null && _settingsPopup.enabled != isEnabled)
        {
            _settingsPopup.enabled = isEnabled;
        }
    }

    private void SetSkipInteractable(bool isInteractable)
    {
        if (_holdToSkip != null && _holdToSkip.Interactable != isInteractable)
        {
            _holdToSkip.Interactable = isInteractable;
        }
    }

    public void HandleSkipCompleted()
    {
        SetPopupInputEnabled(true);
        if (_director != null)
        {
            _director.Skip();
        }
    }
}
