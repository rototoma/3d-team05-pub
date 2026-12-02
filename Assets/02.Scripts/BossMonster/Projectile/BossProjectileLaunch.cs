using UnityEngine;

/// <summary>
/// 보스 투사체를 쏠 때 넘기는 발사 정보. 쏘는 쪽(패턴)은 어디로·얼마나 빠르게만 정하고,
/// 실제로 어떻게 날아갈지(직선·곡사·추적)는 각 투사체가 이 값 중 필요한 것만 골라 쓴다.
/// </summary>
public readonly struct BossProjectileLaunch
{
    /// <summary>맞은 대상에게 줄 피해. Type이 이펙트 색을 정하고, Attacker의 콜라이더에는 닿지 않는다</summary>
    public readonly DamageInfo Damage;
    /// <summary>처음 날아갈 방향 (정규화됨). 수평 각도와 수직 각도를 모두 반영한 3D 방향. 0이면 투사체 정면</summary>
    public readonly Vector3 Direction;
    /// <summary>처음 속도 (m/s)</summary>
    public readonly float Speed;
    /// <summary>추적 대상. 추적형 투사체만 쓰며, 없어도 된다</summary>
    public readonly Transform Target;
    /// <summary>바닥 높이 (월드 y). 곡사 투사체가 착지점을 미리 계산할 때 쓴다</summary>
    public readonly float GroundHeight;

    public BossProjectileLaunch(DamageInfo damage, Vector3 direction, float speed, Transform target, float groundHeight)
    {
        Damage = damage;
        Direction = direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector3.zero;
        Speed = speed;
        Target = target;
        GroundHeight = groundHeight;
    }
}
