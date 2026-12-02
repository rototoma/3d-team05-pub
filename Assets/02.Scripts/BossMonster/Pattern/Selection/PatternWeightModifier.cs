using System;
using UnityEngine;

/// <summary>
/// 패턴 가중치에 곱하는 배율 하나. 조건(종류 + 비교 + 기준값)이 참이면 IfTrue, 거짓이면 IfFalse를 곱한다.
/// 배율 0은 그 경우 패턴을 쓰지 않는다는 뜻이다.
/// 인스펙터는 PatternWeightModifierDrawer가 조건 종류에 맞게 기준값 라벨·범위를 바꿔 그린다.
/// 판정에 필요한 값이 없으면 BossSelectionContext에 추가한다.
/// </summary>
[Serializable]
public class PatternWeightModifier
{
    [Tooltip("판정할 값의 종류")]
    [SerializeField] private BossConditionType _conditionType = BossConditionType.TargetDistance;
    [Tooltip("값을 기준값과 비교하는 방식")]
    [SerializeField] private ConditionComparison _comparison = ConditionComparison.LessOrEqual;
    [Tooltip("비교 기준값. 의미와 범위는 조건 종류에 따라 다르다")]
    [SerializeField] private float _threshold;
    [Tooltip("조건이 참일 때 가중치에 곱하는 배율")]
    [SerializeField, Min(0f)] private float _ifTrue = 1f;
    [Tooltip("조건이 거짓일 때 가중치에 곱하는 배율")]
    [SerializeField, Min(0f)] private float _ifFalse = 1f;

    // 인스펙터에서 빈 배열에 항목을 추가하면 필드 초기값이 무시되고 배율이 0으로 들어온다 (패턴이 조용히 금지됨).
    // 새 항목은 이 값이 false이므로, BossPatternSO.OnValidate에서 배율을 1로 맞춘다.
    [SerializeField, HideInInspector] private bool _hasDefaults = true;

    #region Properties
    public BossConditionType ConditionType => _conditionType;
    public ConditionComparison Comparison => _comparison;
    public float Threshold => _threshold;
    public float IfTrue => _ifTrue;
    public float IfFalse => _ifFalse;
    #endregion

    /// <summary>
    /// 막 추가된 항목이면 배율을 1(영향 없음)로 초기화하고, 기준값을 조건 종류의 범위로 맞춘다. 에디터 OnValidate용.
    /// </summary>
    public void Validate()
    {
        if (!_hasDefaults)
        {
            _ifTrue = 1f;
            _ifFalse = 1f;
            _hasDefaults = true;
        }

        _threshold = ClampThreshold(_conditionType, _threshold);
    }

    public float GetMultiplier(in BossSelectionContext context)
    {
        return Evaluate(context) ? _ifTrue : _ifFalse;
    }

    public bool Evaluate(in BossSelectionContext context)
    {
        switch (_conditionType)
        {
            case BossConditionType.TargetDistance:
                return context.HasTarget && Compare(context.TargetDistance);
            case BossConditionType.BossHpRatio:
                return Compare(context.BossHpRatio);
            default:
                return false;
        }
    }

    /// <summary>
    /// 조건 종류별 기준값의 유효 범위. 인스펙터 드로어와 OnValidate가 같이 쓴다.
    /// </summary>
    public static float ClampThreshold(BossConditionType type, float value)
    {
        switch (type)
        {
            case BossConditionType.TargetDistance:
                return Mathf.Max(0f, value);
            case BossConditionType.BossHpRatio:
                return Mathf.Clamp01(value);
            default:
                return value;
        }
    }

    private bool Compare(float value)
    {
        return _comparison == ConditionComparison.LessOrEqual ? value <= _threshold : value >= _threshold;
    }
}
