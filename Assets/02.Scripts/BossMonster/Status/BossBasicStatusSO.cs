using UnityEngine;

// 페이즈마다 에셋을 하나씩 만든다 (Phase1, Phase2 ...). BossStatus가 페이즈 순서대로 들고 있다가 전환 시 다음 에셋으로 바꾼다.
// 언제 다음 페이즈로 넘어갈지(전환 체력 비율)는 이 에셋이 아니라 BossPhaseControlModule이 가진다.
// MaxHp는 1페이즈 에셋 값만 쓴다 (체력은 페이즈가 바뀌어도 이어진다).
// InitialAttribute는 1페이즈에서는 시작 속성이고, 2페이즈부터는 전환 시 설정할 속성이다 (None이면 직전 속성 유지).
[CreateAssetMenu(fileName = "BossBasicStatusSO", menuName = "Scriptable Objects/BossBasicStatusSO")]
public class BossBasicStatusSO : ScriptableObject //BaseStatus
{
    [Header("Health")]
    [Tooltip("최대 체력. 1페이즈 에셋 값만 사용한다")]
    [SerializeField] private float _maxHp;

    [Header("Attribute")]
    [Tooltip("1페이즈: 보스의 시작 속성 (Light / Dark). None을 쓰지 않는다.\n2페이즈부터: 이 페이즈로 전환할 때 설정할 속성. None이면 직전 속성을 유지한다")]
    [SerializeField] private DamageType _initialAttribute = DamageType.Light;

    // 수치는 미확정값. 기존 에셋에 필드가 없을 때 동작이 바뀌지 않도록 초기값을 둔다
    [Header("Phase")]
    [Tooltip("이 페이즈의 보스 행동 속도 배율 (이동·회전·공격 동작). 시간 값은 이 배율로 나눈다")]
    [SerializeField, Min(0.01f)] private float _actionSpeedMultiplier = 1f;

    // 수치는 미확정값. 기존 에셋에 필드가 없을 때 0이 되지 않도록 초기값을 둔다
    [Header("Groggy")]
    [Tooltip("그로기 게이지의 기준값 (1 이상). 게이지가 이 값에 도달하면 그로기 상태에 빠진다")]
    [SerializeField, Min(1f)] private float _maxGroggyGauge = 100f;
    [Tooltip("보스 속성과 반대 속성 공격의 그로기 게이지 증가 배율. 게이지 증가량 = 피해량 × 배율")]
    [SerializeField, Min(0f)] private float _oppositeAttributeGroggyMultiplier = 1f;
    [Tooltip("보스 속성과 같은 속성 공격의 그로기 게이지 증가 배율. 0이면 게이지가 오르지 않는다")]
    [SerializeField, Min(0f)] private float _sameAttributeGroggyMultiplier = 0f;
    [Tooltip("그로기 유지 시간 (초). GroggyStart → Groggy 루프를 이 시간 동안 유지한 뒤 GroggyEnd를 재생한다")]
    [SerializeField, Min(0f)] private float _groggyDuration = 5f;
    [Tooltip("그로기 중 받는 피해에 곱하는 배율")]
    [SerializeField, Min(1f)] private float _groggyDamageMultiplier = 2f;

    // 수치는 미확정값. 기존 에셋에 필드가 없을 때 0이 되지 않도록 일반 몬스터(MonsterDataSO)와 같은 초기값을 둔다
    [Header("Light Stack")]
    [Tooltip("이 페이즈의 최대 빛 스택. 페이즈가 바뀌어 최대치가 줄면 넘는 스택은 잘린다")]
    [SerializeField, Min(0)] private int _maxLightStack = 6;
    [Tooltip("빛 공격을 이 시간(초) 동안 받지 않으면 빛 스택이 줄기 시작한다")]
    [SerializeField, Min(0f)] private float _lightStackDeclineTime = 8f;
    [Tooltip("빛 스택이 줄기 시작한 뒤 1씩 줄어드는 간격 (초)")]
    [SerializeField, Min(0f)] private float _lightStackDeclineInterval = 2f;

