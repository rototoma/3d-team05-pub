using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 메뉴(임시): 런 시작 / 기록 초기화(확인 팝업) / 종료, 영구 강화 단계 표시.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;
    [SerializeField] private string _gameSceneName = "GameScene";
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _resetButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private GameObject _resetPopup;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private TMP_Text _levelsText;
    [SerializeField] private Button _enhanceButton;
    [SerializeField] private GameObject _enhancePopup;
    [SerializeField] private Button _enhanceCloseButton;
    [SerializeField] private TMP_Text[] _enhanceLevelTexts; // 체력, 공격력, 이동속도 순

    private void Awake()
    {
        _enhanceButton.onClick.AddListener(OpenEnhancePopup);
        _enhanceCloseButton.onClick.AddListener(CloseEnhancePopup);
        _enhancePopup.SetActive(false);
        _startButton.onClick.AddListener(StartRun);
        _resetButton.onClick.AddListener(OpenResetPopup);
        _quitButton.onClick.AddListener(QuitGame);
        _confirmButton.onClick.AddListener(ConfirmReset);
        _cancelButton.onClick.AddListener(CloseResetPopup);
        _resetPopup.SetActive(false);
    }

    private void OnEnable()
    {
        RefreshLevels();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { return; }

        if (_resetPopup.activeSelf || _enhancePopup.activeSelf)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseResetPopup();
                CloseEnhancePopup();
            }

            return;
        }

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            StartRun();
        }
    }

    private void StartRun()
    {
        SceneFader.LoadScene(_gameSceneName);
    }

    private void OpenEnhancePopup()
    {
        RefreshLevels();
        _enhancePopup.SetActive(true);
    }

    private void CloseEnhancePopup()
    {
        _enhancePopup.SetActive(false);
    }

    private void OpenResetPopup()
    {
        _resetPopup.SetActive(true);
    }

    private void CloseResetPopup()
    {
        _resetPopup.SetActive(false);
    }

    private void ConfirmReset()
    {
        _metaUpgrade.ResetAll();
        RefreshLevels();
        CloseResetPopup();
    }

    private void RefreshLevels()
    {
        int hp = _metaUpgrade.GetLevel(MetaUpgradeType.MaxHp);
        int atk = _metaUpgrade.GetLevel(MetaUpgradeType.AttackPower);
        int spd = _metaUpgrade.GetLevel(MetaUpgradeType.MoveSpeed);
        int hpMax = _metaUpgrade.Get(MetaUpgradeType.MaxHp).MaxLevel;
        int atkMax = _metaUpgrade.Get(MetaUpgradeType.AttackPower).MaxLevel;
        int spdMax = _metaUpgrade.Get(MetaUpgradeType.MoveSpeed).MaxLevel;

        if (_levelsText != null)
        {
            _levelsText.text =
                $"체력 {hp}/{hpMax}    공격력 {atk}/{atkMax}    이동속도 {spd}/{spdMax}";
        }

        if (_enhanceLevelTexts != null && _enhanceLevelTexts.Length >= 3)
        {
            _enhanceLevelTexts[0].text = $"{hp} / {hpMax}";
            _enhanceLevelTexts[1].text = $"{atk} / {atkMax}";
            _enhanceLevelTexts[2].text = $"{spd} / {spdMax}";
        }
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
