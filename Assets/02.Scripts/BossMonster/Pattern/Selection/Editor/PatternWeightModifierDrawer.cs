using UnityEditor;
using UnityEngine;

/// <summary>
/// PatternWeightModifier 인스펙터. 조건 종류에 맞게 기준값의 라벨·범위를 바꾸고, 참/거짓 배율은 항상 보여준다.
/// 접힌 상태의 제목에 조건 요약(예: "대상 거리 ≤ 7m → ×1 / ×1.35")을 표시한다.
/// </summary>
[CustomPropertyDrawer(typeof(PatternWeightModifier))]
public class PatternWeightModifierDrawer : PropertyDrawer
{
    private const int ExpandedLineCount = 6; // 제목 + 조건 + 비교 + 기준값 + 참 배율 + 거짓 배율

    private static readonly GUIContent ConditionLabel = new GUIContent("Condition Type", "판정할 값의 종류");
    private static readonly GUIContent ComparisonLabel = new GUIContent("Comparison", "값을 기준값과 비교하는 방식");
    private static readonly GUIContent IfTrueLabel = new GUIContent("Weight_Multiplier_if_True", "조건이 참일 때 가중치에 곱하는 배율. 0이면 사용하지 않음");
    private static readonly GUIContent IfFalseLabel = new GUIContent("Weight_Multiplier_if_False", "조건이 거짓일 때 가중치에 곱하는 배율. 0이면 사용하지 않음");

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        int lines = property.isExpanded ? ExpandedLineCount : 1;
        return lines * EditorGUIUtility.singleLineHeight + (lines - 1) * EditorGUIUtility.standardVerticalSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty type = property.FindPropertyRelative("_conditionType");
        SerializedProperty comparison = property.FindPropertyRelative("_comparison");
        SerializedProperty threshold = property.FindPropertyRelative("_threshold");
        SerializedProperty ifTrue = property.FindPropertyRelative("_ifTrue");
        SerializedProperty ifFalse = property.FindPropertyRelative("_ifFalse");

        EditorGUI.BeginProperty(position, label, property);

        Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        GUIContent header = new GUIContent($"{label.text}  ·  {BuildSummary(type, comparison, threshold, ifTrue, ifFalse)}");
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, header, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;

            line = NextLine(line);
            EditorGUI.PropertyField(line, type, ConditionLabel);

            line = NextLine(line);
            EditorGUI.PropertyField(line, comparison, ComparisonLabel);

            line = NextLine(line);
            DrawThreshold(line, (BossConditionType)type.intValue, threshold);

            line = NextLine(line);
            DrawMultiplier(line, ifTrue, IfTrueLabel);

            line = NextLine(line);
            DrawMultiplier(line, ifFalse, IfFalseLabel);

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    // 새 조건 종류를 추가하면 여기에 라벨·입력 방식을 추가한다
    private static void DrawThreshold(Rect rect, BossConditionType type, SerializedProperty threshold)
    {
        EditorGUI.BeginChangeCheck();
        float value;

        switch (type)
        {
            case BossConditionType.TargetDistance:
                value = EditorGUI.FloatField(rect, new GUIContent("Distance (m)", "대상까지의 수평 거리 기준값"), threshold.floatValue);
                break;
            case BossConditionType.BossHpRatio:
                value = EditorGUI.Slider(rect, new GUIContent("Health Ratio", "보스 체력 비율 기준값 (0~1)"), threshold.floatValue, 0f, 1f);
                break;
            default:
                value = EditorGUI.FloatField(rect, new GUIContent("Threshold"), threshold.floatValue);
                break;
        }

        if (EditorGUI.EndChangeCheck())
        {
            threshold.floatValue = PatternWeightModifier.ClampThreshold(type, value);
        }
    }

    private static void DrawMultiplier(Rect rect, SerializedProperty multiplier, GUIContent content)
    {
        EditorGUI.BeginChangeCheck();
        float value = EditorGUI.FloatField(rect, content, multiplier.floatValue);
        if (EditorGUI.EndChangeCheck())
        {
            multiplier.floatValue = Mathf.Max(0f, value);
        }
    }

    /// <summary>
    /// 인스펙터에 해당 컨디션 요약을 표기함. 
    /// </summary>
    private static string BuildSummary(SerializedProperty type, SerializedProperty comparison, SerializedProperty threshold,
        SerializedProperty ifTrue, SerializedProperty ifFalse)
    {
        string op = (ConditionComparison)comparison.intValue == ConditionComparison.LessOrEqual ? "≤" : "≥";
        string condition = (BossConditionType)type.intValue switch
        {
            BossConditionType.TargetDistance => $"Target Distance {op} {threshold.floatValue:0.##}m",
            BossConditionType.BossHpRatio => $"Boss Hp Ratio {op} {threshold.floatValue * 100f:0.#}%",
            _ => $"Undefined({type.intValue}) {op} {threshold.floatValue:0.##}"
        };

        return $"{condition} → ×{ifTrue.floatValue:0.##} / ×{ifFalse.floatValue:0.##}";
    }

    private static Rect NextLine(Rect line)
    {
        line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        return line;
    }
}
