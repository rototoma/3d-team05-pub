using UnityEngine;

// 도약 낙하 패턴. 선딜 후 공중으로 뛰어올라 대상 위치에 떨어지며, 착지 지점 주변에 범위 피해를 준다
// 착지 지점은 경고 표시(CircleAoEIndicator)로 미리 보여 준다
[CreateAssetMenu(fileName = "JumpSlamPatternSO", menuName = "Data/Monster/Elite Pattern/JumpSlamPatternSO")]
public class JumpSlamPatternSO : EliteAttackPatternSO
{
    [Header("도약")]
    [Tooltip("출발 지점 기준 최고 높이(m)")]
    [SerializeField, Min(0f)] private float _jumpHeight = 6f;
    [Tooltip("뛰어올라 착지하기까지 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _airTime = 1.2f;
    [Tooltip("켜면 공중에 있는 동안 착지 지점이 대상을 따라간다. 끄면 도약 순간의 대상 위치로 고정")]
    [SerializeField] private bool _trackTargetInAir = false;
    [Tooltip("체공 시간 중 착지 지점까지 수평 이동을 마치는 비율(0~1). 1이면 체공 내내 이동, 작을수록 초반에 이동을 끝내고 나머지는 수직 낙하")]
    [SerializeField, Range(0.05f, 1f)] private float _travelPortion = 1f;

    [Header("착지")]
    [Tooltip("착지 충격 범위 반경(m)")]
    [SerializeField, Min(0.1f)] private float _landingRadius = 3f;
    [Tooltip("착지 지점 경고 표시")]
    [SerializeField] private CircleAoEIndicator _indicatorPrefab;
    [Tooltip("착지 충격 VFX. 재생이 끝나면 스스로 파괴되어야 한다 (Stop Action = Destroy)")]
    [SerializeField] private GameObject _landingVfxPrefab;

    public float JumpHeight => _jumpHeight;
    public float AirTime => _airTime;
    public bool TrackTargetInAir => _trackTargetInAir;
    public float TravelPortion => _travelPortion;
    public float LandingRadius => _landingRadius;
    public CircleAoEIndicator IndicatorPrefab => _indicatorPrefab;
    public GameObject LandingVfxPrefab => _landingVfxPrefab;
}
