using UnityEngine;

// 보스 등장 컷신에서 이름 띠(UI_MonsterNameBanner)를 띄운다. 보스 소개 연출(BossIntroduceSequence)이 Show·Hide를 부른다.
// UI_MonsterNameBanner.Play는 Action 인자가 있어 UnityEvent에서 바로 부를 수 없으므로, 인자 없는 Show()도 열어 둔다.
// 배너는 싱글톤 등록과 제자리 저장을 Awake에서 하므로, 꺼져 있으면 Play 전에 먼저 켠다.
// 컷신 소개 연출은 게임 시간을 멈춘 채 돌기 때문에, 배너의 Ignore Time Scale을 켜 두어야 움직인다.
public class UI_BossIntroNameBanner : MonoBehaviour
{
    [Tooltip("컷신 캔버스 안의 이름 띠. Instance 대신 직접 연결해 인게임 HUD 쪽 배너가 잡히지 않게 한다")]
    [SerializeField] private UI_MonsterNameBanner _banner;
    [Tooltip("띠에 띄울 보스 이름")]
    [SerializeField] private string _bossName = "빛과 어둠의 수호자 문지기";
    [Tooltip("Show()로 띄울 때 다 드러난 채 머무는 시간(초). 확정 전 값")]
    [Min(0f)]
    [SerializeField] private float _holdDuration = 1.8f;

    [Header("Sound")]
    [Tooltip("띠가 나타나기 시작할 때 재생할 UI 효과음 키")]
    [SerializeField] private string _appearSfxKey = "BossIntro_NameTagAppear";
    [Tooltip("띠가 사라진 뒤 틀 배경음 키")]
    [SerializeField] private string _hiddenBgmKey = "BossBGM";
    [Tooltip("위 배경음의 크로스페이드 시간(초). 확정 전 값")]
    [SerializeField] private float _hiddenBgmFadeTime = 3f;

    private bool _isShowing;

    /// 이름 띠를 기본 시간(_holdDuration)만큼 머물게 띄운다.
    public void Show()
    {
        Show(_holdDuration);
    }

    /// 이름 띠를 띄운다. 다 드러난 뒤 holdDuration초 동안 머물고, 다 사라지면 보스 배경음을 튼다.
    public void Show(float holdDuration)
    {
        if (_banner == null)
        {
            Debug.LogWarning($"[{nameof(UI_BossIntroNameBanner)}] 이름 띠가 연결되지 않았습니다.", this);
            return;
        }

        if (!_banner.gameObject.activeSelf)
        {
            _banner.gameObject.SetActive(true);
        }

        if (!string.IsNullOrEmpty(_appearSfxKey))
        {
            SoundManager.PlayUiSfx(_appearSfxKey);
        }

        _isShowing = true;
        _banner.Play(_bossName, holdDuration, HandleHidden);
    }

    /// 사라지는 연출 없이 바로 지운다. 배경음은 다 사라졌을 때와 똑같이 튼다.
    public void Hide()
    {
        if (!_isShowing) return;

        if (_banner != null)
        {
            _banner.Hide();
        }

        HandleHidden();
    }

    private void HandleHidden()
    {
        if (!_isShowing) return;

        _isShowing = false;
        if (!string.IsNullOrEmpty(_hiddenBgmKey))
        {
            SoundManager.PlayBgm(_hiddenBgmKey, _hiddenBgmFadeTime);
        }
    }
}
