using UnityEngine;

/// <summary>
/// 한 번의 피해에 대한 정보. IDamageable.TakeDamage의 인자로 쓴다.
/// 한 번 만들면 값이 바뀌지 않는다.
/// </summary>
public readonly struct DamageInfo
{
    /// <summary>피해량. 소수도 그대로 체력에서 뺀다. 화면에 숫자로 보일 때만 반올림한다.</summary>
    public readonly float Amount;
    /// <summary>공격타입.플레이어 기준 빛/어둠</summary>
    public readonly DamageType Type;
    /// <summary>
    /// 이번 피해로 대상에게 올릴 빛 스택 수. 몇 번 맞아야 스택이 오르는지는 공격 쪽에서 계산해 넣는다.
    /// 빛 공격이 아니거나 이번 피해로 스택이 오르지 않으면 0이다.
    /// </summary>
    public readonly int LightStackAmount;
    /// <summary>피해를 준 쪽. 없으면 null</summary>
    public readonly GameObject Attacker;
    /// <summary>피해가 닿은 월드 위치</summary>
    public readonly Vector3 HitPoint;
    /// <summary>피해 normalize 방향벡터.</summary>
    public readonly Vector3 HitDirection;
    /// <summary>
    /// 빛 폭발로 생긴 피해인지 여부. 폭발은 빛 속성이지만 빛 공격이 아니므로
    /// 스택 소멸 타이머를 초기화하지 않고, 다른 폭발을 일으키지도 않는다.
    /// </summary>
    public readonly bool IsExplosion;

    public DamageInfo(float amount, DamageType type = DamageType.None, int lightStackAmount = 0,
        GameObject attacker = null, Vector3 hitPoint = default, Vector3 hitDirection = default,
        bool isExplosion = false)
    {
        Amount = amount;
        Type = type;
        LightStackAmount = lightStackAmount;
        Attacker = attacker;
        HitPoint = hitPoint;
        HitDirection = hitDirection;
        IsExplosion = isExplosion;
    }
}
