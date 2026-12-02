/// <summary>
/// 플레이어 기합 음성(PlayerVoiceLibrary의 키)을 재생한다. 음성은 모두 같은 pitch로 재생한다.
/// </summary>
public static class PlayerVoice
{
    public const float Pitch = 0.9f;

    /// <summary>키가 비어 있으면 아무것도 재생하지 않는다.</summary>
    public static void Play(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        SoundManager.PlaySfx(key, Pitch);
    }
}