using UnityEngine;

/// <summary>
/// 플레이어의 런타임 스탯(체력, 경험치, 이동속도, 공격력, 빛·어둠 마나)과 피격 처리를 맡는다.
/// 다른 플레이어 스크립트는 SO가 아니라 이 컴포넌트에서 값을 읽는다.
/// 회피 무적과 피격 후 무적 중에 들어온 피해는 무시한다.
/// </summary>
public class PlayerStatus : MonoBehaviour, IDamageable
{
    // 켜지면 FullBody 레이어가 Any State에서 Die 상태로 넘어가고, 다른 전신 동작으로는 넘어가지 않는다.
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

    [SerializeField] private PlayerBasicStatusSO _basicStatus;
    [Tooltip("영구 강화 데이터. 비어 있으면 영구 강화 없이 기본 스탯만 쓴다.")]
    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;
    [Tooltip("피격될 때 재생할 효과음 키(SoundLibrarySO). 무적으로 피해를 무시하면 재생하지 않는다.")]
    [SerializeField] private string _hitSfxKey = "PlayerGetHit";
    [Tooltip("피격되고 살아남았을 때 재생할 기합 효과음 키(SoundLibrarySO)")]
    [SerializeField] private string _hitVoiceSfxKey = "PlayerEk";
    [Tooltip("사망할 때 재생할 기합 효과음 키(SoundLibrarySO). 사망한 피격에서는 피격 기합 대신 재생한다.")]
    [SerializeField] private string _dieVoiceSfxKey = "PlayerDie";

    private PlayerDodge _dodge;
    private Animator _animator;
    // 기본 스탯에 영구 강화를 더한 값. 증강 배율은 이 값 위에 적용한다.
    private float _baseMaxHp;
    private float _baseMoveSpeed;
    private float _hitInvincibleEndTime;
    private float _skillInvincibleEndTime;
    private readonly System.Collections.Generic.Dictionary<object, float> _damageBonuses =
        new System.Collections.Generic.Dictionary<object, float>();
    private float _totalDamageBonus;
    // 잠깐 붙는 이동속도 증가율(증강 "그림자 가속"). 0.3이면 +30%
    private float _moveSpeedBuffRate;

    [SerializeField] private float _maxHp;
    [SerializeField] private float _currentHp;
    [SerializeField] private bool _isDead;
    [SerializeField] private float _moveSpeed;
    [SerializeField] private float _attackPower;
    [SerializeField] private float _maxExp;
    [SerializeField] private float _currentExp;
    [SerializeField] private int _level = 1;
    [SerializeField] private float _maxLightMana;
    [SerializeField] private float _currentLightMana;
    [SerializeField] private float _maxDarkMana;
    [SerializeField] private float _currentDarkMana;

    /// <summary>피해가 실제로 들어왔을 때(무적·사망으로 무시된 경우 제외) 받은 피해 정보와 함께 알린다.</summary>
    public event System.Action<DamageInfo> Damaged;

    /// <summary>체력이 0이 되어 죽은 순간 한 번 알린다. Damaged 다음에 호출된다.</summary>
    public event System.Action Died;

    public int Level => _level;
    public float MaxHp => _maxHp;
    public float CurrentHp => _currentHp;
    public float CurrentExp => _currentExp;
    /// <summary>
    /// 이동속도. 증강 "이동속도 증가"와 잠깐 붙는 이동속도 버프(SetMoveSpeedBuff)가 반영된 값이다.
    /// 버프는 증강 이동속도 위에 곱한다(합연산·곱연산은 기획 미정, 2026-11-23 기준).
    /// </summary>
    public float MoveSpeed => _moveSpeed * (1f + _moveSpeedBuffRate);

