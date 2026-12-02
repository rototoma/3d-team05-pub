using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 보스 패턴 목록, 공용 패턴 대기 시간, 상황 기반 가중치 무작위 선택(예약)을 담당한다.
/// 예약: 쿨타임·최소 거리·고유 조건으로 후보를 거르고(BossPatternBase.GetBlockReason, forPlanning),
/// 남은 후보를 기본 가중치 × Modifier 배율(BossPatternSO.EvaluateWeight)로 가중치 무작위 선택해 PlannedPattern으로 둔다.
/// 보스는 예약 패턴의 Max Range 안에 들어올 때까지 추적하고, 대기 시간이 끝나 있으면 바로 시전한다.
/// 패턴은 Pattern Root(보통 Boss_AttackPatterns 자식 오브젝트)와 그 아래에 붙은 BossPatternBase를 모두 수집한다.
/// 비활성 오브젝트나 체크를 끈(비활성) 패턴 컴포넌트는 수집하지 않으므로, 오브젝트나 컴포넌트를 끄면 해당 패턴을 뺄 수 있다.
/// 애니메이션 이벤트는 BossAnimationEventRelay → 여기 → 현재 패턴 순서로 전달된다.
/// </summary>
public class BossCombatModule : MonoBehaviour
{
    [Header("Pattern Timing")]
    [Tooltip("모든 패턴이 공유하는 대기 시간(첫 패턴 대기, 패턴 사이 간격) 데이터")]
    [SerializeField, FormerlySerializedAs("_patternSelectorData"), FormerlySerializedAs("_combatData")] private BossPatternTimingSO _patternTimingData;

    [Header("Patterns")]
    [Tooltip("패턴 컴포넌트가 모여 있는 오브젝트. 비워 두면 이 오브젝트 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Debug")]
    [Tooltip("패턴을 고를 때마다 패턴별 가중치와 제외 이유를 콘솔에 출력한다")]
    [SerializeField] private bool _logSelection;

    private readonly List<BossPatternBase> _patterns = new List<BossPatternBase>(); //보스가 가진 모든 패턴
    private readonly List<BossPatternBase> _candidates = new List<BossPatternBase>(); //현 순간에 사용할 수 있는 패턴 목록들
    private readonly List<float> _candidateWeights = new List<float>();
    private readonly StringBuilder _selectionLog = new StringBuilder();

    private BossController _boss;
    private float _nextPatternTime;
    private float _planTime; // 현재 예약 패턴을 고른 시각

    #region Properties
    public BossPatternBase CurrentPattern { get; private set; }

    /// <summary>
    /// 다음에 쓸 패턴. 보스는 이 패턴의 사거리 안에 들어올 때까지만 추적한다
    /// </summary>
    public BossPatternBase PlannedPattern { get; private set; }
    public IReadOnlyList<BossPatternBase> Patterns => _patterns;
    public bool IsPatternReady => CurrentPattern == null && Time.time >= _nextPatternTime;
    #endregion

    /// <summary>
    /// BossController가 Awake에서 호출한다. 패턴 초기화가 Animator와 Status를 쓰므로 다른 모듈보다 나중에 호출해야 한다.
    /// </summary>
    /// <returns>항상 true. BossPatternTimingSO가 없어도 기본값으로 동작한다</returns>
    public bool Initialize(BossController ownerController)
    {
        // 대기 시간 데이터가 빠져도 보스 전체를 끄지 않고, SO 기본값(필드 초기값)으로 만든 임시 인스턴스를 쓴다
        if (_patternTimingData == null)
        {
            Debug.LogWarning($"[{nameof(BossCombatModule)}] BossPatternTimingSO가 할당되지 않아 기본값으로 동작합니다.", this);
            _patternTimingData = ScriptableObject.CreateInstance<BossPatternTimingSO>();
        }

        _boss = ownerController;
        _patterns.Clear();
        Transform patternRoot = _patternRoot != null ? _patternRoot : transform;
        foreach (BossPatternBase pattern in patternRoot.GetComponentsInChildren<BossPatternBase>())
        {
            if (!pattern.enabled) continue;

            if (pattern.Initialize(ownerController))
            {
                _patterns.Add(pattern);
            }
        }

        if (_patterns.Count == 0)
        {
            Debug.LogWarning($"[{nameof(BossCombatModule)}] 사용할 수 있는 패턴이 없습니다.", this);
        }

        WarnUnreachableRanges();

        CurrentPattern = null;
        PlannedPattern = null;
        _nextPatternTime = Time.time + _patternTimingData.FirstPatternDelay;
        return true;
    }

