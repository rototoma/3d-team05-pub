using UnityEngine;
using UnityEngine.Serialization;

// 몬스터 종류별 기준 스탯 (읽기 전용)
// 실제 값은 매니저가 StageScalingSO의 배율을 곱해서 Monster에 넘겨줌
[CreateAssetMenu(fileName = "MonsterDataSO", menuName = "Data/Monster/MonsterDataSO")]
public class MonsterDataSO : ScriptableObject
{
    [Header("기본 스탯")]
    [SerializeField] private float _baseHealth = 100f;
    [SerializeField] private float _baseMoveSpeed = 3f;
    [SerializeField] private float _baseDamage = 10f;
    [SerializeField] private float _attackCoolTime = 2f;
    [SerializeField] private float _attackRange = 20f;
    [SerializeField] private int _baseExp = 7;

    [Header("공격 타이밍")]
    [SerializeField] private float _attackWindUpTime = 0.3f; // 선딜 : 공격 모션 시작 ~ 판정까지
    [SerializeField] private float _attackRecoveryTime = 0.5f; // 후딜 : 판정 후 다시 움직이기까지

    [Header("공격 판정")]
    [SerializeField] private float _attackAngle = 90f; // 정면 기준 판정 각도 (전체 각도)

    [Header("피격 연출")]
    [SerializeField] private float _damagedTime = 0.1f;
    [SerializeField] private Color _damagedColor = Color.red;

    [Header("사망 연출")]
    [SerializeField] private float _deathFadeDelay = 1.3f; // 사망 후 페이드 시작까지 (Die 애니메이션 재생 시간)
    [SerializeField] private float _deathFadeDuration = 1f; // Alpha 1 → 0 까지 걸리는 시간

    [Header("빛 스택")]
    [SerializeField] private int _baseLightStack = 6;
    [SerializeField] private int _lightStackDeclineTime = 8; // 이 시간 동안 빛 공격을 받지 않았을 때 스택이 감소
    [SerializeField] private int _lightStackDeclineInterval = 2; // 빛 스택이 감소하는 간격

    public float BaseHealth => _baseHealth;
    public float BaseMoveSpeed => _baseMoveSpeed;
    public float BaseDamage => _baseDamage;
    public float AttackCoolTime => _attackCoolTime;
    public float AttackRange => _attackRange;
    public float AttackWindUpTime => _attackWindUpTime;
    public float AttackRecoveryTime => _attackRecoveryTime;
    public float AttackAngle => _attackAngle;
    public float DamagedTime => _damagedTime;
    public float LightStackDeclineTime => _lightStackDeclineTime;
    public float LightStackDeclineInterval => _lightStackDeclineInterval;
    public Color DamagedColor => _damagedColor;
    public float DeathFadeDelay => _deathFadeDelay;
    public float DeathFadeDuration => _deathFadeDuration;
    public int BaseLightStack => _baseLightStack;
    public int BaseExp => _baseExp;
}