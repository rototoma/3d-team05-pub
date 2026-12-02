using System;
using UnityEngine;

/// <summary>
/// 보스의 페이즈 전환을 관리한다. 현재 페이즈 인덱스와 전환 조건(체력 비율)을 가지고, 페이즈별 Status 값 적용은 BossStatus에 맡긴다.
/// 체력이 전환 비율 아래로 내려가면 전환을 예약하고, 하던 패턴·그로기가 끝난 뒤 Idle·Chase가 예약을 보고 BossPhaseTransitionState로 넘어간다.
/// 초기화는 BossController가 BossStatus 초기화 직후 Initialize()를 호출해 수행한다.
/// </summary>
public class BossPhaseControlModule : MonoBehaviour
{
    // 수치는 미확정값
    [Header("Phase Transition")]
    [Tooltip("페이즈 전환 체력 비율. i번 원소 = (i+1)페이즈 → (i+2)페이즈 전환 비율.\n체력이 최대 체력 x 이 값 미만이 되면 전환을 예약한다.\n원소 수는 BossStatus의 Phase Statuses 수 - 1이어야 한다")]
    [SerializeField, Range(0f, 1f)] private float[] _nextPhaseHpRatios = { 0.5f };

    [Header("Runtime Status")]
    [Tooltip("현재 페이즈 인덱스 (0 = 1페이즈)")]
    [SerializeField] private int _currentPhaseIndex;
    [Tooltip("다음 페이즈로 넘어갈 조건을 만족해, 하던 행동이 끝나기를 기다리는 중인지")]
    [SerializeField] private bool _isPhaseTransitionPending;
    [Tooltip("페이즈 전환 포효(BossPhaseTransitionState)가 진행 중인지")]
    [SerializeField] private bool _isInPhaseTransition;

    private BossStatus _status;     // BossController가 Initialize()로 주입

    /// <summary>
    /// 페이즈가 바뀌었을 때 바뀐 페이즈 번호(1부터)와 함께 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(페이즈별 외형·VFX 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action<int> OnPhaseChanged;

    /// <summary>
    /// 페이즈 전환 포효가 시작될 때 호출된다. 페이즈 전환 연출(VFX 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action OnPhaseTransitionStarted;

    /// <summary>
    /// 페이즈 전환 포효가 끝날 때 호출된다. 정상 종료와 사망으로 끊긴 경우 모두 호출된다.
    /// 정상 종료일 때는 OnPhaseChanged 다음에 호출된다.
    /// </summary>
    public event Action OnPhaseTransitionEnded;

    #region Properties

    /// <summary>
    /// 현재 페이즈 번호 (1부터)
    /// </summary>
    public int CurrentPhase => _currentPhaseIndex + 1;
    public bool IsPhaseTransitionPending => _isPhaseTransitionPending;
    public bool IsInPhaseTransition => _isInPhaseTransition;

    /// <summary>
    /// 넘어갈 다음 페이즈가 있는지
    /// </summary>
    public bool HasNextPhase => _currentPhaseIndex < _nextPhaseHpRatios.Length;

    /// <summary>
    /// 다음 페이즈로 넘어간 뒤의 속성. 다음 페이즈가 없으면 현재 속성
    /// </summary>
    public DamageType NextPhaseAttribute => HasNextPhase ? _status.GetAttributeForPhase(_currentPhaseIndex + 1) : _status.CurrentAttribute;

    #endregion

    /// <summary>
    /// 전환 조건을 검증하고 BossStatus의 체력 변화를 구독한다. BossController가 BossStatus 초기화 직후 호출한다.
    /// </summary>
    /// <returns>BossStatus가 없거나 전환 비율 수가 페이즈 수와 맞지 않으면 false</returns>
    public bool Initialize(BossStatus status)
    {
        _status = status;

        if (!ValidateNextPhaseHpRatios())
        {
            _status = null;
            enabled = false;
            return false;
        }

        _currentPhaseIndex = 0;
        _isPhaseTransitionPending = false;
        _isInPhaseTransition = false;
        _status.LightStack.SetLocked(false);
        _status.Groggy.SetLocked(false);

        _status.OnHpChanged += HandleHpChanged;
        return true;
    }

