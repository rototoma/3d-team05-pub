using UnityEngine;

/// <summary>
/// 보스 패턴 템포 데이터. 모든 패턴이 공유하는 대기 시간(첫 패턴 대기, 패턴 사이 간격)만 가진다.
/// 패턴별 쿨타임·거리·가중치는 각 BossPatternSO에 있다.
/// 페이즈마다 공격 템포를 바꿀 때는 이 SO 참조를 교체하는 방식으로 확장한다.
/// </summary>
[CreateAssetMenu(fileName = "BossPatternTimingSO", menuName = "Scriptable Objects/Boss Pattern/BossPatternTimingSO")]
public class BossPatternTimingSO : ScriptableObject
{
    [Header("Pattern Delay")]
    [Tooltip("전투 시작 후 첫 패턴까지 대기 (초)")]
    [SerializeField, Min(0f)] private float _firstPatternDelay = 2.2f;
    [Tooltip("패턴이 끝난 뒤 다음 패턴까지 대기 최솟값 (초)")]
    [SerializeField, Min(0f)] private float _patternIntervalMin = 1.8f;
    [Tooltip("패턴이 끝난 뒤 다음 패턴까지 대기 최댓값 (초)")]
    [SerializeField, Min(0f)] private float _patternIntervalMax = 2.2f;

    [Header("Pattern Plan")]
    [Tooltip("다음 패턴을 예약한 뒤 이 시간(초) 안에 시전하지 못하면(대상이 계속 사거리 밖으로 도망치는 등) 예약을 취소하고 다시 고른다")]
    [SerializeField, Min(0.1f)] private float _planApproachTimeout = 4f;

    #region Properties
    public float FirstPatternDelay => _firstPatternDelay;
    public float PatternIntervalMin => _patternIntervalMin;
    public float PatternIntervalMax => _patternIntervalMax;
    public float PlanApproachTimeout => _planApproachTimeout;
    #endregion

    private void OnValidate()
    {
        if (_patternIntervalMax < _patternIntervalMin)
        {
            _patternIntervalMax = _patternIntervalMin;
        }
    }
}
