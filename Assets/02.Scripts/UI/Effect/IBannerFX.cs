using System;

// UI_StageAnnounce가 배너 연출을 고르지 않고 부를 수 있게 하는 공통 형태.
// UI_BannerSweep(기존 스테이지 씬)과 UI_LumenBannerFX(루멘 HUD)가 구현한다.
public interface IBannerFX
{
    /// delay초 뒤 나타나 holdDuration초 머물고 사라진다. 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    float Play(float holdDuration, Action onHidden, float delay = 0f, Action onHideStart = null);

    /// 호출한 순간부터 totalDuration초 안에 모두 끝낸다. 다른 배너와 사라지는 시점을 맞출 때 쓴다.
    void PlayWithin(float totalDuration, Action onHidden, float delay = 0f, Action onHideStart = null,
        bool playSfx = true);

    /// 진행 중인 연출을 멈추고 다 보이는 상태로 되돌린다.
    void Stop();
}
