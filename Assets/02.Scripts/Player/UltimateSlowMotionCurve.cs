using UnityEngine;

/// <summary>
/// Q 스킬 시전 직후 슬로모션에 쓰는 시간 배율 곡선을 만든다. TimeScaleManager.Animate에 넘긴다.
/// </summary>
public static class UltimateSlowMotionCurve
{
    /// <summary>Q를 누른 직후의 시간 배율. 여기서 시작해 지수 곡선을 따라 1로 돌아온다.</summary>
    public const float DefaultStartScale = 0.1f;

    private const int KeyCount = 16;

    /// <summary>
    /// startScale × (1 / startScale)^x 모양의 곡선. 가로축 0~1은 진행률, 세로축은 배율이며
    /// 0에서 startScale, 1에서 정확히 1이 된다.
    /// </summary>
    public static AnimationCurve CreateExponentialRecovery(float startScale = DefaultStartScale)
    {
        float logRatio = -Mathf.Log(startScale);
        var keys = new Keyframe[KeyCount];
        for (int i = 0; i < KeyCount; i++)
        {
            float x = i / (float)(KeyCount - 1);
            float value = startScale * Mathf.Exp(logRatio * x);
            float slope = value * logRatio;
            keys[i] = new Keyframe(x, value, slope, slope);
        }

        return new AnimationCurve(keys);
    }
}
