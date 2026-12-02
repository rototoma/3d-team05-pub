using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 설정 창: 전체 음량, 전체 화면. 저장·적용은 GameSettings가 맡는다 (게임 중 ESC 설정 창과 같은 값).
/// </summary>
public class UI_TitleSettings : UI_TitlePopup
{
    [SerializeField] private Slider _masterVolumeSlider;
    [SerializeField] private Toggle _fullScreenToggle;
    [SerializeField] private Button _closeButton;

    private void Awake()
    {
        _masterVolumeSlider.onValueChanged.AddListener(GameSettings.SetMasterVolume);
        _fullScreenToggle.onValueChanged.AddListener(GameSettings.SetFullScreen);
        _closeButton.onClick.AddListener(Close);
    }

    /// <summary>저장된 설정을 적용한다. 타이틀이 처음 열릴 때 한 번 부른다.</summary>
    public static void ApplySavedSettings()
    {
        GameSettings.ApplySaved();
    }

    protected override void OnOpened()
    {
        _masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        _fullScreenToggle.SetIsOnWithoutNotify(GameSettings.FullScreen);
    }

    protected override void OnClosing()
    {
        GameSettings.Save();
    }
}
