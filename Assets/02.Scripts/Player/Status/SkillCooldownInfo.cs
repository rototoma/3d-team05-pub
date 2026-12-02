using UnityEngine;

/// <summary>
/// 스킬 쿨타임 한 시점의 정보. PlayerManager.StartCooldown의 인자와 OnSkillCooldownChanged의 인자로 쓴다.
/// 한 번 만들면 값이 바뀌지 않는다.
/// </summary>
public readonly struct SkillCooldownInfo
{
    /// <summary>쿨타임이 도는 스킬</summary>
    public readonly PlayerSkillType SkillType;
    /// <summary>남은 시간(초). 쿨타임이 끝나면 0</summary>
    public readonly float Remaining;
    /// <summary>이번 쿨타임 전체 시간(초)</summary>
    public readonly float Duration;
    /// <summary>지금 가지고 있는 충전 횟수. 충전식 스킬이 아니면 0</summary>
    public readonly int Charges;
    /// <summary>최대 충전 횟수. 충전식 스킬이 아니면 0</summary>
    public readonly int MaxCharges;

    public SkillCooldownInfo(PlayerSkillType skillType, float remaining, float duration, int charges = 0,
        int maxCharges = 0)
    {
        SkillType = skillType;
        Remaining = remaining;
        Duration = duration;
        Charges = charges;
        MaxCharges = maxCharges;
    }

    /// <summary>충전식 스킬인지</summary>
    public bool HasCharges => MaxCharges > 0;

    /// <summary>쿨타임 UI의 채움 비율(0~1). 쿨타임이 끝나면 1</summary>
    // public float FillRatio => Duration > 0f ? Mathf.Clamp01(1f - Remaining / Duration) : 1f;

    /// <summary>남은 시간과 충전 횟수만 바꾼 새 정보를 만든다.</summary>
    public SkillCooldownInfo With(float remaining, int charges)
    {
        return new SkillCooldownInfo(SkillType, remaining, Duration, charges, MaxCharges);
    }
}