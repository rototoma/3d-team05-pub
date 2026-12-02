using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 보스 패턴의 공통 데이터. 패턴마다 이 클래스를 상속한 SO를 만든다.
/// 패턴 시점(경고 시작, 판정, 종료)은 애니메이션 이벤트가 정하고, 여기서는 선택 조건과 재생 정보만 가진다.
///
/// 선택 가중치 = 기본 가중치 × (Weight Modifiers 배율의 곱).
/// 거리(Min/Max Range)와 쿨타임은 가중치와 별개로, 만족하지 않으면 후보에서 빠진다.
/// </summary>
public abstract class BossPatternSO : ScriptableObject
{
    [Header("Selection")]
    [Tooltip("기본 가중치. Weight Modifiers의 배율이 여기에 곱해진다")]
    [SerializeField, Min(0f)] private float _weight = 1f;
    [Tooltip("대상이 이 수평 거리(m) 이상 떨어져 있어야 사용한다")]
    [SerializeField, Min(0f)] private float _minRange = 0f;
    [Tooltip("대상이 이 수평 거리(m) 안에 있어야 사용한다. 0이면 거리 제한 없음 (소환 등)")]
    [SerializeField, Min(0f), FormerlySerializedAs("_useRange")] private float _maxRange = 4f;
    [Tooltip("패턴이 끝난 뒤 이 패턴을 다시 쓸 수 있을 때까지의 시간 (초). 모든 패턴이 공유하는 대기 시간과 별개")]
    [SerializeField, Min(0f)] private float _cooldown = 0f;
    [Tooltip("상황에 따라 가중치에 곱하는 배율 목록. 배율 0이면 그 상황에서 사용하지 않는다")]
    [SerializeField] private PatternWeightModifier[] _weightModifiers;

    [Header("Safety")]
    [Tooltip("종료 이벤트가 오지 않아도 이 시간이 지나면 패턴을 강제로 끝낸다 (초)")]
    [SerializeField, Min(0.1f)] private float _maxDuration = 5f;

    [Header("Animation")]
    [Tooltip("클립 길이와 애니메이션 이벤트가 찍힌 위치(초)를 읽는 용도. Animator State에 연결된 클립과 같아야 한다")]
    [SerializeField] private AnimationClip _clip;
    [Tooltip("클립을 재생하는 Animator State 이름 (Base Layer)")]
    [SerializeField] private string _animatorStateName;
    [Tooltip("패턴 시작 시 켜는 Animator Trigger 이름")]
    [SerializeField] private string _animatorTrigger;

    #region Properties
    public float Weight => _weight;
    public float MinRange => _minRange;
    public float MaxRange => _maxRange;
    public bool HasMaxRange => _maxRange > 0f;
    public float Cooldown => _cooldown;
    public PatternWeightModifier[] WeightModifiers => _weightModifiers;
    public float MaxDuration => _maxDuration;
    public AnimationClip Clip => _clip;
    public string AnimatorStateName => _animatorStateName;
    public string AnimatorTrigger => _animatorTrigger;
    #endregion

    /// <summary>
    /// 대상까지의 수평 거리가 Min/Max Range 안에 있는지. MaxRange가 0이면 상한이 없다.
    /// </summary>
    public bool IsInRange(float distance)
    {
        return !IsTooClose(distance) && !IsTooFar(distance);
    }

    /// <summary>
    /// 대상이 MinRange보다 가까운지.
    /// </summary>
    public bool IsTooClose(float distance)
    {
        return distance < _minRange;
    }

    /// <summary>
    /// 대상이 MaxRange보다 먼지. MaxRange가 0이면 항상 false.
    /// </summary>
    public bool IsTooFar(float distance)
    {
        return HasMaxRange && distance > _maxRange;
    }

    /// <summary>
    /// 기본 가중치에 모든 Modifier 배율을 곱한 값. 0 이하면 이번 선택에서 쓰지 않는다.
    /// </summary>
    public float EvaluateWeight(in BossSelectionContext context)
    {
        float weight = _weight;
        if (_weightModifiers == null) return weight;

        foreach (PatternWeightModifier modifier in _weightModifiers)
        {
            if (modifier == null) continue;
            weight *= modifier.GetMultiplier(context);
        }

        return weight;
    }

    protected virtual void OnValidate()
    {
        if (HasMaxRange && _maxRange < _minRange)
        {
            _maxRange = _minRange;
        }

        if (_weightModifiers != null)
        {
            foreach (PatternWeightModifier modifier in _weightModifiers)
            {
                modifier?.Validate();
            }
        }
    }
}
