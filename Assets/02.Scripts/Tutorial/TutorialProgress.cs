using UnityEngine;

/// <summary>
/// 튜토리얼을 끝냈는지(건너뛴 경우 포함) PlayerPrefs에 기록한다.
/// 타이틀에서 첫 실행이면 튜토리얼 씬으로, 아니면 바로 첫 스테이지로 보낼 때 읽는다.
/// </summary>
public static class TutorialProgress
{
    private const string CompletedKey = "Tutorial.Completed";

    public static bool IsCompleted => PlayerPrefs.GetInt(CompletedKey, 0) == 1;

    public static void MarkCompleted()
    {
        PlayerPrefs.SetInt(CompletedKey, 1);
        PlayerPrefs.Save();
    }

    /// <summary>다시 첫 실행처럼 튜토리얼을 보게 한다(설정 메뉴·테스트용).</summary>
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(CompletedKey);
        PlayerPrefs.Save();
    }
}
