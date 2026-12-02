using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 타이틀 화면 메뉴: 게임 시작 / 튜토리얼 후 게임 시작 / 영구 강화 / 설정 / 기록 초기화 / 게임 종료.
/// 검은 화면에서 서서히 밝아지며 시작하고, 게임 시작을 고르면 어두워진 뒤 게임 씬을,
/// 튜토리얼 후 게임 시작을 고르면 튜토리얼 씬을 불러온다(튜토리얼이 끝나면 TutorialDirector가 게임 씬으로 넘긴다).
/// </summary>
public class UI_TitleMenu : MonoBehaviour
{
    [Header("메뉴 항목")]
    [SerializeField] private UI_TitleMenuItem _startItem;
    [Tooltip("튜토리얼 씬으로 가는 항목. 비우면 없는 것으로 본다")]
    [SerializeField] private UI_TitleMenuItem _tutorialItem;
    [SerializeField] private UI_TitleMenuItem _metaItem;
    [SerializeField] private UI_TitleMenuItem _settingsItem;
    [SerializeField] private UI_TitleMenuItem _resetItem;
    [Tooltip("메뉴가 나타날 때 처음 선택해 둘 항목. 비우면 게임 시작 항목을 고른다")]
    [SerializeField] private UI_TitleMenuItem _firstSelectedItem;
    [SerializeField] private UI_TitleMenuItem _quitItem;

    [Header("팝업")]
    [SerializeField] private UI_TitleMetaUpgrade _metaPopup;
    [SerializeField] private UI_TitleSettings _settingsPopup;
    [SerializeField] private UI_TitleResetConfirm _resetPopup;

    [Header("영구 강화")]
    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;

    [Header("화면 전환")]
    [Tooltip("화면 전체를 덮는 검은 이미지의 CanvasGroup")]
    [SerializeField] private CanvasGroup _screenFade;
    [Tooltip("로고와 메뉴를 묶은 CanvasGroup. 화면이 밝아진 뒤 나타난다.")]
    [SerializeField] private CanvasGroup _menuGroup;
    [Tooltip("메뉴 항목 목록의 CanvasGroup. 팝업이 열려 있는 동안 숨긴다.")]
    [SerializeField] private CanvasGroup _menuListGroup;
    [SerializeField] private float _fadeInDuration = 1.6f;
    [SerializeField] private float _menuAppearDelay = 0.6f;
    [SerializeField] private float _menuAppearDuration = 1.2f;
    [SerializeField] private float _fadeOutDuration = 1f;

    [Header("씬·사운드")]
    [SerializeField] private string _gameSceneName = "GameScene";
    [Tooltip("튜토리얼 후 게임 시작 항목을 고르면 불러올 씬")]
    [SerializeField] private string _tutorialSceneName = "TutorialStage";
    [SerializeField] private string _bgmKey = "TitleBGM";
    [Tooltip("메뉴를 고를 때 재생할 UI 효과음 키. 비우면 재생 안 함.")]
    [SerializeField] private string _submitSfxKey;

    private GameObject _lastSelected;
    private UI_TitlePopup _openPopup;
    private UI_TitleMenuItem _returnItem;
    private bool _isLeaving;

    private UI_TitleMenuItem FirstSelectedItem => _firstSelectedItem != null ? _firstSelectedItem : _startItem;

    private void Awake()
    {
        _startItem.Button.onClick.AddListener(() => StartScene(_gameSceneName));
        if (_tutorialItem != null)
        {
            _tutorialItem.Button.onClick.AddListener(() => StartScene(_tutorialSceneName));
        }

        _metaItem.Button.onClick.AddListener(() => OpenPopup(_metaPopup, _metaItem));
        if (_settingsItem != null && _settingsPopup != null)
        {
            _settingsItem.Button.onClick.AddListener(() => OpenPopup(_settingsPopup, _settingsItem));
        }

        _resetItem.Button.onClick.AddListener(() => OpenPopup(_resetPopup, _resetItem));
        _quitItem.Button.onClick.AddListener(QuitGame);

        foreach (UI_TitlePopup popup in new UI_TitlePopup[] { _metaPopup, _settingsPopup, _resetPopup })
        {
            if (popup == null) { continue; }

            popup.Closed += HandlePopupClosed;
            popup.gameObject.SetActive(false);
        }

        if (_resetPopup != null)
        {
            _resetPopup.Confirmed += HandleResetConfirmed;
        }

        UI_TitleSettings.ApplySavedSettings();
    }

