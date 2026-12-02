using UnityEngine;

/// <summary>
/// 돌진 패턴 데이터. 준비(제자리 조준) → 돌진(직진) → 마무리 순서로 진행한다.
/// 돌진거리(RushDistance)는 돌진할 때 이동하는 거리이고, 패턴을 쓸지 정하는 Min/Max Range와는 별개다.
/// 시간·속도 값은 1페이즈(행동 속도 배율 1) 기준이다. 실행 시 BossStatus.ActionSpeedMultiplier를 적용한다 (거리는 그대로).
///
/// 공통 Animation 필드 설정:
///   Clip / Animator State Name = 마무리 클립(RushAttackEnd). 이 클립이 끝나면 패턴이 끝난다.
///   Animator Trigger = 준비 시작 트리거(RushReady).
/// </summary>
[CreateAssetMenu(fileName = "BossRushPatternSO", menuName = "Scriptable Objects/Boss Pattern/BossRushPatternSO")]
public class BossRushPatternSO : BossPatternSO
{
    [Header("Ready")]
    [Tooltip("돌진 전 제자리에서 대상을 조준하는 시간 (초)")]
    [SerializeField, Min(0f)] private float _readyDuration = 1.5f;
    [Tooltip("조준 중 회전 속도 (도/초)")]
    [SerializeField, Min(0f)] private float _readyTurnSpeed = 120f;

    [Header("Rush")]
    [Tooltip("돌진할 때 이동하는 거리 (m). Min/Max Range와 별개")]
    [SerializeField, Min(0.1f)] private float _rushDistance = 14f;
    [Tooltip("돌진 속도 (m/s)")]
    [SerializeField, Min(0.1f)] private float _rushSpeed = 18f;
    [Tooltip("한 프레임 동안 실제 이동량이 기대 이동량의 이 비율보다 작으면 막힌 것으로 보고 돌진을 끝낸다")]
    [SerializeField, Range(0f, 1f)] private float _blockedSpeedRatio = 0.2f;

    [Header("Animator")]
    [Tooltip("준비 시작 State 이름. 애니메이터가 이 State에 들어간 뒤부터 ReadyDuration을 센다 (걷기에서 Idle로 돌아오는 동안은 세지 않음)")]
    [SerializeField] private string _readyStateName = "RushReadyStart";
    [Tooltip("준비 → 돌진으로 넘어갈 때 켜는 트리거")]
    [SerializeField] private string _rushTrigger = "RushAttack";
    [Tooltip("돌진 → 마무리로 넘어갈 때 켜는 트리거")]
    [SerializeField] private string _endTrigger = "RushEnd";

    [Header("Hit")]
    [Tooltip("공격력에 곱하는 피해 배율. 돌진 한 번에 대상마다 한 번만 맞는다")]
    [SerializeField, Min(0f)] private float _damageRate = 1.5f;
    [Tooltip("접촉 판정 반경 (m)")]
    [SerializeField, Min(0.1f)] private float _hitRadius = 1.5f;
    [Tooltip("접촉 판정 중심. 보스 기준 로컬 위치 (스케일 무시)")]
    [SerializeField] private Vector3 _hitLocalOffset = new Vector3(0f, 1f, 1f);
    [Tooltip("판정 대상 레이어. 보스 자기 계층은 코드에서 제외한다")]
    [SerializeField] private LayerMask _targetLayers = ~0;
    [Tooltip("판정 중심 높이에서 위아래로 허용하는 거리 (대상 크기는 별도로 더함)")]
    [SerializeField, Min(0f)] private float _heightRange = 1.5f;

    #region Properties
    public float ReadyDuration => _readyDuration;
    public float ReadyTurnSpeed => _readyTurnSpeed;
    public float RushDistance => _rushDistance;
    public float RushSpeed => _rushSpeed;
    public float BlockedSpeedRatio => _blockedSpeedRatio;
    public string ReadyStateName => _readyStateName;
    public string RushTrigger => _rushTrigger;
    public string EndTrigger => _endTrigger;
    public float DamageRate => _damageRate;
    public float HitRadius => _hitRadius;
    public Vector3 HitLocalOffset => _hitLocalOffset;
    public LayerMask TargetLayers => _targetLayers;
    public float HeightRange => _heightRange;

    /// <summary>
    /// 준비 + 돌진에 걸리는 예상 시간 (마무리 클립 제외)
    /// </summary>
    public float ExpectedActionDuration => _readyDuration + _rushDistance / _rushSpeed;
    #endregion
}
