using DG.Tweening;
using TMPro;
using UnityEngine;

// 스테이지 입장·웨이브 시작 배너. 표시할 값만 받고, 스테이지 데이터(SO)는 알지 못한다.
// - 스테이지 입장: 스테이지 배너가 빛으로 드러나고, 이어서 "웨이브 1 / N" 배너가 열린다. 둘은 함께 사라진다.
// - 웨이브 시작: "웨이브 2 / N" 배너만 열렸다가 닫힌다.
// - 스테이지 클리어: 빛이 반짝이며 클리어 배너가 나오고, 그 아래에 포탈 안내 문구가 떠오른다.
// 받는 시간(holdDuration)은 배너가 다 드러난 채 머무는 시간이다. 나타나고 사라지는 연출 시간은 각 배너의 UI_BannerSweep이 정한다.
public class UI_StageAnnounce : MonoBehaviour
{
    private const string StageTitleSeparator = " · ";

    [SerializeField] private GameObject _stageBanner;
    [SerializeField] private TextMeshProUGUI _stageBannerTitleText;
    [SerializeField] private TextMeshProUGUI _stageBannerSubText;
    [Tooltip("스테이지 이름의 ' · ' 앞뒤를 두 줄로 나눠 보여 준다 (예: 제 2 구역 / 가라앉은 늪 마을)")]
    [SerializeField] private bool _splitStageTitle;
    [SerializeField] private GameObject _waveBanner;
    [SerializeField] private TextMeshProUGUI _waveBannerText;
    [SerializeField] private GameObject _clearBanner;

    [Header("연출 (비어 있으면 연출 없이 켜고 끈다)")]
    [Tooltip("스테이지 배너를 빛으로 드러내고 어둠으로 지우는 연출")]
    [SerializeField] private UI_BannerSweep _stageBannerSweep;
    [Tooltip("웨이브 배너를 가운데에서 열고 양끝에서 닫는 연출")]
    [SerializeField] private UI_BannerSweep _waveBannerSweep;
    [Tooltip("루멘 HUD 스테이지 배너 연출. 채우면 _stageBannerSweep 대신 쓴다")]
    [SerializeField] private UI_LumenBannerFX _stageBannerLumenFX;
    [Tooltip("루멘 HUD 웨이브 배너 연출. 채우면 _waveBannerSweep 대신 쓴다")]
    [SerializeField] private UI_LumenBannerFX _waveBannerLumenFX;
    [Tooltip("스테이지 입장 때 스테이지 배너가 드러나기 시작한 뒤 웨이브 배너가 열리기까지(초)")]
    [SerializeField] private float _waveBannerDelay = 0.45f;
    [Tooltip("빛이 반짝이며 클리어 배너를 펼치는 연출")]
    [SerializeField] private UI_ClearBannerFX _clearBannerFX;
    [Tooltip("루멘 HUD 클리어 배너 연출. 채우면 _clearBannerFX 대신 쓴다")]
    [SerializeField] private UI_LumenBannerFX _clearBannerLumenFX;
    [Tooltip("클리어 배너가 다 드러난 채 머무는 시간(초)")]
    [SerializeField] private float _clearHoldDuration = 2.5f;

    [Header("테스트 (컴포넌트 메뉴 ⋮ > Test/...) - 다 드러난 채 머무는 시간(초)")]
    [SerializeField] private float _testStageHoldDuration = 1.1f;
    [SerializeField] private float _testWaveHoldDuration = 1.1f;

    /// 스테이지 배너와 웨이브 배너를 보여 준다. 스테이지 배너는 다 드러난 뒤 holdDuration초 동안 머문다.
    /// 웨이브 배너는 조금 늦게 열리고 스테이지 배너와 함께 사라진다. 표시 중에 다시 호출하면 처음부터 다시 보여 준다.
    /// 연출을 포함해 배너가 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float ShowBanner(float holdDuration)
    {
        EnsureActive();
        StopShow();

        IBannerFX waveFX = WaveFX;
        float totalDuration = PlayBanner(_stageBanner, StageFX, holdDuration);
        // 스테이지 배너와 소리가 겹치지 않도록 함께 나오는 웨이브 배너는 효과음 없이 재생한다
        PlayBannerWithin(_waveBanner, waveFX, totalDuration, waveFX != null ? _waveBannerDelay : 0f, false);
        return totalDuration;
    }

    /// 웨이브가 시작된 순간 웨이브 배너만 보여 준다. 다 드러난 뒤 holdDuration초 동안 머문다.
    /// wave: 1부터 시작하는 현재 웨이브 번호, waveCount: 스테이지의 전체 웨이브 수
    /// 연출을 포함해 배너가 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float ShowWaveNotice(int wave, int waveCount, float holdDuration)
    {
        EnsureActive();
        StopBanner(_waveBanner, WaveFX);

        UpdateWaveBannerText(wave, waveCount);
        return PlayBanner(_waveBanner, WaveFX, holdDuration);
    }

    /// 웨이브를 모두 클리어한 순간 클리어 배너를 보여 준다. 다 드러난 뒤 _clearHoldDuration초 동안 머문다.
    /// 연출을 포함해 배너가 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float ShowClearBanner()
    {
        if (_clearBanner == null) return 0f;

        EnsureActive();
        StopShow();

        _clearBanner.SetActive(true);
        if (_clearBannerLumenFX != null)
            return _clearBannerLumenFX.Play(_clearHoldDuration, () => _clearBanner.SetActive(false));
        if (_clearBannerFX != null) return _clearBannerFX.Play(_clearHoldDuration, () => _clearBanner.SetActive(false));

        HideLater(_clearBanner, _clearHoldDuration);
        return _clearHoldDuration;
    }