    private void OnDestroy()
    {
        foreach (UI_TitlePopup popup in new UI_TitlePopup[] { _metaPopup, _settingsPopup, _resetPopup })
        {
            if (popup != null)
            {
                popup.Closed -= HandlePopupClosed;
            }
        }

        if (_resetPopup != null)
        {
            _resetPopup.Confirmed -= HandleResetConfirmed;
        }
    }

    private void Start()
    {
        // 이전 씬(게임·엔딩 크레딧)에서 잠긴 커서를 풀어 마우스로 메뉴를 고를 수 있게 한다.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SoundManager.PlayBgm(_bgmKey);
        StartCoroutine(IntroRoutine());
    }

    private void Update()
    {
        if (_isLeaving || EventSystem.current == null) { return; }

        if (_openPopup != null)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _openPopup.Close();
            }

            return;
        }

        // 빈 곳을 클릭해 선택이 풀리면 키보드로 다시 고를 수 있게 마지막 항목을 되살린다.
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null)
        {
            _lastSelected = selected;
        }
        else if (_lastSelected != null && _menuGroup.interactable)
        {
            EventSystem.current.SetSelectedGameObject(_lastSelected);
        }
    }

    private IEnumerator IntroRoutine()
    {
        _menuGroup.alpha = 0f;
        _menuGroup.interactable = false;
        _screenFade.alpha = 1f;
        _screenFade.blocksRaycasts = true;

        yield return Fade(_screenFade, 1f, 0f, _fadeInDuration);
        _screenFade.blocksRaycasts = false;

        yield return new WaitForSecondsRealtime(_menuAppearDelay);
        yield return Fade(_menuGroup, 0f, 1f, _menuAppearDuration);

        _menuGroup.interactable = true;
        SelectItem(FirstSelectedItem);
    }

    private void StartScene(string sceneName)
    {
        if (_isLeaving) { return; }

        PlaySubmitSfx();
        StartCoroutine(LeaveRoutine(sceneName));
    }

    private IEnumerator LeaveRoutine(string sceneName)
    {
        _isLeaving = true;
        _menuGroup.interactable = false;
        _screenFade.blocksRaycasts = true;

        yield return Fade(_screenFade, _screenFade.alpha, 1f, _fadeOutDuration);
        // 이미 화면을 덮었으므로 공용 전환기는 검은 화면에서 바로 시작해 씬을 불러오고 밝힌다.
        SceneFader.LoadScene(sceneName, startBlack: true);
    }

    private void OpenPopup(UI_TitlePopup popup, UI_TitleMenuItem returnItem)
    {
        if (_isLeaving || _openPopup != null || popup == null) { return; }

        PlaySubmitSfx();
        _menuGroup.interactable = false;
        _menuListGroup.alpha = 0f;
        _openPopup = popup;
        _returnItem = returnItem;
        popup.Open();
    }

    private void HandlePopupClosed()
    {
        _openPopup = null;
        _menuListGroup.alpha = 1f;
        _menuGroup.interactable = true;
        SelectItem(_returnItem != null ? _returnItem : FirstSelectedItem);
    }

    private void HandleResetConfirmed()
    {
        _metaUpgrade.ResetAll();
    }

    private void QuitGame()
    {
        if (_isLeaving) { return; }

        PlaySubmitSfx();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SelectItem(UI_TitleMenuItem item)
    {
        if (EventSystem.current == null) { return; }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(item.gameObject);
        _lastSelected = item.gameObject;
    }

    private void PlaySubmitSfx()
    {
        if (!string.IsNullOrEmpty(_submitSfxKey))
        {
            SoundManager.PlayUiSfx(_submitSfxKey);
        }
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }

        group.alpha = to;
    }
}
