using System;
using UnityEngine;

/// <summary>
/// 보스의 런타임 스탯(HP, 속성, 이동속도, 공격력)을 관리한다.
/// 빛 스택과 그로기는 전용 컴포넌트(BossLightStackModule, BossGroggyModule)가 맡고, 이 컴포넌트가 피격 시 두 컴포넌트를 호출한다.
/// 다른 모듈은 SO가 아니라 이 컴포넌트를 참조한다.
/// 초기화는 BossController가 Initialize()를 호출해 수행한다.
/// </summary>
public class BossStatus : MonoBehaviour, IDamageable
{
    [Header("Basic Status Data")]
    [Tooltip("페이즈 순서대로 넣는다 (0번 = 1페이즈). 페이즈가 전환되면 다음 원소의 값으로 Status가 바뀐다")]
    [SerializeField] private BossBasicStatusSO[] _phaseStatuses;

    [Header("Runtime Status")]
    [SerializeField] private float _maxHp;
    [SerializeField] private float _currentHp;
    [SerializeField] private bool _isDead;

    [Header("Attribute Status")]
    [Tooltip("현재 보스 속성 (Light / Dark). 그로기 게이지 증가 배율이 이 값과 공격 속성의 관계로 정해진다")]
    [SerializeField] private DamageType _currentAttribute;

    [Header("Combat Status")]
    [SerializeField] private float _currentMoveSpeed;
    [SerializeField] private float _basicAttackPower;

    [Header("Sub Modules")]
    [Tooltip("보스의 빛 스택 컴포넌트. 비어 있으면 같은 오브젝트에서 찾는다")]
    [SerializeField] private BossLightStackModule _lightStack;
    [Tooltip("보스의 그로기 컴포넌트. 비어 있으면 같은 오브젝트에서 찾는다")]
    [SerializeField] private BossGroggyModule _groggy;

    private BossBasicStatusSO _currentStatusData;   // 현재 페이즈의 데이터. 페이즈 인덱스는 BossPhaseControlModule이 관리하고 ApplyPhase()로 넘겨준다

    /// <summary>
    /// Boss가 피격받았을 때 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(파티클 시스템이나 SFX, VFX 컨트롤러 등)에서 사용하기 위한 용도. 이 외에는 BossManager를 참조할 것.
    /// 피격 정보(DamageInfo)를 함께 넘긴다.
    /// </summary>
    public event Action<DamageInfo> OnHit;

    /// <summary>
    /// Boss가 사망했을 때 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(파티클 시스템이나 SFX, VFX 컨트롤러 등)에서 사용하기 위한 용도. 이 외에는 BossManager를 참조할 것.
    /// </summary>
    public event Action OnDied;

    /// <summary>
    /// 보스 속성이 바뀌었을 때 바뀐 속성과 함께 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(속성별 외형·VFX 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action<DamageType> OnAttributeChanged;

    /// <summary>
    /// 피해로 체력이 바뀐 직후 현재 체력과 최대 체력과 함께 호출되는 이벤트. 사망 처리보다 먼저 호출되므로 현재 체력이 0일 수 있다.
    /// BossPhaseControlModule이 페이즈 전환 조건을 판정하는 데 쓴다.
    /// </summary>
    public event Action<float, float> OnHpChanged;

    #region Properties

    public float MaxHp => _maxHp;
    public float CurrentHp => _currentHp;
    public bool IsDead => _isDead;

    public DamageType CurrentAttribute => _currentAttribute;

    public float CurrentMoveSpeed => _currentMoveSpeed;
    public float BasicAttackPower => _basicAttackPower;

    public BossLightStackModule LightStack => _lightStack;
    public BossGroggyModule Groggy => _groggy;

    /// <summary>
    /// 페이즈 Status 데이터 개수 (= 보스의 페이즈 수)
    /// </summary>
    public int PhaseCount => _phaseStatuses.Length;

    /// <summary>
    /// 현재 페이즈의 보스 행동 속도 배율 (이동·회전·공격 동작)
    /// </summary>
    public float ActionSpeedMultiplier => _currentStatusData.ActionSpeedMultiplier;

    public float ChasingRange => _currentStatusData.ChasingRange;
    public float ChaseMaxPredictionTime => _currentStatusData.ChaseMaxPredictionTime;
    public float ChaseFullPredictionDistance => _currentStatusData.ChaseFullPredictionDistance;

    public float TurnAngleThreshold => _currentStatusData.TurnAngleThreshold;
    public float TurnSpeed => _currentStatusData.TurnSpeed;
    public float MaxTurnPredictionTime => _currentStatusData.MaxTurnPredictionTime;
    public float TurnAroundAngleThreshold => _currentStatusData.TurnAroundAngleThreshold;
    public float TurnAroundSpeed => _currentStatusData.TurnAroundSpeed;

