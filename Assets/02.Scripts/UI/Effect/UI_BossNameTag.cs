using UnityEngine;

// 보스 등장 컷신의 이름표. Timeline Signal(SignalReceiver)에서 Show()를 부른다.
// UI_BannerSweep.Play는 Action 인자가 있어 UnityEvent에서 바로 부를 수 없으므로, 인자 없는 Show()로 감싼다.
// 연출은 DOTween이라 Timeline 스크럽 미리보기에는 보이지 않고 Play 모드에서만 재생된다.
// 시간은 timeScale을 따르므로 컷신 중 슬로모션을 쓰면 이름표도 함께 느려진다.
public class UI_BossNameTag : MonoBehaviour
{
    [SerializeField] private UI_BannerSweep _sweep;
    [Tooltip("다 드러난 채 머무는 시간(초). 확정 전 값")]
    [SerializeField] private float _holdDuration = 1.5f;

    [Header("Sound")]
    [Tooltip("나타나기(빛 스와이프)를 시작할 때 재생할 UI 효과음 키")]
    [SerializeField] private string _appearSfxKey = "BossIntro_NameTagAppear";
    [Tooltip("사라지기(어둠 스와이프)를 시작할 때 재생할 UI 효과음 키")]
    [SerializeField] private string _disappearSfxKey = "BossIntro_NameTagDisappear";
    [Tooltip("이름표가 다 사라진 뒤 틀 배경음 키")]
    [SerializeField] private string _hiddenBgmKey = "BossBGM";
    [Tooltip("위 배경음의 크로스페이드 시간(초). 확정 전 값")]
    [SerializeField] private float _hiddenBgmFadeTime = 3f;

    /// 등장 → 유지 → 퇴장 전체 시간(초). Timeline에서 BossIntroEnd 위치를 정할 때 참고한다.
    public float TotalDuration => _sweep != null ? _sweep.GetTotalDuration(_holdDuration) : 0f;

    /// 이름표를 켜고 스와이프로 드러낸 뒤, 다 사라지면 다시 끄고 보스 배경음을 튼다.
    public void Show()
    {
        if (_sweep == null) return;

        gameObject.SetActive(true);
        PlaySfx(_appearSfxKey);
        _sweep.Play(_holdDuration, HandleHidden, onHideStart: () => PlaySfx(_disappearSfxKey));
    }

    private void HandleHidden()
    {
        gameObject.SetActive(false);
        if (!string.IsNullOrEmpty(_hiddenBgmKey))
        {
            SoundManager.PlayBgm(_hiddenBgmKey, _hiddenBgmFadeTime);
        }
    }

    private static void PlaySfx(string key)
    {
        if (!string.IsNullOrEmpty(key))
        {
            SoundManager.PlayUiSfx(key);
        }
    }
}
