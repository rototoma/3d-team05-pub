using UnityEngine;

/// <summary>
/// 내려찍기 패턴 데이터. 타마다 범위와 피해가 다르다.
/// Hits의 길이는 클립의 OnTelegraph / OnHit 이벤트 수와 같아야 한다.
/// </summary>
[CreateAssetMenu(fileName = "BossSlamPatternSO", menuName = "Scriptable Objects/Boss Pattern/BossSlamPatternSO")]
public class BossSlamPatternSO : BossPatternSO
{
    [Header("Slam")]
    [SerializeField] private BossAreaHit[] _hits;
    [Tooltip("판정 대상 레이어. 보스 자기 계층은 코드에서 제외한다")]
    [SerializeField] private LayerMask _targetLayers = ~0;
    [Tooltip("범위 중심 높이에서 위아래로 허용하는 거리 (대상 크기는 별도로 더함)")]
    [SerializeField, Min(0f)] private float _heightRange = 1f;

    #region Properties
    public BossAreaHit[] Hits => _hits;
    public LayerMask TargetLayers => _targetLayers;
    public float HeightRange => _heightRange;
    #endregion
}
