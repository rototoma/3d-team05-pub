using UnityEngine;

// 엘리트 몬스터 공격 패턴의 공통 데이터. 패턴마다 이 클래스를 상속한 SO를 만든다
// 엘리트 몬스터는 MonsterDataSO의 공격 수치(사거리·선딜·후딜·쿨타임) 대신 패턴별 값을 사용한다
// 수치는 모두 미확정 값
public abstract class EliteAttackPatternSO : ScriptableObject
{
    [Header("사용 조건")]
    [Tooltip("대상과의 수평 거리가 이 값(m) 이상이어야 사용한다")]
    [SerializeField, Min(0f)] private float _minRange = 0f;
    [Tooltip("대상과의 수평 거리가 이 값(m) 이하여야 사용한다")]
    [SerializeField, Min(0f)] private float _maxRange = 10f;
    [Tooltip("이 패턴을 다시 쓸 수 있을 때까지의 시간(초). 공격 시작 시점부터 계산")]
    [SerializeField, Min(0f)] private float _coolTime = 5f;
    [Tooltip("여러 패턴을 쓸 수 있을 때 이 패턴이 선택될 가중치")]
    [SerializeField, Min(0f)] private float _weight = 1f;

    [Header("공격 타이밍")]
    [Tooltip("선딜 : 공격 모션 시작 ~ 판정(도약·발사)까지(초)")]
    [SerializeField, Min(0f)] private float _windUpTime = 0.5f;
    [Tooltip("후딜 : 공격이 끝난 뒤 다시 움직이기까지(초)")]
    [SerializeField, Min(0f)] private float _recoveryTime = 0.8f;

    [Header("피해")]
    [Tooltip("몬스터 공격력에 곱하는 배율")]
    [SerializeField, Min(0f)] private float _damageRate = 1f;

    public float MinRange => _minRange;
    public float MaxRange => _maxRange;
    public float CoolTime => _coolTime;
    public float Weight => _weight;
    public float WindUpTime => _windUpTime;
    public float RecoveryTime => _recoveryTime;
    public float DamageRate => _damageRate;

    // 대상과의 수평 거리가 사용 범위 안인지
    public bool IsInRange(float distance)
    {
        return distance >= _minRange && distance <= _maxRange;
    }

    protected virtual void OnValidate()
    {
        if (_maxRange < _minRange)
        {
            _maxRange = _minRange;
        }
    }
}
