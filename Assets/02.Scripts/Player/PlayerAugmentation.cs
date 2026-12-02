using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어가 고른 증강과 중첩 수를 들고, 증강 수치를 각 공격·스탯에 전달한다.
/// 상시 수치는 공격·스탯 쪽이 GetValue로 쓸 때마다 읽고, 스킬이 이미 증강용 설정 메서드를 가진 경우(빛의 창, 그림자 난무 등)는 증강을 고를 때 밀어 넣는다.
/// 모드 전환 증강(여명·황혼)은 여기서 모드 전환 이벤트를 받아 처리한다.
/// 프리팹에 없으면 PlayerStatus가 Awake에서 붙인다.
/// </summary>
public class PlayerAugmentation : MonoBehaviour
{
    private readonly Dictionary<AugmentationDataSO, int> _stacks = new Dictionary<AugmentationDataSO, int>();
    // 증강 수치 종류별 합계. 증강을 고를 때마다 다시 계산한다.
    private readonly Dictionary<AugmentationStatType, float> _values = new Dictionary<AugmentationStatType, float>();

    private PlayerStatus _status;
    private PlayerModeController _mode;
    private LightOrbitalBeam _orbitalBeam;
    private DarkUltimateAttack _darkUltimateAttack;
    private LightBasicAttack _lightBasicAttack;
    private DuskSwords _duskSwords;

    private float _nextDawnTime;
    private float _nextDuskTime;