    private bool ValidateNextPhaseHpRatios()
    {
        if (_status == null)
        {
            Debug.LogError($"[{nameof(BossPhaseControlModule)}] BossStatus가 할당되지 않았습니다.", this);
            return false;
        }

        if (_nextPhaseHpRatios == null)
        {
            _nextPhaseHpRatios = Array.Empty<float>();
        }

        int expectedLength = _status.PhaseCount - 1;
        if (_nextPhaseHpRatios.Length != expectedLength)
        {
            Debug.LogError($"[{nameof(BossPhaseControlModule)}] Next Phase Hp Ratios 원소 수({_nextPhaseHpRatios.Length})가 페이즈 수({_status.PhaseCount}) - 1과 다릅니다.", this);
            return false;
        }

        for (int i = 0; i < _nextPhaseHpRatios.Length; i++)
        {
            if (_nextPhaseHpRatios[i] <= 0f)
            {
                Debug.LogWarning($"[{nameof(BossPhaseControlModule)}] Next Phase Hp Ratios의 {i}번 원소가 0 이하입니다. {i + 1}페이즈에서 {i + 2}페이즈로 전환하지 않습니다.", this);
            }
        }

        return true;
    }

    private void OnDestroy()
    {
        if (_status != null)
        {
            _status.OnHpChanged -= HandleHpChanged;
        }
    }

    // 체력이 현재 페이즈의 전환 비율 아래로 내려가면 전환을 예약한다.
    // 바로 전환하지 않고, 하던 패턴·그로기가 끝난 뒤 Idle·Chase가 예약을 보고 전환 State로 넘어간다.
    private void HandleHpChanged(float currentHp, float maxHp)
    {
        if (currentHp <= 0f) return;    // 사망 타격은 전환보다 사망이 우선한다
        if (_isPhaseTransitionPending || !HasNextPhase) return;
        if (currentHp >= maxHp * _nextPhaseHpRatios[_currentPhaseIndex]) return;

        _isPhaseTransitionPending = true;
    }

    /// <summary>
    /// 페이즈 전환 포효가 시작됐음을 알린다. BossPhaseTransitionState가 진입할 때 호출한다.
    /// 포효가 끝날 때까지 빛 스택이 쌓이거나 터지지 않고, 그로기 게이지도 쌓이지 않도록 잠근다.
    /// </summary>
    public void BeginPhaseTransition()
    {
        if (_isInPhaseTransition) return;

        _isInPhaseTransition = true;
        _status.LightStack.SetLocked(true);
        _status.Groggy.SetLocked(true);
        OnPhaseTransitionStarted?.Invoke();
    }

    /// <summary>
    /// 페이즈 전환 포효가 끝났음을 알린다. BossPhaseTransitionState가 빠져나갈 때 호출한다 (사망으로 끊긴 경우 포함).
    /// </summary>
    public void EndPhaseTransition()
    {
        if (!_isInPhaseTransition) return;

        _isInPhaseTransition = false;
        _status.LightStack.SetLocked(false);
        _status.Groggy.SetLocked(false);
        OnPhaseTransitionEnded?.Invoke();
    }

    /// <summary>
    /// 포효 도중 속성만 먼저 다음 페이즈 속성으로 바꾼다. 포효 클립의 OnPhaseShift 이벤트(BossAnimationEventRelay)가 호출한다.
    /// 나머지 Status 값은 포효가 끝날 때 EnterNextPhase에서 바뀐다. 이 이벤트가 없으면 속성도 그때 함께 바뀐다.
    /// </summary>
    public void ApplyNextPhaseAttribute()
    {
        if (!_isInPhaseTransition || !HasNextPhase) return;

        _status.SetAttribute(NextPhaseAttribute);
    }

    /// <summary>
    /// 다음 페이즈로 넘어가 BossStatus의 값을 다음 페이즈 데이터로 바꾼다. BossPhaseTransitionState가 포효를 마칠 때 호출한다.
    /// </summary>
    public void EnterNextPhase()
    {
        _isPhaseTransitionPending = false;
        if (!HasNextPhase) return;

        _currentPhaseIndex++;
        _status.ApplyPhase(_currentPhaseIndex);

        OnPhaseChanged?.Invoke(CurrentPhase);

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnPhaseChanged(CurrentPhase);
        }
    }

    /// <summary>
    /// 페이즈 전환 시 그로기 게이지와 빛 스택을 초기화한다. BossPhaseTransitionState가 호출한다.
    /// 그 호출을 주석 처리하면 게이지와 빛 스택이 다음 페이즈로 이어진다.
    /// </summary>
    public void ResetPhaseTransitionProgress()
    {
        _status.Groggy.ResetGroggyGauge();
        _status.LightStack.ResetStack();
    }
}
