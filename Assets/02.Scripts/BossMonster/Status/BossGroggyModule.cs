using System;
using UnityEngine;

/// <summary>
/// 보스의 그로기 게이지와 그로기 상태를 관리한다.
/// 피격 시 게이지 증가는 BossStatus.TakeDamage가 AddGroggyGauge()를 호출해 수행하고,
/// 페이즈별 수치(기준값, 속성 배율, 유지 시간, 피해 배율)는 BossStatus가 ApplySettings()로 넣어준다.
/// 그로기 시작·종료는 BossGroggyState가 BeginGroggy() / EndGroggy()로 호출한다.
/// 페이즈 전환 포효 중에는 BossPhaseControlModule이 SetLocked()로 게이지 증가를 막는다.
/// 그로기가 풀린 뒤 보스 속성을 바꾸는 일은 속성을 가진 BossStatus가 OnGroggyEnded를 받아 처리한다.
/// </summary>
public class BossGroggyModule : MonoBehaviour
{
    [Header("Runtime Status")]
    [SerializeField] private float _maxGroggyGauge;
    [SerializeField] private float _currentGroggyGauge;
    [SerializeField] private bool _isGroggy;
    [Tooltip("잠겨 있으면 게이지가 쌓이지 않는다. 페이즈 전환 포효 중에 BossPhaseControlModule이 잠근다")]
    [SerializeField] private bool _isLocked;

    private BossBasicStatusSO _settings;    // 현재 페이즈의 데이터. BossStatus가 ApplySettings()로 넣어준다

    /// <summary>
    /// 그로기 게이지가 기준값에 도달했을 때 호출되는 이벤트. BossController가 그로기 State로 전환하는 데 쓴다.
    /// </summary>
    public event Action OnGroggyGaugeFull;

    /// <summary>
    /// 그로기 상태가 시작될 때 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(VFX 컨트롤러 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action OnGroggyStarted;

    /// <summary>
    /// 그로기 상태가 끝날 때(사망으로 끊긴 경우 포함) 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(VFX 컨트롤러 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action OnGroggyEnded;

    #region Properties

    public float MaxGroggyGauge => _maxGroggyGauge;
    public float CurrentGroggyGauge => _currentGroggyGauge;
    public bool IsGroggyGaugeFull => _currentGroggyGauge >= _maxGroggyGauge;
    public bool IsGroggy => _isGroggy;
    public bool IsLocked => _isLocked;
    public float GroggyDuration => _settings.GroggyDuration;

    /// <summary>
    /// 지금 받는 피해에 곱할 배율. 그로기 중이면 페이즈 데이터의 그로기 피해 배율, 아니면 1
    /// </summary>
    public float DamageMultiplier => _isGroggy ? _settings.GroggyDamageMultiplier : 1f;

    #endregion

    /// <summary>
    /// 그로기 상태와 게이지를 처음 상태로 되돌린다. BossStatus가 초기화 때 호출한다. 이벤트는 호출하지 않는다.
    /// </summary>
    public void ResetState()
    {
        _currentGroggyGauge = 0f;
        _isGroggy = false;
    }

    /// <summary>
    /// 페이즈 데이터의 그로기 수치를 적용한다. BossStatus가 초기화와 페이즈 전환 때 호출한다.
    /// 기준값이 바뀌었을 수 있으므로 남은 게이지를 기준값에 맞춰 다시 알린다 (전환 초기화를 끈 경우 게이지가 남아 있다).
    /// </summary>
    public void ApplySettings(BossBasicStatusSO data)
    {
        _settings = data;
        _maxGroggyGauge = data.MaxGroggyGauge;

        SetGroggyGauge(Mathf.Min(_currentGroggyGauge, _maxGroggyGauge));
    }

    /// <summary>
    /// 그로기 게이지를 0으로 비운다. 그로기 상태는 바꾸지 않는다. BossPhaseControlModule이 페이즈 전환 초기화에 쓴다.
    /// </summary>
    public void ResetGroggyGauge()
    {
        SetGroggyGauge(0f);
    }

    /// <summary>
    /// 게이지 증가를 잠그거나 푼다. 잠긴 동안 들어온 피해는 게이지에 반영되지 않는다.
    /// BossPhaseControlModule이 페이즈 전환 포효 동안 잠근다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;
    }

    /// <summary>
    /// 그로기 상태를 시작한다. BossGroggyState가 진입할 때 호출한다.
    /// </summary>
    public void BeginGroggy()
    {
        if (_isGroggy) return;

        _isGroggy = true;
        OnGroggyStarted?.Invoke();
    }

    /// <summary>
    /// 그로기 상태를 끝내고 게이지를 비운다. BossGroggyState가 빠져나갈 때 호출한다.
    /// </summary>
    public void EndGroggy()
    {
        if (!_isGroggy) return;

        _isGroggy = false;
        SetGroggyGauge(0f);
        OnGroggyEnded?.Invoke();
    }

    /// <summary>
    /// 공격 속성에 따른 그로기 게이지 증가 배율. 보스 속성과 반대면 반대 속성 배율, 같으면 같은 속성 배율, 무속성이면 0
    /// </summary>
    public float GetGroggyGaugeMultiplier(DamageType attackType, DamageType bossAttribute)
    {
        if (attackType == DamageType.None) return 0f;

        return attackType == bossAttribute
            ? _settings.SameAttributeGroggyMultiplier
            : _settings.OppositeAttributeGroggyMultiplier;
    }

    /// <summary>
    /// 피해량 x 속성 배율만큼 게이지를 채운다. 그로기 중이거나 잠겨 있으면(페이즈 전환 포효 중) 쌓이지 않는다. BossStatus.TakeDamage가 호출한다.
    /// </summary>
    /// <param name="damageInfo">받은 피해. 게이지는 빛 폭발 배율과 무관하게 원래 피해량(Amount) 기준으로 쌓는다</param>
    /// <param name="bossAttribute">현재 보스 속성</param>
    public void AddGroggyGauge(DamageInfo damageInfo, DamageType bossAttribute)
    {
        if (_isGroggy || _isLocked) return;
        if (_maxGroggyGauge <= 0f) return;

        float gain = damageInfo.Amount * GetGroggyGaugeMultiplier(damageInfo.Type, bossAttribute);
        if (gain <= 0f) return;

        SetGroggyGauge(Mathf.Min(_currentGroggyGauge + gain, _maxGroggyGauge));

        if (IsGroggyGaugeFull)
        {
            OnGroggyGaugeFull?.Invoke();
        }
    }

    private void SetGroggyGauge(float value)
    {
        _currentGroggyGauge = value;

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnGroggyGaugeChanged(_currentGroggyGauge, _maxGroggyGauge);
        }
    }
}
