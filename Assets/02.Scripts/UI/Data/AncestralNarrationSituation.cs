/// <summary>선조 기사 나레이션이 재생되는 상황. 상황마다 AncestralNarrationSO 하나가 대응한다.</summary>
public enum AncestralNarrationSituation
{
    /// <summary>첫 스테이지 진입</summary>
    FirstStage,
    /// <summary>모든 웨이브 클리어 후 포탈 생성</summary>
    PortalOpened,
    /// <summary>플레이어 사망</summary>
    PlayerDied,
    /// <summary>사망 후 새 여정 시작(다음 런의 첫 스테이지 진입)</summary>
    NewJourney,
    /// <summary>런에서 첫 증강을 고른 직후</summary>
    FirstAugment,
    /// <summary>런에서 몬스터에게 처음으로 빛 스택을 쌓은 순간</summary>
    FirstLightStack,
    /// <summary>플레이어 체력이 기준(30%) 미만으로 떨어진 순간</summary>
    LowHealth,
}