    #endregion

    /// <summary>
    /// SO 기본값으로 런타임 스탯을 초기화한다. BossController가 호출한다.
    /// </summary>
    /// <returns>SO가 할당되지 않았으면 false</returns>
    public bool Initialize()
    {
        if (!ValidatePhaseStatuses() || !AcquireSubModules())
        {
            enabled = false;
            return false;
        }

        // 그로기가 풀리면 보스 속성을 반대 속성으로 바꾼다. Initialize가 다시 불려도 중복 구독하지 않게 먼저 해제한다
        _groggy.OnGroggyEnded -= HandleGroggyEnded;
        _groggy.OnGroggyEnded += HandleGroggyEnded;

        InitializeStats();
        return true;
    }

    private void OnDestroy()
    {
        if (_groggy != null)
        {
            _groggy.OnGroggyEnded -= HandleGroggyEnded;
        }
    }

    private bool ValidatePhaseStatuses()
    {
        if (_phaseStatuses == null || _phaseStatuses.Length == 0)
        {
            Debug.LogError($"[{nameof(BossStatus)}] BossBasicStatusSO(Phase Statuses)가 할당되지 않았습니다.", this);
            return false;
        }

        for (int i = 0; i < _phaseStatuses.Length; i++)
        {
            if (_phaseStatuses[i] == null)
            {
                Debug.LogError($"[{nameof(BossStatus)}] Phase Statuses의 {i}번 원소가 비어 있습니다.", this);
                return false;
            }
        }

        if (_phaseStatuses[0].InitialAttribute == DamageType.None)
        {
            Debug.LogWarning($"[{nameof(BossStatus)}] 1페이즈 데이터의 InitialAttribute가 None입니다. 보스가 속성 없이 시작하고, 그로기가 끝나도 속성이 바뀌지 않습니다.", this);
        }

        return true;
    }

    private bool AcquireSubModules()
    {
        if (_lightStack == null)
        {
            _lightStack = GetComponent<BossLightStackModule>();
        }

        if (_groggy == null)
        {
            _groggy = GetComponent<BossGroggyModule>();
        }

        if (_lightStack == null || _groggy == null)
        {
            Debug.LogError($"[{nameof(BossStatus)}] {nameof(BossLightStackModule)}, {nameof(BossGroggyModule)} 중 할당되지 않은 것이 있습니다.", this);
            return false;
        }

        return true;
    }

    // 체력·속성은 1페이즈 데이터로만 초기화하고, 페이즈마다 바뀌는 값은 ApplyPhaseStatus가 채운다
    private void InitializeStats()
    {
        BossBasicStatusSO firstPhase = _phaseStatuses[0];

        _maxHp = firstPhase.MaxHp;
        _currentHp = _maxHp;
        _isDead = false;

        _currentAttribute = firstPhase.InitialAttribute;

        _groggy.ResetState();

        _lightStack.enabled = true;
        _lightStack.ResetStack();

        ApplyPhaseStatus(firstPhase);
    }

    // 페이즈마다 바뀌는 런타임 값을 해당 페이즈 데이터로 바꾼다.
    // SO를 바로 읽는 프로퍼티(TurnSpeed 등)는 _currentStatusData만 바꾸면 따라 바뀐다.
    private void ApplyPhaseStatus(BossBasicStatusSO data)
    {
        _currentStatusData = data;

        _currentMoveSpeed = data.MoveSpeed;
        _basicAttackPower = data.AttackPower;

        _lightStack.ApplySettings(data.MaxLightStack, data.LightStackDeclineTime, data.LightStackDeclineInterval);
        _groggy.ApplySettings(data);
    }

    public virtual DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (_isDead) return DamageResult.Miss;

        // 빛 폭발 순서: 어둠 공격 피해 → 스택 0 → 빛 폭발(일반 몬스터와 같은 규칙, 상세기획서 2번 문서).
        // 폭발은 이 피해를 모두 처리한 뒤 LightBurst.Explode로 일으킨다. 보스가 받는 폭발 피해는
        // 빛 속성(IsExplosion)으로 이 메서드를 다시 거친다.
        OnHit?.Invoke(damageInfo);
        int consumedLightStack = ApplyLightStack(damageInfo);
        bool isExploded = consumedLightStack > 0;

        float damage = damageInfo.Amount * _groggy.DamageMultiplier;

