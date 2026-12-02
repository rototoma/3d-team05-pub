using System;
using UnityEngine;

/// <summary>
/// 일반 몬스터 소환 패턴 데이터. 어떤 몬스터를 몇 마리, 몇 초 간격으로, 보스 주변 어느 범위에 소환할지 정한다.
/// Groups 순서대로, 그룹 안에서는 Count만큼 차례로 한 마리씩 소환한다.
/// 소환 위치는 보스 루트를 중심으로 Min ~ Max Radius 사이(고리 모양)의 NavMesh 위에서 무작위로 고른다.
/// </summary>
[CreateAssetMenu(fileName = "BossSummonPatternSO", menuName = "Scriptable Objects/Boss Pattern/BossSummonPatternSO")]
public class BossSummonPatternSO : BossPatternSO
{
    [Header("Summon")]
    [Tooltip("소환할 몬스터와 마리 수. 배열 순서대로 소환한다. 프리팹에는 NavMeshAgent가 있어야 한다")]
    [SerializeField] private SpawnGroup[] _groups = Array.Empty<SpawnGroup>();
    [Tooltip("모든 몬스터에 공통으로 쓰는 소환 간격 (초). 첫 마리는 소환 시작(OnHit) 순간에 나온다")]
    [SerializeField, Min(0f)] private float _spawnInterval = 0.5f;
    [Tooltip("보스 루트에서 소환 위치까지의 최소 수평 거리 (m). 보스 몸과 겹치지 않을 만큼 잡는다")]
    [SerializeField, Min(0f)] private float _minRadius = 3f;
    [Tooltip("보스 루트에서 소환 위치까지의 최대 수평 거리 (m)")]
    [SerializeField, Min(0f)] private float _maxRadius = 7f;

    [Header("Placement")]
    [Tooltip("무작위로 고른 지점에서 가장 가까운 NavMesh 위치를 찾을 반경 (m)")]
    [SerializeField, Min(0.1f)] private float _navMeshSampleRadius = 2f;
    [Tooltip("보스 발 높이와 소환 위치의 높이 차가 이 값(m)을 넘으면 다른 지점을 고른다")]
    [SerializeField, Min(0f)] private float _maxHeightDifference = 2f;
    [Tooltip("알맞은 소환 위치를 찾기 위해 다시 고르는 횟수. 모두 실패하면 보스 근처 NavMesh에 소환한다")]
    [SerializeField, Min(1)] private int _positionRetryCount = 10;

    #region Properties
    public SpawnGroup[] Groups => _groups;
    public float SpawnInterval => _spawnInterval;
    public float MinRadius => _minRadius;
    public float MaxRadius => _maxRadius;
    public float NavMeshSampleRadius => _navMeshSampleRadius;
    public float MaxHeightDifference => _maxHeightDifference;
    public int PositionRetryCount => _positionRetryCount;

    /// <summary>
    /// 한 번 소환할 때 나오는 전체 마리 수 (프리팹이 빈 그룹은 제외).
    /// </summary>
    public int TotalCount
    {
        get
        {
            int total = 0;
            if (_groups == null) return total;

            foreach (SpawnGroup group in _groups)
            {
                if (group == null || group.MonsterPrefab == null) continue;

                total += group.Count;
            }

            return total;
        }
    }
    #endregion

    protected override void OnValidate()
    {
        base.OnValidate();

        if (_maxRadius < _minRadius)
        {
            _maxRadius = _minRadius;
        }
    }
}