    [Header("Movement")]
    [SerializeField] private float _moveSpeed;

    // 수치는 미확정값
    [Header("Chase Prediction")]
    [Tooltip("추적 목적지를 대상의 예상 위치로 잡을 때 쓰는 예측 시간의 상한 (초). 예측 시간은 거리 ÷ 이동 속도로 자동 계산된다. 0이면 예측하지 않는다")]
    [SerializeField, Min(0f)] private float _chaseMaxPredictionTime = 1f;
    [Tooltip("이 거리(m) 이상 떨어져 있으면 예측을 온전히 적용한다. 추적 사거리(ChasingRange)에 가까워질수록 예측을 줄여 0으로 만든다")]
    [SerializeField, Min(0f)] private float _chaseFullPredictionDistance = 8f;

    // 수치는 미확정값. 기존 에셋에 필드가 없을 때 0이 되지 않도록 초기값을 둔다
    [Header("Turning")]
    [Tooltip("Idle에서 정면과 대상 사이 각도가 이 값(도) 이상이면 Turning State로 전환한다")]
    [SerializeField, Range(0f, 180f)] private float _turnAngleThreshold = 60f;
    [Tooltip("Turning State에서의 회전 속도 (도/초)")]
    [SerializeField, Min(1f)] private float _turnSpeed = 90f;
    [Tooltip("대상의 예상 위치를 계산할 때 쓰는 예측 시간의 상한 (초). 예측 시간은 회전에 걸릴 시간으로 자동 계산된다")]
    [SerializeField, Min(0f)] private float _maxTurnPredictionTime = 1f;

    [Tooltip("Turning 진입 시 대상이 정면 기준 이 각도(도) 이상, 즉 거의 등 뒤에 있으면 빠른 뒤돌기(TurnAround)로 회전한다")]
    [SerializeField, Range(0f, 180f)] private float _turnAroundAngleThreshold = 135f;
    [Tooltip("뒤돌기(TurnAround)의 회전 속도 (도/초). 너무 빠르면 뒤돌기 애니메이션이 거의 보이지 않는다")]
    [SerializeField, Min(1f)] private float _turnAroundSpeed = 180f;

    [Header("Combat")]
    [SerializeField] private float _attackPower;
    [Tooltip("최소 거리(m). 예약 패턴과 관계없이 이 거리 안으로는 더 다가가지 않는다. 보스는 평소 예약 패턴의 Max Range 안에 들어오면 추적을 멈춘다")]
    [SerializeField] private float _chasingRange;

    #region Properties
    public float MaxHp => _maxHp;
    public float MaxGroggyGauge => _maxGroggyGauge;
    public DamageType InitialAttribute => _initialAttribute;
    public float ActionSpeedMultiplier => _actionSpeedMultiplier;
    public float OppositeAttributeGroggyMultiplier => _oppositeAttributeGroggyMultiplier;
    public float SameAttributeGroggyMultiplier => _sameAttributeGroggyMultiplier;
    public float GroggyDuration => _groggyDuration;
    public float GroggyDamageMultiplier => _groggyDamageMultiplier;
    public int MaxLightStack => _maxLightStack;
    public float LightStackDeclineTime => _lightStackDeclineTime;
    public float LightStackDeclineInterval => _lightStackDeclineInterval;
    public float MoveSpeed => _moveSpeed;
    public float ChaseMaxPredictionTime => _chaseMaxPredictionTime;
    public float ChaseFullPredictionDistance => _chaseFullPredictionDistance;
    public float TurnAngleThreshold => _turnAngleThreshold;
    public float TurnSpeed => _turnSpeed;
    public float MaxTurnPredictionTime => _maxTurnPredictionTime;
    public float TurnAroundAngleThreshold => _turnAroundAngleThreshold;
    public float TurnAroundSpeed => _turnAroundSpeed;
    public float AttackPower => _attackPower;
    public float ChasingRange => _chasingRange;
    #endregion
}
