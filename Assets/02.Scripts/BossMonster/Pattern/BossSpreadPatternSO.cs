using UnityEngine;

/// <summary>
/// 부채꼴 탄막 패턴 데이터. Volleys 순서대로(1타 → 2타 → 3타) 클립을 재생하며 투사체를 부채꼴로 쏜다.
/// 타마다 클립·투사체 프리팹(직선·곡사·추적)·속도·피해·발사 위치(Anchor·오프셋)·발사 뒤 대기 시간·
/// 페이즈별 배치(수평 범위, 간격, 좌우 대칭 틈, 수직 단)를 따로 가진다.
/// Anchor Transform은 SO에 넣을 수 없으므로 BossSpreadPattern 컴포넌트의 Spawn Anchors에 두고 타에서 번호로 고른다.
///
/// 공통 Animation 필드 설정:
///   Clip / Animator State Name = 마지막 타의 클립과 State (SpreadAttack_03).
///   Animator Trigger = 비워 둔다. 각 타의 State는 패턴이 직접 크로스페이드로 재생한다.
/// Max Duration은 모든 타의 OnHit 시점 + 발사 뒤 대기 시간의 합보다 길게 잡는다.
/// </summary>
[CreateAssetMenu(fileName = "BossSpreadPatternSO", menuName = "Scriptable Objects/Boss Pattern/BossSpreadPatternSO")]
public class BossSpreadPatternSO : BossPatternSO
{
    [Header("Spread")]
    [Tooltip("타 목록. 위에서부터 차례로 실행한다")]
    [SerializeField] private BossSpreadVolley[] _volleys;

    #region Properties
    public BossSpreadVolley[] Volleys => _volleys;
    #endregion
}
