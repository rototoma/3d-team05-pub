using UnityEngine;
using UnityEngine.AI;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

// 몬스터의 부모 클래스
public abstract class Monster : MonoBehaviour, IDamageable, ILightStackable, IStunnable, ISpawnable
{
    [SerializeField] private MonsterDataSO _data;
    [SerializeField] private MonsterFeedback _feedback;
    [SerializeField] private Transform _hpBarAnchor;
    [SerializeField] private Exp _expPrefab;
    [Tooltip("처치 시 확률적으로 떨어뜨릴 체력 회복 구슬. 비워 두면 떨어뜨리지 않는다")]
    [SerializeField] private HealOrb _healOrbPrefab;
    [Tooltip("처치 시 체력 회복 구슬을 떨어뜨릴 확률 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float _healOrbDropChance = 0.15f;
    [SerializeField] private MonsterLightMark _lightMark;

    [Header("Named HUD (엘리트)")]
    [Tooltip("켜면 머리 위 체력바 대신 화면 하단의 보스 체력바(EliteMonsterHUDManager → NamedMonsterHUD)에 체력·빛 스택을 표시한다")]
    [SerializeField] private bool _useNamedMonsterHUD;
    [Tooltip("보스 체력바에 표시할 이름")]
    [SerializeField] private string _displayName;

    private NavMeshAgent _agent;
    private Transform _target;

    // 몬스터 스탯
    private float _maxHealth;
    private float _currentHealth;
    private float _moveSpeed;
    private float _damage;

    private int _maxLightStack;
    private int _lightStack = 0;
    private int _exp;

    private float _attackCoolTimer; // 다음 공격까지 남은 시간
    private float _lightStackDeclineTimer;
    private float _lightStackDeclineIntervalTimer;

    private MonsterStateBase _state;
    private bool _hasStarted;   // Start에서 첫 초기화를 마쳤는지. 풀 재사용 시 OnSpawned가 다시 초기화한다

    // 자식 클래스에서 읽기 전용으로 사용
    public MonsterDataSO Data => _data;
    public float MaxHealth => _maxHealth;
    public float CurrentHealth => _currentHealth;
    public float MoveSpeed => _moveSpeed;
    public float Damage => _damage;
    public float Exp => _exp;
    public int LightStack => _lightStack;
    public int MaxLightStack => _maxLightStack;
    public MonsterStateBase State => _state;
    public Transform HpBarAnchor => _hpBarAnchor;
    public MonsterFeedback Feedback => _feedback;
    public bool IsAttackReady => _attackCoolTimer <= 0f;
    public bool UsesNamedMonsterHUD => _useNamedMonsterHUD;
    public string DisplayName => _displayName;

    // 보스 체력바에 표시하는 몬스터이고 씬에 EliteMonsterHUDManager가 있을 때만 true
    private bool HasNamedHUD => _useNamedMonsterHUD && EliteMonsterHUDManager.HasInstance;

    // 공격 타이밍. 기본은 MonsterDataSO 값이며, 공격 패턴이 여러 개인 몬스터는 현재 패턴의 값으로 override한다
    public virtual float AttackWindUpTime => _data.AttackWindUpTime;
    public virtual float AttackRecoveryTime => _data.AttackRecoveryTime;

    // 슈퍼아머 : 피해는 그대로 받지만 피격 경직(DamagedState)으로 넘어가지 않아 하던 행동이 끊기지 않는다
    public virtual bool HasSuperArmor => false;

    // 사망 후 페이드가 시작되기까지의 시간. 사망 연출이 긴 몬스터는 연출 시간만큼 늘려서 override한다
    public virtual float DeathFadeDelay => _data.DeathFadeDelay;

    // 빛 폭발처럼 몸 전체에 터지는 연출을 낼 위치. 몸통이 루트와 떨어져 움직이는 몬스터(샌드웜 등)는 override한다
    public virtual Vector3 EffectPosition => transform.position;

    // DeadState 진입 시 1회. 몬스터 고유의 사망 연출을 시작할 때 override한다 (Feedback.PlayDie보다 먼저 호출)
    public virtual void OnDie()
    {
    }

    public IdleState IdleState { get; private set; }
    public RoamingState RoamingState { get; private set; }
    public TrackingState TrackingState { get; private set; }
    public AttackState AttackState { get; private set; }
    public DamagedState DamagedState { get; private set; }
    public StunState StunState { get; private set; }
    public DeadState DeadState { get; private set; }
    public NavMeshAgent Agent => _agent;
    public Transform Target => _target;

    private void Start()
    {
        InitState();
        InitComponent();
        Init();
        _hasStarted = true;
    }

    // 풀에서 다시 꺼낼 때 사망 처리(콜라이더·이동 정지)를 되돌리고 처음 상태로 초기화한다.
    // 처음 스폰될 때는 아직 Start 전이므로 Start가 초기화한다
    public virtual void OnSpawned()
    {
        if (!_hasStarted || !enabled) return;

        if (TryGetComponent(out CapsuleCollider capsule))
        {
            capsule.enabled = true;
        }

        // 비활성 동안 옮긴 위치로 에이전트를 맞춘다
        _agent.Warp(transform.position);
        _agent.isStopped = false;

        Init();
    }

    public virtual void OnDespawned()
    {
    }

    protected virtual void Update()
    {
        if (_attackCoolTimer > 0f)
        {
            _attackCoolTimer -= Time.deltaTime;
        }

        DeclineLightStackByTimer();
        StopCombatIfTargetDead();

        _state?.Update();
    }

    // 플레이어가 죽어 런이 끝나면 추적·공격(진행 중인 공격 포함)을 멈추고 제자리에서 대기한다.
    // 피격·기절이 끝나 추적으로 돌아오거나 사망 후 새로 소환된 몬스터도 다음 프레임에 여기서 멈춘다
    private void StopCombatIfTargetDead()
    {
        if (_state != TrackingState && _state != AttackState) return;
        if (PlayerManager.Instance == null || !PlayerManager.Instance.IsPlayerDead) return;

        ChangeState(IdleState);
    }

    // 비활성화(풀 반환)·파괴될 때 붙어 있던 HpBar를 반환 (보스 체력바에 표시 중이면 내린다)
    protected virtual void OnDisable()
    {
        if (HpBarManager.Instance != null)
        {
            HpBarManager.Instance.Release(this);
        }

        if (HasNamedHUD)
        {
            EliteMonsterHUDManager.Instance.Unregister(this);
        }
    }

    // 몬스터가 풀에서 반환될 때도 호출될 부분
    protected virtual void Init()
    {
        InitStats();

        if (HasNamedHUD)
        {
            EliteMonsterHUDManager.Instance.Register(this);
        }

        _agent.speed = _moveSpeed;
        _agent.stoppingDistance = _data.AttackRange * 0.9f;

        _state = null;
        ChangeState(TrackingState);
    }

    // 몬스터 기본 스탯 SO 데이터로 초기화
    private void InitStats()
    {
        // TODO : 스테이지에 따른 배율 적용
        _maxHealth = _data.BaseHealth;
        _currentHealth = _maxHealth;

        _maxLightStack = _data.BaseLightStack;
        _lightStack = 0;
        RefreshLightMark();

        ResetTimer();

        _moveSpeed = _data.BaseMoveSpeed;
        _damage = _data.BaseDamage;
        _exp = _data.BaseExp;
        _attackCoolTimer = 0f;
    }

    // 상태 변수 초기화
    private void InitState()
    {
        IdleState = new IdleState(this);
        TrackingState = new TrackingState(this);
        AttackState = new AttackState(this);
        RoamingState = new RoamingState(this);
        DamagedState = new DamagedState(this);
        StunState = new StunState(this);
        DeadState = new DeadState(this);
    }

    private void InitComponent()
    {
        if (_agent == null)
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        // Init()에서 TrackingState에 진입하며 Feedback을 사용하므로 그 전에 확보
        if (_feedback == null)
        {
            _feedback = GetComponentInChildren<MonsterFeedback>();
        }

        // 빛 스택 표식. 몸체 렌더러를 수집해 두고 이후 스택 변화 때마다 RefreshLightMark()로 갱신
        if (_lightMark == null)
        {
            _lightMark = GetComponentInChildren<MonsterLightMark>(true);
        }

        if (_lightMark != null)
        {
            _lightMark.Bind(this);
        }

        if (PlayerManager.Instance == null)
        {
            Debug.LogError($"PlayerManager의 Instance를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        _target = PlayerManager.Instance.Player;
        _agent.speed = MoveSpeed;
        _agent.stoppingDistance = _data.AttackRange * 0.9f; // 사거리 바로 안쪽에서 멈춤
    }

    // 상태 변경
    public void ChangeState(MonsterStateBase nextState)
    {
        if (_state == DeadState) return;

        _state?.Exit();
        _state = nextState;
        _state.Enter();
    }

    // TrackingState가 매 프레임 호출한다. true를 반환하면 Attack으로 전환
    // 기본 : 멈춤 거리(공격 사거리)까지 다가갔고 쿨타임이 끝난 경우.
    // 공격 패턴이 여러 개인 몬스터는 override해서 이번에 쓸 패턴을 고른다
    public virtual bool TrySelectAttack()
    {
        return _agent.hasPath
            && !_agent.pathPending
            && _agent.remainingDistance <= _agent.stoppingDistance
            && IsAttackReady;
    }

    // 공격 시작 시 호출. 쿨타임은 공격 시작 시점부터 계산
    public virtual void StartAttackCooldown()
    {
        _attackCoolTimer = _data.AttackCoolTime;
    }

    // 선딜이 끝나는 순간 AttackState에서 1회 호출되는 실제 공격 판정
    // 몬스터마다 공격 방식이 다르므로 추상화
    public abstract void PerformAttack();

    // AttackState가 단계마다 호출한다. 기본 구현은 Active에서 PerformAttack()을 1회 호출하는 즉발 공격이며,
    // 돌진처럼 여러 프레임에 걸친 공격은 필요한 훅을 override한다.

    // Start(선딜) 진입 시 1회
    public virtual void OnAttackStart()
    {
    }

    // Start(선딜) 동안 매 프레임. progress는 선딜 진행률 (0 → 1)
    public virtual void OnAttackWindUp(float progress)
    {
    }

    // Active(판정) 동안 매 프레임. true를 반환하면 End(후딜)로 넘어감
    public virtual bool UpdateAttackActive()
    {
        PerformAttack();
        return true;
    }

    // End(후딜) 진입 시 1회
    public virtual void OnAttackEnd()
    {
    }

    // 후딜이 끝난 AttackState와 TrackingState가 매 프레임 호출한다. true면 이동·회전 없이 제자리에서 다음 공격을 기다린다.
    // 기본 : 대상이 공격 사거리 안이고 쿨타임이 남아 있으면 대기. 쿨타임이 끝나거나 대상이 사거리를 벗어나면 추적한다
    // (기다리지 않으면 다가갈 곳이 없어도 NavMeshAgent가 대상을 따라 제자리에서 회전하므로)
    public virtual bool ShouldWaitForAttack()
    {
        if (IsAttackReady || _target == null) return false;

        Vector3 toTarget = _target.position - transform.position;
        toTarget.y = 0f;
        return toTarget.sqrMagnitude <= _data.AttackRange * _data.AttackRange;
    }

    // 공격 상태를 벗어날 때 1회. 피격·사망으로 공격이 중단돼도 호출되므로 정리 코드는 여기에 둔다
    public virtual void OnAttackExit()
    {
    }

    public virtual DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (_state == DeadState) return DamageResult.Miss;

        // TODO : 피격 부위(damageInfo.HitPoint)에 데미지 이펙트 (like 메이플) 생성

        // 체력바가 이번 피해량을 잔상으로 보여줄 수 있도록 피해 전 체력을 기억
        float previousHealth = _currentHealth;
        // 이번 어둠 공격으로 터진 빛 스택 수. 피해를 모두 처리한 뒤 빛 폭발을 일으킨다.
        int consumedLightStack = 0;

        // 플레이어로 부터 피격 당한 경우
        if (damageInfo.Attacker == PlayerManager.Instance.Player.gameObject)
        {
            // 빛 폭발 피해는 빛 속성이지만 빛 공격이 아니므로 스택을 쌓거나 소멸 타이머를 초기화하지 않는다.
            if (damageInfo.Type == DamageType.Light && !damageInfo.IsExplosion)
            {
                AddLightStack(damageInfo.LightStackAmount);
            }

            else if (damageInfo.Type == DamageType.Dark)
            {
                // 쌓인 스택이 있을 때만 터지는 연출
                if (_lightStack > 0)
                {
                    _feedback.PlayLightBurst(EffectPosition, _lightStack, _maxLightStack);
                }

                // 빛 폭발 순서: 어둠 공격 피해 → 스택 0 → 빛 폭발(아래 LightBurst.Explode)
                consumedLightStack = ConsumeLightStack();
            }

            _currentHealth -= Mathf.Max(damageInfo.Amount, 0);
        }

        if (_currentHealth <= 0)
        {
            Debug.Log("사망!");

            // 죽는 타격도 피격 부위에 VFX(설정한 몬스터는 피격음도)를 낸 뒤 사망 애니메이션(DeadState)으로 넘어간다
            _feedback.PlayKillingBlow(damageInfo);

            // HpBarManager가 없는 씬에서도 피격 처리는 계속되도록 null 체크
            if (HpBarManager.Instance != null)
            {
                HpBarManager.Instance.Release(this);
            }

            if (HasNamedHUD)
            {
                EliteMonsterHUDManager.Instance.Unregister(this);
            }

            if (_lightMark != null)
            {
                _lightMark.Hide();
            }

            SpawnExp();
            TryDropHealOrb();
            ChangeState(DeadState);

            // StageManager가 없는 씬(몬스터 단독 테스트 등)에서도 동작하도록 확인 후 호출
            if (StageManager.HasInstance)
            {
                StageManager.Instance.OnMonsterDied();
            }
        }
        else
        {
            Debug.Log("피격!");
            Debug.Log($"현재 체력 : {_currentHealth}");
            Debug.Log($"현재 빛 스택 : {_lightStack}");
            if (HasNamedHUD)
            {
                EliteMonsterHUDManager.Instance.OnHpChanged(this);
            }
            else if (HpBarManager.Instance != null)
            {
                HpBarManager.Instance.OnDamaged(this, previousHealth);
            }

            // 기절 중에는 피해만 받는다. 피격 모션과 피격 경직 없이 기절 애니메이션과 남은 기절 시간을 유지한다
            bool isStunned = _state == StunState;
            _feedback.PlayDamaged(damageInfo, playHitMotion: !isStunned);

            if (!HasSuperArmor && !isStunned)
            {
                ChangeState(DamagedState);
            }
        }

        // 어둠 공격으로 이미 죽었어도 폭발은 일어나 주변 적에게 피해를 준다. 이 몬스터가 받는 폭발 피해는
        // TakeDamage를 다시 거치며(IsExplosion), 그 피해로 죽으면 사망 처리도 그쪽에서 한다.
        bool isExploded = consumedLightStack > 0;
        if (isExploded)
        {
            LightBurst.Explode(this, transform.position, consumedLightStack, damageInfo.Attacker);
        }

        return new DamageResult(isHit: true, isExploded: isExploded, isKilled: _currentHealth <= 0);
    }

    private void SpawnExp()
    {
        // TODO : 경험치 알갱이 기획에 따라 여러개 생성
        if (_expPrefab == null) return;

        // 씬에 ObjectSpawnManager가 있으면 Exp 풀에서 꺼내고, 없으면 새로 생성한다
        Exp exp = ObjectSpawnManager.SpawnOrInstantiate(_expPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity, SpawnCategory.Exp);
        if (exp != null)
        {
            exp.SetAmount(_exp);
        }
    }

    // _healOrbDropChance 확률로 체력 회복 구슬을 떨어뜨린다. 경험치 구슬과 같은 Exp 풀을 쓴다
    private void TryDropHealOrb()
    {
        if (_healOrbPrefab == null || Random.value >= _healOrbDropChance) return;

        ObjectSpawnManager.SpawnOrInstantiate(_healOrbPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity, SpawnCategory.Exp);
    }

    public void AddLightStack(int amount)
    {
        _lightStack = Mathf.Clamp(_lightStack + amount, 0, _maxLightStack);
        RefreshLightMark();
        ResetTimer();

        if (amount > 0 && UIManager.Instance != null)
        {
            UIManager.Instance.OnMonsterLightStacked();
        }
    }

    public int ConsumeLightStack()
    {
        int consumed = _lightStack;

        // 보스 체력바의 마커가 감소 연출 대신 폭발 연출을 하도록 스택을 비우기 전에 먼저 알린다
        if (consumed > 0 && HasNamedHUD)
        {
            EliteMonsterHUDManager.Instance.OnLightBurst(this);
        }

        _lightStack = 0;
        RefreshLightMark();

        if (HpBarManager.Instance != null)
        {
            HpBarManager.Instance.OnLightStackChanged(this);
        }

        ResetTimer();

        return consumed;
    }

    public void ChangeMaxLightStack(int maxLightStack)
    {
        _maxLightStack = Mathf.Max(0, maxLightStack);
        _lightStack = Mathf.Min(_maxLightStack, _lightStack);
        RefreshLightMark();
    }

    public void MinusLightStack(int amount)
    {
        _lightStack = Mathf.Max(0, _lightStack - amount);
        RefreshLightMark();
    }

    // 빛 스택 값이 바뀐 모든 지점에서 호출해 표식 진하기를 갱신 (보스 체력바에 표시 중이면 마커도 갱신)
    private void RefreshLightMark()
    {
        if (_lightMark != null)
        {
            _lightMark.SetStack(_lightStack, _maxLightStack);
        }

        if (HasNamedHUD)
        {
            EliteMonsterHUDManager.Instance.OnLightStackChanged(this);
        }
    }

    private void DeclineLightStackByTimer()
    {
        if (_lightStack <= 0) return;

        _lightStackDeclineTimer += Time.deltaTime;

        if (_lightStackDeclineTimer >= _data.LightStackDeclineTime)
        {
            _lightStackDeclineIntervalTimer += Time.deltaTime;

            if (_lightStackDeclineIntervalTimer >= _data.LightStackDeclineInterval)
            {
                MinusLightStack(1);
                _lightStackDeclineIntervalTimer = 0f;

                if (HpBarManager.Instance != null)
                {
                    HpBarManager.Instance.OnLightStackChanged(this);
                }
            }
        }
    }

    private void ResetTimer()
    {
        _lightStackDeclineTimer = 0f;
        _lightStackDeclineIntervalTimer = 0f;
    }

    public void Stun(float duration)
    {
        if (_state == DeadState) return;

        StunState.SetDuration(duration);
        ChangeState(StunState);
    }

    [ContextMenu("Test/Stun")]
    public void TestStun()
    {
        Stun(2);
    }
}