    /// 연출 없이 바로 보여 준다.
    public void ActiveBanner()
    {
        StopShow();
        SetBannersActive(true);
    }

    /// 연출 없이 바로 숨긴다.
    public void DeactiveBanner()
    {
        StopShow();
        SetBannersActive(false);
    }

    public void UpdateStageBannerText(string stageBannerText, int stage)
    {
        // "제 2 구역 · 가라앉은 늪 마을" → 구역 번호와 이름을 두 줄로 나눈다. 두 줄 높이에 맞춘 배너에서만 켠다.
        _stageBannerTitleText.text = _splitStageTitle && stageBannerText != null
            ? stageBannerText.Replace(StageTitleSeparator, "\n")
            : stageBannerText;
        _stageBannerSubText.text = $"STAGE {stage}";
    }

    // wave: 1부터 시작하는 현재 웨이브 번호, waveCount: 스테이지의 전체 웨이브 수
    public void UpdateWaveBannerText(int wave, int waveCount)
    {
        _waveBannerText.text = $"웨이브 {wave} / {waveCount}";
    }

    // 루멘 연출이 있으면 그것을, 없으면 기존 빛·어둠 쓸기 연출을 쓴다. 둘 다 없으면 null.
    private IBannerFX StageFX => PickFX(_stageBannerLumenFX, _stageBannerSweep);
    private IBannerFX WaveFX => PickFX(_waveBannerLumenFX, _waveBannerSweep);

    private static IBannerFX PickFX(UI_LumenBannerFX lumen, UI_BannerSweep sweep)
    {
        if (lumen != null) return lumen;
        if (sweep != null) return sweep;
        return null;
    }

    // 이 오브젝트가 꺼져 있으면 연출이 돌지 않으므로 먼저 켠다.
    private void EnsureActive()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
    }

    // 배너를 켜고, 다 드러난 뒤 holdDuration초 머물다 사라지게 한다. 다 사라질 때까지 걸리는 시간을 돌려준다.
    // 연출이 없으면 holdDuration 동안 보여 주고 끈다.
    private float PlayBanner(GameObject banner, IBannerFX fx, float holdDuration)
    {
        banner.SetActive(true);

        if (fx != null) return fx.Play(holdDuration, () => banner.SetActive(false));

        HideLater(banner, holdDuration);
        return holdDuration;
    }

    // 배너를 켜고, 호출한 순간부터 totalDuration초 안에 사라지게 한다. 다른 배너와 사라지는 시점을 맞출 때 쓴다.
    // playSfx가 false면 배너 효과음을 내지 않는다.
    private void PlayBannerWithin(GameObject banner, IBannerFX fx, float totalDuration, float delay, bool playSfx)
    {
        banner.SetActive(true);

        if (fx != null)
        {
            fx.PlayWithin(totalDuration, () => banner.SetActive(false), delay, playSfx: playSfx);
            return;
        }

        HideLater(banner, totalDuration);
    }

    // 연출이 없을 때 끄기를 예약한다. 배너를 대상으로 잡아 두어 StopBanner에서 취소할 수 있게 한다.
    // 연출(UI_BannerSweep)과 같이 게임 시간을 따른다. DelayedCall은 기본으로 timeScale을 무시하므로
    // 그대로 두면 증강 선택으로 시간이 멈춘 동안에도 배너가 꺼진다.
    private static void HideLater(GameObject banner, float delay)
    {
        DOVirtual.DelayedCall(delay, () => banner.SetActive(false), false).SetTarget(banner).SetLink(banner);
    }

    private void StopShow()
    {
        StopBanner(_stageBanner, StageFX);
        StopBanner(_waveBanner, WaveFX);

        if (_clearBanner != null) DOTween.Kill(_clearBanner);
        if (_clearBannerFX != null) _clearBannerFX.Stop();
        if (_clearBannerLumenFX != null) _clearBannerLumenFX.Stop();
    }

    private static void StopBanner(GameObject banner, IBannerFX fx)
    {
        DOTween.Kill(banner);
        fx?.Stop();
    }

    private void SetBannersActive(bool isActive)
    {
        _stageBanner.SetActive(isActive);
        _waveBanner.SetActive(isActive);
        if (_clearBanner != null) _clearBanner.SetActive(isActive);
    }

    // StageManager 없이 연출을 확인하기 위한 테스트. Play 중 Inspector의 컴포넌트 메뉴(⋮)에서 실행한다.
    [ContextMenu("Test/Show Stage Banner")]
    private void TestShowStageBanner()
    {
        if (!IsPlayingForTest()) return;

        ShowBanner(_testStageHoldDuration);
    }

    [ContextMenu("Test/Show Wave Notice (2 / 3)")]
    private void TestShowWaveNotice()
    {
        if (!IsPlayingForTest()) return;

        ShowWaveNotice(2, 3, _testWaveHoldDuration);
    }

    [ContextMenu("Test/Show Clear Banner")]
    private void TestShowClearBanner()
    {
        if (!IsPlayingForTest()) return;

        ShowClearBanner();
    }

    private bool IsPlayingForTest()
    {
        if (Application.isPlaying) return true;

        Debug.LogWarning($"[{nameof(UI_StageAnnounce)}] Play 모드에서만 테스트할 수 있습니다.", this);
        return false;
    }
}
