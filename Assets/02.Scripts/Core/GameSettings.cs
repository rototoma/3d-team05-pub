using UnityEngine;

/// <summary>
/// 전체 음량·전체 화면 설정의 저장과 적용. 값은 PlayerPrefs에 저장한다.
/// 타이틀 설정 창(UI_TitleSettings)과 게임 중 설정 창(UI_GameSettingsPopup, ESC)이 같은 값을 함께 쓴다.
/// </summary>
public static class GameSettings
{
    private const string MasterVolumeKey = "Settings.MasterVolume";
    private const string FullScreenKey = "Settings.FullScreen";
    private const float DefaultMasterVolume = 1f;

    /// <summary>저장된 전체 음량 (0 ~ 1).</summary>
    public static float MasterVolume => PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume);

    /// <summary>저장된 전체 화면 여부. 저장한 적이 없으면 지금 화면 상태.</summary>
    public static bool FullScreen => PlayerPrefs.GetInt(FullScreenKey, Screen.fullScreen ? 1 : 0) == 1;

    /// <summary>저장된 설정을 적용한다.</summary>
    public static void ApplySaved()
    {
        AudioListener.volume = MasterVolume;
    }

    public static void SetMasterVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
    }

    public static void SetFullScreen(bool isOn)
    {
        Screen.fullScreen = isOn;
        PlayerPrefs.SetInt(FullScreenKey, isOn ? 1 : 0);
    }

    /// <summary>바꾼 값을 디스크에 기록한다. 설정 창을 닫을 때 부른다.</summary>
    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