    /// <summary>잠깐 붙는 이동속도 증가율을 정한다. rate는 0.3이면 +30%, 0이면 버프가 사라진다.</summary>
    public void SetMoveSpeedBuff(float rate)
    {
        _moveSpeedBuffRate = Mathf.Max(0f, rate);
    }
    /// <summary>기본 스탯 데이터. 스킬별 마나 소모·충전량도 여기서 읽는다.</summary>
    public PlayerBasicStatusSO BasicStatus => _basicStatus;
    /// <summary>플레이어가 고른 증강. 프리팹에 없으면 Awake에서 붙인다.</summary>
    public PlayerAugmentation Augmentation { get; private set; }
    /// <summary>공격력. 주는 피해 증가 보너스(SetDamageBonus)가 반영된 값이다.</summary>
    public float AttackPower => _attackPower * (1f + _totalDamageBonus);

    /// <summary>피격 후 무적이나 회피 무적 중인지</summary>
    public bool IsInvincible => Time.time < _hitInvincibleEndTime || Time.time < _skillInvincibleEndTime || _dodge.IsInvincible;

    /// <summary>
    /// GrantInvincibility로 받은 무적(돌진·그림자 난무·그림자 은신·낙하 리스폰 등)이 남아 있으면 true.
    /// 회피 무적과 피격 후 무적은 포함하지 않는다.
    /// </summary>
    public bool IsSkillInvincible => Time.time < _skillInvincibleEndTime;

    /// <summary>스킬 사용 중 무적. 이미 더 긴 무적이 남아 있으면 그대로 둔다.</summary>
    public void GrantInvincibility(float duration)
    {
        _skillInvincibleEndTime = Mathf.Max(_skillInvincibleEndTime, Time.time + duration);
    }

    /// <summary>
    /// 주는 피해 증가 보너스를 출처별로 정한다. rate는 0.3이면 +30%이며, 0으로 정하면 그 출처의 보너스가 사라진다.
    /// 출처가 다르면 보너스는 더해진다.
    /// </summary>
    public void SetDamageBonus(object source, float rate)
    {
        if (rate <= 0f)
        {
            _damageBonuses.Remove(source);
        }
        else
        {
            _damageBonuses[source] = rate;
        }

        _totalDamageBonus = 0f;
        foreach (float bonus in _damageBonuses.Values)
        {
            _totalDamageBonus += bonus;
        }
    }

