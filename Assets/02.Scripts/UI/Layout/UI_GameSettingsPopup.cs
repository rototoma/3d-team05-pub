using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 게임 중 ESC로 여는 설정 창: 전체 음량, 전체 화면, 타이틀로 (시안 P3_Popup_Settings).
/// 열려 있는 동안 게임 시간을 멈추고 플레이어 입력을 막으며 커서를 풀어 준다. ESC나 닫기 버튼으로 닫으면 모두 되돌린다.
/// 증강 선택·사망 강화·컷씬처럼 이미 입력이 막혔거나 시간이 멈춘 동안에는 열지 않는다.
/// "타이틀로"는 확인 창(시안 P3_Popup_ResetConfirm)을 띄우고, 예를 누르면 이번 런을 포기하고 타이틀로 돌아간다.
/// 확인 창이 떠 있을 때 ESC는 아니오와 같다.
/// 값의 저장·적용은 GameSettings가 맡는다 (타이틀 설정 창과 같은 값).
/// 이 컴포넌트는 항상 켜 둔 오브젝트에 두고, 창(_window)만 켜고 끈다.
/// </summary>
public class UI_GameSettingsPopup : MonoBehaviour
{
    private const string PauseReason = "설정 창";

    [Header("구성")]
    [Tooltip("어두운 배경과 창을 담은 오브젝트. 평소에는 꺼 둔다")]
    [SerializeField] private GameObject _window;
    [Tooltip("설정 창 본체. 타이틀 이동 확인 창이 떠 있는 동안 숨긴다")]
    [SerializeField] private GameObject _settingsPanel;
    [SerializeField] private Slider _masterVolumeSlider;
    [Tooltip("음량 오른쪽의 백분율 표시")]
    [SerializeField] private TextMeshProUGUI _masterVolumeValueText;
    [SerializeField] private Toggle _fullScreenToggle;
    [Tooltip("토글 오른쪽의 켜짐/꺼짐 표시")]
    [SerializeField] private TextMeshProUGUI _fullScreenStateText;
    [SerializeField] private Button _titleButton;
    [SerializeField] private Button _closeButton;

    [Header("타이틀 이동 확인")]
    [Tooltip("'정말 타이틀로 이동하시겠습니까?' 확인 창. 평소에는 꺼 둔다")]
    [SerializeField] private GameObject _titleConfirm;
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;
    [Tooltip("씬에 PlayerManager가 없을 때(UI 테스트 씬) 돌아갈 타이틀 씬 이름. 보통은 PlayerManager의 Title Scene Name을 쓴다")]
    [SerializeField] private string _fallbackTitleSceneName = "TitleScene";

    [Header("문구")]
    [Tooltip("{0}에 0~100 음량이 들어간다")]
    [SerializeField] private string _volumeFormat = "{0}%";
    [SerializeField] private string _fullScreenOnText = "켜짐";
    [SerializeField] private string _fullScreenOffText = "꺼짐";

    private TimeScaleHandle _pauseHandle;
    private CursorLockMode _savedCursorLockState;
    private bool _savedCursorVisible;
    private bool _isLeaving;

    public bool IsOpen { get; private set; }

    private bool IsTitleConfirmOpen => _titleConfirm != null && _titleConfirm.activeSelf;

