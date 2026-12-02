using UnityEngine;

/// <summary>
/// 패턴 가중치 Modifier가 판정하는 값의 종류. 값은 직렬화되므로 기존 번호를 바꾸거나 재사용하지 않는다.
/// 새 조건을 추가하면 PatternWeightModifier.Evaluate와 PatternWeightModifierDrawer의 switch에도 추가한다.
/// </summary>
public enum BossConditionType
{
    [InspectorName("Target Distance")] TargetDistance = 0,
    [InspectorName("Boss Hp Ratio")] BossHpRatio = 1
}

/// <summary>
/// 조건 값과 기준값의 비교 방식.
/// </summary>
public enum ConditionComparison
{
    [InspectorName("LessEqual (≤)")] LessOrEqual = 0,
    [InspectorName("GreatEqual (≥)")] GreaterOrEqual = 1
}
