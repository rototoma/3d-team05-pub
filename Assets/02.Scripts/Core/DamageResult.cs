/// <summary>
/// IDamageable.TakeDamage의 처리 결과. 공격 쪽이 히트스톱·카메라 흔들림 등을 정할 때 쓴다.
/// 한 번 만들면 값이 바뀌지 않는다.
/// </summary>
public readonly struct DamageResult
{
    /// <summary>피해가 실제로 들어갔는지 여부. 무적이거나 이미 죽은 대상이면 false</summary>
    public readonly bool IsHit;
    /// <summary>이번 피해로 빛 폭발이 일어났는지 여부</summary>
    public readonly bool IsExploded;
    /// <summary>이번 피해(폭발 포함)로 대상이 죽었는지 여부</summary>
    public readonly bool IsKilled;

    /// <summary>피해가 들어가지 않았을 때의 결과</summary>
    public static DamageResult Miss => default;

    public DamageResult(bool isHit, bool isExploded = false, bool isKilled = false)
    {
        IsHit = isHit;
        IsExploded = isExploded;
        IsKilled = isKilled;
    }
}