        _currentHp = Mathf.Max(_currentHp - damage, 0f);

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnHpChanged(_currentHp, _maxHp);
        }

        OnHpChanged?.Invoke(_currentHp, _maxHp);

        // 같은 타격으로 죽으면 그로기보다 사망이 우선한다
        if (_currentHp <= 0f)
        {
            HandleDeath();
            return new DamageResult(isHit: true, isExploded: isExploded, isKilled: true);
        }

        // 그로기 게이지는 빛 폭발 배율과 무관하게 원래 피해량 기준으로 쌓는다
        _groggy.AddGroggyGauge(damageInfo, _currentAttribute);

        // 폭발 피해로 보스가 죽을 수 있으므로 사망 여부는 폭발 뒤에 판단한다.
        if (consumedLightStack > 0)
        {
            LightBurst.Explode(this, transform.position, consumedLightStack, damageInfo.Attacker);
        }

        return new DamageResult(isHit: true, isExploded: isExploded, isKilled: _isDead);
    }

    // 빛 공격이면 스택을 쌓고, 어둠 공격이면 스택을 모두 소모한다. 소모한 스택 수를 반환한다.
    // 빛 폭발 피해는 스택 소멸 타이머를 초기화하지 않고 다른 폭발도 일으키지 않으므로 건너뛴다.
    private int ApplyLightStack(DamageInfo damageInfo)
    {
        if (damageInfo.IsExplosion) return 0;

        switch (damageInfo.Type)
        {
            case DamageType.Light:
                _lightStack.AddLightStack(damageInfo.LightStackAmount);
                return 0;
            case DamageType.Dark:
                return _lightStack.ConsumeLightStack();
            default:
                return 0;
        }
    }

    /// <summary>
    /// Status 값을 해당 페이즈 데이터로 바꾼다. BossPhaseControlModule이 다음 페이즈로 넘어갈 때 호출한다.
    /// 체력은 그대로 이어진다. 요구 속성은 그 페이즈 데이터의 InitialAttribute가 None이면 유지하고, Light / Dark면 그 속성으로 바꾼다.
    /// </summary>
    /// <param name="phaseIndex">페이즈 인덱스 (0 = 1페이즈)</param>
    public void ApplyPhase(int phaseIndex)
    {
        if (phaseIndex < 0 || phaseIndex >= _phaseStatuses.Length)
        {
            Debug.LogError($"[{nameof(BossStatus)}] 페이즈 인덱스 {phaseIndex}에 해당하는 Phase Statuses 원소가 없습니다.", this);
            return;
        }

        ApplyPhaseStatus(_phaseStatuses[phaseIndex]);

        if (_currentStatusData.InitialAttribute != DamageType.None)
        {
            SetAttribute(_currentStatusData.InitialAttribute);
        }
    }

    /// <summary>
    /// 해당 페이즈로 넘어간 뒤의 속성을 미리 알려준다. ApplyPhase와 같은 규칙(InitialAttribute가 None이면 현재 속성 유지)을 따른다.
    /// 페이즈 전환 연출이 넘어가기 전에 다음 속성 색을 쓰는 용도.
    /// </summary>
    /// <param name="phaseIndex">페이즈 인덱스 (0 = 1페이즈). 범위를 벗어나면 현재 속성을 반환한다</param>
    public DamageType GetAttributeForPhase(int phaseIndex)
    {
        if (phaseIndex < 0 || phaseIndex >= _phaseStatuses.Length) return _currentAttribute;

        DamageType attribute = _phaseStatuses[phaseIndex].InitialAttribute;
        return attribute != DamageType.None ? attribute : _currentAttribute;
    }

    // 그로기가 풀리면 보스 속성이 반대 속성으로 바뀐다 (사망으로 끊긴 경우는 바꾸지 않는다)
    private void HandleGroggyEnded()
    {
        if (_isDead) return;

        SetAttribute(GetOppositeAttribute(_currentAttribute));
    }

    /// <summary>
    /// 현재 보스 속성을 바꾼다. 바뀐 속성에 맞춰 그로기 게이지 증가 배율도 달라진다.
    /// </summary>
    public void SetAttribute(DamageType attribute)
    {
        if (_currentAttribute == attribute) return;

        _currentAttribute = attribute;

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnBossAttributeChanged(_currentAttribute);
        }

        OnAttributeChanged?.Invoke(_currentAttribute);
    }

    private static DamageType GetOppositeAttribute(DamageType attribute)
    {
        switch (attribute)
        {
            case DamageType.Light: return DamageType.Dark;
            case DamageType.Dark: return DamageType.Light;
            default: return attribute;
        }
    }

    private void HandleDeath()
    {
        _isDead = true;

        // 남은 스택을 비우고 감소 타이머(Update)도 멈춘다
        _lightStack.ResetStack();
        _lightStack.enabled = false;

        OnDied?.Invoke();

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnDied();
        }
    }
}