    /// <summary>
    /// 예약 패턴을 유지할지 확인하고, 예약이 없으면 새로 고른다. 공용 대기 시간 중에도 예약해 두어 그동안 사거리로 다가갈 수 있게 한다.
    /// 예약 취소: 다가가거나 기다려도 풀리지 않는 이유(쿨타임·조건 실패·대상 없음·너무 가까움)로 막혔거나, 예약 후 PlanApproachTimeout이 지났을 때.
    /// </summary>
    public void UpdatePlan()
    {
        if (CurrentPattern != null) return;

        if (PlannedPattern != null)
        {
            BossSelectionContext context = BossSelectionContext.Create(_boss);
            bool isBlocked = PlannedPattern.GetBlockReason(context, forPlanning: true) != PatternBlockReason.None;
            // 대기 시간 중에는 어차피 시전할 수 없으므로, 타임아웃은 예약 시각과 대기 종료 시각 중 늦은 쪽부터 센다
            float deadline = Mathf.Max(_planTime, _nextPatternTime) + _patternTimingData.PlanApproachTimeout;
            bool isTimedOut = Time.time >= deadline;

            if (!isBlocked && !isTimedOut) return;

            if (_logSelection)
            {
                Debug.Log($"[Boss Pattern] 예약 취소: {PlannedPattern.GetType().Name} ({(isBlocked ? "사용 불가" : "타임아웃")})", this);
            }

            ClearPlan();
        }

        TryPlanPattern();
    }

    /// <summary>
    /// 공용 대기 시간이 끝났고 예약 패턴을 지금 바로 쓸 수 있으면(사거리 안 등) 꺼내 준다. 꺼내면 예약은 비워진다.
    /// </summary>
    public bool TryTakePlannedPattern(out BossPatternBase pattern)
    {
        pattern = null;
        if (!IsPatternReady || PlannedPattern == null) return false;

        BossSelectionContext context = BossSelectionContext.Create(_boss);
        if (PlannedPattern.GetBlockReason(context) != PatternBlockReason.None) return false;

        pattern = PlannedPattern;
        ClearPlan();

        if (_logSelection)
        {
            Debug.Log($"[Boss Pattern] 시전: {pattern.GetType().Name} (거리 {context.TargetDistance:0.0}m)", this);
        }

        return true;
    }

    /// <summary>
    /// 대상이 예약 패턴의 사거리(Max Range) 안에 있는지. 예약이 없으면 false.
    /// </summary>
    public bool IsPlannedPatternInRange(float targetDistance)
    {
        return PlannedPattern != null && !PlannedPattern.Data.IsTooFar(targetDistance);
    }

    public void ClearPlan()
    {
        PlannedPattern = null;
    }

    // 사거리와 클립 재생 여부를 빼고 사용 가능한 패턴 중 상황 가중치 무작위로 하나를 예약한다
    private bool TryPlanPattern()
    {
        BossSelectionContext context = BossSelectionContext.Create(_boss);

        _candidates.Clear();
        _candidateWeights.Clear();
        _selectionLog.Clear();
        float totalWeight = 0f;

        foreach (BossPatternBase pattern in _patterns)
        {
            PatternBlockReason blockReason = pattern.GetBlockReason(context, forPlanning: true);
            if (blockReason != PatternBlockReason.None)
            {
                AppendSelectionLog(pattern, blockReason, 0f);
                continue;
            }

            float weight = pattern.Data.EvaluateWeight(context);
            AppendSelectionLog(pattern, PatternBlockReason.None, weight); //로그용 함수
            if (weight <= 0f) continue;

            _candidates.Add(pattern);
            _candidateWeights.Add(weight);
            totalWeight += weight;
        }

        if (_candidates.Count == 0) return false;

        PlannedPattern = PickWeighted(totalWeight);
        _planTime = Time.time;

        if (_logSelection)
        {
            Debug.Log($"[Boss Pattern] 예약: {PlannedPattern.GetType().Name} (거리 {context.TargetDistance:0.0}m) | {_selectionLog}", this);
        }

        return true;
    }

