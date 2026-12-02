/// <summary>
/// 패턴이 이번 선택의 후보에서 빠진 이유. 선택 디버그 로그에 쓴다.
/// </summary>
public enum PatternBlockReason
{
    None,               // 사용 가능
    NotInitialized,     // 초기화 실패
    Running,            // 실행 중
    OnCooldown,         // 패턴별 쿨타임 중
    NoTarget,           // 대상 없음
    TooClose,           // MinRange보다 가까움 (보스는 뒤로 물러나지 않으므로 예약도 하지 않는다)
    TooFar,             // MaxRange보다 멂 (예약은 가능, 다가가면 해결된다)
    ClipStillPlaying,   // 취소·타임아웃 뒤 이전 실행의 클립이 아직 재생 중
    ConditionFailed     // 패턴 고유 조건(CheckCondition) 불만족
}
