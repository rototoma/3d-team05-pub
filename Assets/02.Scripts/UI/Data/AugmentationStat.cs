using System;
using UnityEngine;

// 증강 하나가 가진 수치 한 줄
[Serializable]
public struct AugmentationStat
{
    [SerializeField] private AugmentationStatType _type;
    [SerializeField] private float _value;

    [Tooltip("켜면 중첩 수만큼 곱해진다(예: 광선 폭 +60% × 2중첩). 끄면 중첩과 무관한 고정값(예: 피해 간격).")]
    [SerializeField] private bool _isPerStack;

    public AugmentationStat(AugmentationStatType type, float value, bool isPerStack)
    {
        _type = type;
        _value = value;
        _isPerStack = isPerStack;
    }

    public AugmentationStatType Type => _type;
    public float Value => _value;
    public bool IsPerStack => _isPerStack;

    // stackCount : 이 증강을 고른 횟수(1부터)
    public float GetValue(int stackCount) => _isPerStack ? _value * Mathf.Max(0, stackCount) : _value;
}