    /// <summary>
    /// 증강 보너스를 반영한다. maxHpBonus는 기본 최대 체력에 더할 값, moveSpeedRate는 이동속도 증가율(0.12 = +12%).
    /// 최대 체력이 늘어도 현재 체력은 그대로이고, 줄어들면 새 최대 체력을 넘지 않게 맞춘다.
    /// </summary>
    public void SetAugmentBonus(float maxHpBonus, float moveSpeedRate)
    {
        _maxHp = _baseMaxHp + Mathf.Max(0f, maxHpBonus);
        _currentHp = Mathf.Min(_currentHp, _maxHp);
        _moveSpeed = _baseMoveSpeed * (1f + Mathf.Max(0f, moveSpeedRate));

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnHpChanged(_currentHp, _maxHp);
        }
    }

    private void Awake()
    {
        _dodge = GetComponent<PlayerDodge>();
        _animator = GetComponent<Animator>();

        Augmentation = GetComponent<PlayerAugmentation>();
        if (Augmentation == null)
        {
            Augmentation = gameObject.AddComponent<PlayerAugmentation>();
        }

        // 영구 강화(6번 문서): 최대 체력 100 + 10 × 단계, 이동속도 7.5 + 0.3 × 단계, 공격력 10 + 단계
        _baseMaxHp = _basicStatus.MaxHp + GetMetaBonus(MetaUpgradeType.MaxHp);
        _baseMoveSpeed = _basicStatus.MoveSpeed + GetMetaBonus(MetaUpgradeType.MoveSpeed);

        _maxHp = _baseMaxHp;
        _currentHp = _maxHp;
        _moveSpeed = _baseMoveSpeed;
        _attackPower = _basicStatus.AttackPower + GetMetaBonus(MetaUpgradeType.AttackPower);
        _level = 1;
        _maxExp = _basicStatus.GetNeedExp(_level);
        _currentExp = 0f;

        // 런 시작과 씬 이동(보스 스테이지 진입 포함) 때 마나를 가득 채운다. PlayerRunSnapshot은 마나를 담지 않는다. UI 알림은 다른 컴포넌트가 준비된 Start에서 보낸다.
        _maxLightMana = _basicStatus.MaxLightMana;
        _maxDarkMana = _basicStatus.MaxDarkMana;
        _currentLightMana = _maxLightMana;
        _currentDarkMana = _maxDarkMana;
    }

    // Awake에서 정한 처음 값을 UI에 알린다. 런 상태 복원(PlayerManager.Start)보다 늦게 불려도 그때의 현재 값을 보내므로 문제없다.
    private void Start()
    {
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnHpChanged(_currentHp, _maxHp);
            PlayerManager.Instance.OnExpChanged(_currentExp, _maxExp);
            PlayerManager.Instance.OnLevelChanged(_level);
        }

        NotifyManaChanged(PlayerMode.Light);
        NotifyManaChanged(PlayerMode.Dark);
    }

    // 빛·어둠 마나는 현재 모드와 관계없이 항상 함께 찬다. 증강 선택으로 시간이 멈추면 deltaTime이 0이라 차지 않는다.
    private void Update()
    {
        if (_isDead) return;

        float regen = _basicStatus.ManaRegenPerSecond * Time.deltaTime;
        if (regen <= 0f) return;

        AddMana(PlayerMode.Light, regen);
        AddMana(PlayerMode.Dark, regen);
    }

    /// <summary>mode 마나의 현재 값</summary>
    public float GetMana(PlayerMode mode)
    {
        return mode == PlayerMode.Light ? _currentLightMana : _currentDarkMana;
    }

    /// <summary>mode 마나의 최대치</summary>
    public float GetMaxMana(PlayerMode mode)
    {
        return mode == PlayerMode.Light ? _maxLightMana : _maxDarkMana;
    }

    /// <summary>mode 마나가 amount 이상 있는지. 광선 시작(10)·돌진(15)처럼 쓰기 전에 확인할 때 쓴다.</summary>
    public bool HasMana(PlayerMode mode, float amount)
    {
        return GetMana(mode) >= amount;
    }

    /// <summary>
    /// mode 마나가 amount 이상 있으면 그만큼 쓰고 true, 모자라면 쓰지 않고 false.
    /// 돌진·삼격봉인 기본공격처럼 한 번에 정해진 양을 쓰는 행동에 쓴다.
    /// </summary>
    public bool TryConsumeMana(PlayerMode mode, float amount)
    {
        if (_isDead || !HasMana(mode, amount)) return false;

        SetMana(mode, GetMana(mode) - amount);
        return true;
    }

    /// <summary>
    /// mode 마나를 amount만큼 쓰되 0 아래로는 내려가지 않는다. 쓴 뒤 남은 마나를 돌려준다.
    /// 광선처럼 매 프레임 조금씩 쓰다가 0이 되면 멈추는 행동에 쓴다.
    /// </summary>
    public float ConsumeMana(PlayerMode mode, float amount)
    {
        if (amount > 0f)
        {
            SetMana(mode, GetMana(mode) - amount);
        }

        return GetMana(mode);
    }

    /// <summary>mode 마나를 amount만큼 채운다. 최대를 넘는 양은 버린다.</summary>
    public void AddMana(PlayerMode mode, float amount)
    {
        if (_isDead || amount <= 0f) return;

        SetMana(mode, GetMana(mode) + amount);
    }

    /// <summary>빛·어둠 마나를 모두 가득 채운다. 웨이브가 시작될 때 부른다.</summary>
    public void RefillMana()
    {
        if (_isDead) return;

        SetMana(PlayerMode.Light, _maxLightMana);
        SetMana(PlayerMode.Dark, _maxDarkMana);
    }

    // 값이 실제로 바뀌었을 때만 UI에 알린다. 가득 찬 상태에서 자동 회복이 매 프레임 알림을 보내지 않게 한다.
    private void SetMana(PlayerMode mode, float value)
    {
        float clamped = Mathf.Clamp(value, 0f, GetMaxMana(mode));
        if (Mathf.Approximately(clamped, GetMana(mode))) return;

        if (mode == PlayerMode.Light)
        {
            _currentLightMana = clamped;
        }
        else
        {
            _currentDarkMana = clamped;
        }

        NotifyManaChanged(mode);
    }

    private void NotifyManaChanged(PlayerMode mode)
    {
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnManaChanged(mode, GetMana(mode), GetMaxMana(mode));
        }
    }

    /// <summary>
    /// 씬을 넘어온 뒤 레벨·경험치·현재 체력을 되돌린다(PlayerRunSnapshot).
    /// 최대 체력은 증강이 정하므로 증강을 먼저 복원한 뒤 부른다. 레벨업 알림은 보내지 않는다.
    /// </summary>
    public void RestoreProgress(int level, float currentExp, float currentHp)
    {
        _level = Mathf.Max(1, level);
        _maxExp = _basicStatus.GetNeedExp(_level);
        _currentExp = Mathf.Clamp(currentExp, 0f, _maxExp);
        _currentHp = Mathf.Clamp(currentHp, 0f, _maxHp);

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnHpChanged(_currentHp, _maxHp);
            PlayerManager.Instance.OnExpChanged(_currentExp, _maxExp);
            PlayerManager.Instance.OnLevelChanged(_level);
        }
    }

    private float GetMetaBonus(MetaUpgradeType type)
    {
        return _metaUpgrade != null ? _metaUpgrade.GetBonus(type) : 0f;
    }

    /// <summary>피해를 받는다. 이미 죽었거나 무적 중이면 무시하고 DamageResult.Miss를 돌려준다.</summary>
    public DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (_isDead)
        {
            return DamageResult.Miss;
        }

        if (IsInvincible)
        {
            Debug.Log("회피!");
            return DamageResult.Miss;
        }

        _currentHp = Mathf.Max(_currentHp - damageInfo.Amount, 0f);
        _hitInvincibleEndTime = Time.time + _basicStatus.HitInvincibleTime;
        PlayerManager.Instance.OnHpChanged(_currentHp, _maxHp);
        Damaged?.Invoke(damageInfo);
        if (!string.IsNullOrEmpty(_hitSfxKey))
        {
            SoundManager.PlaySfx(_hitSfxKey);
        }

        PlayerVoice.Play(_currentHp <= 0f ? _dieVoiceSfxKey : _hitVoiceSfxKey);

        if (_currentHp <= 0f)
        {
            _isDead = true;
            if (_animator != null)
            {
                _animator.SetBool(IsDeadHash, true);
            }

            Died?.Invoke();
            PlayerManager.Instance.OnDied();
        }

        return new DamageResult(isHit: true, isKilled: _isDead);
    }

    /// <summary>체력을 회복한다. 최대 체력을 넘지 않는다.</summary>
    public void Heal(float amount)
    {
        if (_isDead)
        {
            return;
        }

        _currentHp = Mathf.Min(_currentHp + amount, _maxHp);
        PlayerManager.Instance.OnHpChanged(_currentHp, _maxHp);
    }

    /// <summary>
    /// 경험치를 얻는다. 필요 경험치를 채우면 레벨이 오르고 남은 경험치는 다음 레벨로 이월한다.
    /// 한 번에 여러 레벨이 오를 수 있으며, 레벨이 오를 때마다 PlayerManager.OnLevelUp을 부른다. 최고 레벨 제한은 없다.
    /// </summary>
    public void AddExp(float amount)
    {
        if (_isDead || amount <= 0f)
        {
            return;
        }

        _currentExp += amount;

        int levelUps = 0;
        while (_currentExp >= _maxExp)
        {
            _currentExp -= _maxExp;
            _level++;
            _maxExp = _basicStatus.GetNeedExp(_level);
            levelUps++;
        }

        PlayerManager.Instance.OnExpChanged(_currentExp, _maxExp);

        for (int i = 0; i < levelUps; i++)
        {
            PlayerManager.Instance.OnLevelUp(_level - levelUps + 1 + i);
        }
    }
}