    private void Awake()
    {
        _masterVolumeSlider.onValueChanged.AddListener(HandleMasterVolumeChanged);
        _fullScreenToggle.onValueChanged.AddListener(HandleFullScreenChanged);
        _closeButton.onClick.AddListener(Close);
        _titleButton.onClick.AddListener(OpenTitleConfirm);
        _confirmYesButton.onClick.AddListener(ConfirmReturnToTitle);
        _confirmNoButton.onClick.AddListener(CloseTitleConfirm);
        _titleConfirm.SetActive(false);
        _window.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (_isLeaving || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (IsTitleConfirmOpen)
        {
            CloseTitleConfirm();
        }
        else if (IsOpen)
        {
            Close();
        }
        else if (CanOpen())
        {
            Open();
        }
    }

    // 씬 전환 등으로 열린 채 사라져도 시간이 멈추거나 입력이 막힌 채 남지 않게 한다.
    private void OnDisable()
    {
        Close();
    }

    public void Open()
    {
        if (IsOpen) return;

        IsOpen = true;
        _window.SetActive(true);
        _settingsPanel.SetActive(true);
        _titleConfirm.SetActive(false);
        RefreshValues();

        _pauseHandle = TimeScaleManager.Pause(this, PauseReason);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.SetMenuOpen(true);
        }

        // 슬라이더·토글을 마우스로 다룰 수 있도록 커서를 풀고 보이게 한다. 닫을 때 원래대로 되돌린다.
        _savedCursorLockState = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Select(_masterVolumeSlider);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        _titleConfirm.SetActive(false);
        _window.SetActive(false);
        GameSettings.Save();

        _pauseHandle?.Release();
        _pauseHandle = null;
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.SetMenuOpen(false);
        }

        Cursor.lockState = _savedCursorLockState;
        Cursor.visible = _savedCursorVisible;

        Select(null);
    }

    // 설정 창을 숨기고 타이틀 이동 확인 창을 띄운다. 실수로 예를 누르지 않도록 아니오를 먼저 선택해 둔다.
    private void OpenTitleConfirm()
    {
        if (!IsOpen || _isLeaving) return;

        _settingsPanel.SetActive(false);
        _titleConfirm.SetActive(true);
        Select(_confirmNoButton);
    }

    // 아니오(또는 ESC) : 확인 창을 닫고 설정 창으로 돌아간다.
    private void CloseTitleConfirm()
    {
        if (!IsTitleConfirmOpen || _isLeaving) return;

        _titleConfirm.SetActive(false);
        _settingsPanel.SetActive(true);
        Select(_titleButton);
    }

    // 예 : 이번 런을 포기하고 타이틀로 돌아간다. 레벨·증강 등 이번 런의 상태는 다음 런에 넘어가지 않는다.
    private void ConfirmReturnToTitle()
    {
        if (!IsTitleConfirmOpen || _isLeaving) return;

        _isLeaving = true;
        GameSettings.Save();

        // 타이틀 메뉴를 마우스로 고를 수 있게, 씬이 내려가며 Close가 불려도 커서가 풀린 채 남도록 한다.
        _savedCursorLockState = CursorLockMode.None;
        _savedCursorVisible = true;

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.AbandonRunToTitle();
            return;
        }

        TimeScaleManager.ReleaseAll();
        PlayerRunSnapshot.Saved = null;
        SceneManager.LoadScene(_fallbackTitleSceneName);
    }

    // 다른 창(증강 선택·사망 강화)이 시간을 멈췄거나 컷씬 등으로 입력이 막힌 동안에는 열지 않는다.
    private static bool CanOpen()
    {
        return !TimeScaleManager.IsPaused && !PlayerManager.IsInputBlocked;
    }

    private static void Select(Selectable selectable)
    {
        if (EventSystem.current == null) return;

        EventSystem.current.SetSelectedGameObject(null);
        if (selectable != null)
        {
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }

    private void RefreshValues()
    {
        _masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        _fullScreenToggle.SetIsOnWithoutNotify(GameSettings.FullScreen);
        RefreshVolumeText(_masterVolumeSlider.value);
        RefreshFullScreenText(_fullScreenToggle.isOn);
    }

    private void HandleMasterVolumeChanged(float value)
    {
        GameSettings.SetMasterVolume(value);
        RefreshVolumeText(value);
    }

    private void HandleFullScreenChanged(bool isOn)
    {
        GameSettings.SetFullScreen(isOn);
        RefreshFullScreenText(isOn);
    }

    private void RefreshVolumeText(float value)
    {
        if (_masterVolumeValueText == null) return;

        _masterVolumeValueText.text = string.Format(_volumeFormat, Mathf.RoundToInt(value * 100f));
    }

    private void RefreshFullScreenText(bool isOn)
    {
        if (_fullScreenStateText == null) return;

        _fullScreenStateText.text = isOn ? _fullScreenOnText : _fullScreenOffText;
    }
}