    public void NotifyPatternStarted(BossPatternBase pattern)
    {
        CurrentPattern = pattern;
        ClearPlan();
    }

    /// <summary>
    /// 패턴이 끝났을 때(정상 종료·타임아웃·취소 모두) 호출된다. 끝난 패턴의 쿨타임과 공용 대기 시간을 시작한다.
    /// </summary>
    public void NotifyPatternEnded()
    {
        if (CurrentPattern != null)
        {
            CurrentPattern.StartCooldown();
        }

        CurrentPattern = null;
        _nextPatternTime = Time.time + Random.Range(_patternTimingData.PatternIntervalMin, _patternTimingData.PatternIntervalMax);
    }

    // 후보 가중치 합 안에서 무작위 값을 뽑아 해당 구간의 후보를 고른다
    private BossPatternBase PickWeighted(float totalWeight)
    {
        float roll = Random.Range(0f, totalWeight);
        for (int i = 0; i < _candidates.Count; i++)
        {
            roll -= _candidateWeights[i];
            if (roll <= 0f) return _candidates[i];
        }

        return _candidates[_candidates.Count - 1];
    }

    // 선택이 안 된 프레임에도 호출되므로, 로그를 켰을 때만 문자열을 만든다
    private void AppendSelectionLog(BossPatternBase pattern, PatternBlockReason blockReason, float weight)
    {
        if (!_logSelection) return;

        if (_selectionLog.Length > 0)
        {
            _selectionLog.Append(", ");
        }

        // 패턴 컴포넌트가 한 오브젝트에 모여 있어 오브젝트 이름은 같으므로 타입 이름으로 구분한다
        _selectionLog.Append(pattern.GetType().Name).Append('=');
        if (blockReason == PatternBlockReason.None)
        {
            _selectionLog.Append(weight.ToString("0.00"));
        }
        else
        {
            _selectionLog.Append(blockReason);
        }
    }

    // 보스는 ChasingRange(최소 거리) 안으로는 다가가지 않으므로, MaxRange가 그보다 짧은 패턴은 대상이 그 사이에 있으면 나오지 않는다
    private void WarnUnreachableRanges()
    {
        float chasingRange = _boss.Status.ChasingRange;
        foreach (BossPatternBase pattern in _patterns)
        {
            if (pattern.Data.HasMaxRange && pattern.Data.MaxRange < chasingRange)
            {
                Debug.LogWarning($"[{nameof(BossCombatModule)}] '{pattern.GetType().Name}'의 MaxRange({pattern.Data.MaxRange})가 ChasingRange({chasingRange})보다 짧습니다. " +
                                 "이 패턴을 예약하면 대상이 두 거리 사이에 있을 때 보스가 멈춘 채 쓰지 못하고, 예약 타임아웃까지 기다립니다.", pattern);
            }
        }
    }

    #region Animation Event Forwarding
    public void OnAnimTelegraph(AnimationEvent animationEvent)
    {
        if (CurrentPattern != null)
        {
            CurrentPattern.HandleTelegraph(animationEvent);
        }
    }

    public void OnAnimHit(AnimationEvent animationEvent)
    {
        if (CurrentPattern != null)
        {
            CurrentPattern.HandleHit(animationEvent);
        }
    }

    public void OnAnimPatternEnd(AnimationEvent animationEvent)
    {
        if (CurrentPattern != null)
        {
            CurrentPattern.HandlePatternEnd(animationEvent);
        }
    }
    #endregion
}