    /// <summary>증강을 고르고 효과까지 적용한 직후 호출된다.</summary>
    public event Action<AugmentationDataSO, int> Acquired;

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();
        _mode = GetComponent<PlayerModeController>();
        _orbitalBeam = GetComponent<LightOrbitalBeam>();
        _darkUltimateAttack = GetComponent<DarkUltimateAttack>();
        _lightBasicAttack = GetComponent<LightBasicAttack>();
        _duskSwords = GetComponent<DuskSwords>();
    }

    private void OnEnable()
    {
        if (_mode != null)
        {
            _mode.ModeChanged += OnModeChanged;
        }
    }

    private void OnDisable()
    {
        if (_mode != null)
        {
            _mode.ModeChanged -= OnModeChanged;
        }
    }

    /// <summary>증강을 하나 고른다. 최대 중첩에 이미 도달했으면 적용하지 않고 false를 돌려준다.</summary>
    public bool Acquire(AugmentationDataSO augmentation)
    {
        if (augmentation == null)
        {
            Debug.LogError($"[{nameof(PlayerAugmentation)}] 적용할 증강 데이터가 null입니다.", this);
            return false;
        }

        _stacks.TryGetValue(augmentation, out int stack);
        if (stack >= augmentation.MaxStack)
        {
            Debug.LogWarning($"[{nameof(PlayerAugmentation)}] {augmentation.NameText}은 이미 최대 중첩({augmentation.MaxStack})입니다.", this);
            return false;
        }

        stack++;
        _stacks[augmentation] = stack;

        RecalculateValues();
        ApplyAll();

        // 획득 즉시 효과는 고를 때 한 번만 실행한다. 최대 체력이 먼저 늘어난 뒤 회복해야 하므로 ApplyAll 다음에 둔다.
        if (augmentation.HasEffectKind(AugmentationEffectKind.OnAcquire)
            && augmentation.TryGetValue(AugmentationStatType.InstantHeal, stack, out float heal))
        {
            _status.Heal(heal);
        }

        Acquired?.Invoke(augmentation, stack);
        return true;
    }

    /// <summary>보유한 증강과 중첩 수. 씬을 넘어갈 때 PlayerRunSnapshot에 담는다.</summary>
    public IReadOnlyDictionary<AugmentationDataSO, int> Stacks => _stacks;

    /// <summary>
    /// 씬을 넘어온 뒤 보유 증강을 그대로 되돌린다(PlayerRunSnapshot).
    /// 고를 때 한 번만 일어나는 효과(즉시 회복)와 Acquired 알림은 다시 실행하지 않는다.
    /// </summary>
    public void Restore(IEnumerable<KeyValuePair<AugmentationDataSO, int>> stacks)
    {
        _stacks.Clear();
        foreach (KeyValuePair<AugmentationDataSO, int> pair in stacks)
        {
            if (pair.Key == null || pair.Value <= 0)
            {
                continue;
            }

            _stacks[pair.Key] = Mathf.Min(pair.Value, pair.Key.MaxStack);
        }

        RecalculateValues();
        ApplyAll();
    }

    /// <summary>보유한 증강을 모두 지운다. 런이 끝날 때 부른다.</summary>
    public void Clear()
    {
        _stacks.Clear();
        _values.Clear();
        _nextDawnTime = 0f;
        _nextDuskTime = 0f;
        if (_duskSwords != null)
        {
            _duskSwords.Stop();
        }

        ApplyAll();
    }

    /// <summary>그 증강을 고른 횟수. 없으면 0</summary>
    public int GetStack(AugmentationId id)
    {
        foreach (KeyValuePair<AugmentationDataSO, int> pair in _stacks)
        {
            if (pair.Key.Id == id)
            {
                return pair.Value;
            }
        }

        return 0;
    }

    public bool Has(AugmentationId id) => GetStack(id) > 0;

    /// <summary>보유한 모든 증강의 해당 수치 합계(중첩 반영). 해당 수치를 가진 증강이 없으면 0</summary>
    public float GetValue(AugmentationStatType statType)
    {
        return _values.TryGetValue(statType, out float value) ? value : 0f;
    }

    private void RecalculateValues()
    {
        _values.Clear();
        foreach (KeyValuePair<AugmentationDataSO, int> pair in _stacks)
        {
            AugmentationStat[] stats = pair.Key.Stats;
            if (stats == null)
            {
                continue;
            }

            foreach (AugmentationStat stat in stats)
            {
                _values.TryGetValue(stat.Type, out float sum);
                _values[stat.Type] = sum + stat.GetValue(pair.Value);
            }
        }
    }

    // 증강용 설정 메서드가 있는 모듈에 현재 수치를 밀어 넣는다.
    private void ApplyAll()
    {
        _status.SetAugmentBonus(GetValue(AugmentationStatType.MaxHealthBonus),
            GetValue(AugmentationStatType.MoveSpeedRate));

        if (_orbitalBeam != null)
        {
            _orbitalBeam.SetLightStacksPerHit(
                Mathf.RoundToInt(GetValue(AugmentationStatType.OrbitalLightStacksPerHit)));
        }

        // 심연의 검 피해·범위 증가는 어둠 기술(검 베기·관통 돌진·그림자 난무)에 적용된다.
        if (_darkUltimateAttack != null)
        {
            _darkUltimateAttack.SetAugment(GetValue(AugmentationStatType.SwordDamageRate),
                GetValue(AugmentationStatType.SwordRangeRate),
                GetValue(AugmentationStatType.FrenzyEndInvincibilityDuration),
                GetValue(AugmentationStatType.FrenzyCooldownReductionPerKill));
        }
    }

    private void OnModeChanged(PlayerMode mode)
    {
        if (mode == PlayerMode.Light)
        {
            TryFireDawn();
        }
        else
        {
            TryStartDusk();
        }
    }

    // 황혼: 빛 → 어둠 전환 시 어둠의 검을 플레이어 주위에 띄운다. 재발동 대기는 검을 띄운 순간부터 센다.
    // 씬을 넘어올 때(RestoreMode)는 증강을 복원하기 전에 모드를 되돌리므로 여기서 발동하지 않는다.
    private void TryStartDusk()
    {
        int swordCount = Mathf.RoundToInt(GetValue(AugmentationStatType.DuskSwordCount));
        if (swordCount <= 0 || _duskSwords == null || Time.time < _nextDuskTime)
        {
            return;
        }

        _duskSwords.Activate(swordCount, GetValue(AugmentationStatType.DuskDuration),
            GetValue(AugmentationStatType.DuskSwordDamageMultiplier));
        _nextDuskTime = Time.time + GetValue(AugmentationStatType.DuskCooldown);
    }

    // 여명: 어둠 → 빛 전환 시 광탄을 쏜다. 재발동 대기 중이면 쏘지 않는다.
    // 주변에 적이 없어 쏘지 못하면 재발동 대기를 시작하지 않는다.
    // 씬을 넘어올 때(RestoreMode)는 증강을 복원하기 전에 모드를 되돌리므로 여기서 발동하지 않는다.
    private void TryFireDawn()
    {
        int missileCount = Mathf.RoundToInt(GetValue(AugmentationStatType.DawnMissileCount));
        if (missileCount <= 0 || _lightBasicAttack == null || Time.time < _nextDawnTime)
        {
            return;
        }

        if (_lightBasicAttack.FireDawn(missileCount))
        {
            _nextDawnTime = Time.time + GetValue(AugmentationStatType.DawnCooldown);
        }
    }
}
