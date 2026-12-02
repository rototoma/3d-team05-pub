using System.Collections.Generic;
using UnityEngine;

/// <summary>콜라이더와 그 콜라이더가 속한 피해 대상.</summary>
public readonly struct DamageableHit
{
    public readonly IDamageable Target;
    public readonly Collider Collider;

    public DamageableHit(IDamageable target, Collider collider)
    {
        Target = target;
        Collider = collider;
    }
}

/// <summary>
/// 범위 안의 피해 대상(IDamageable)을 모은다. 공격하는 쪽(self)도 IDamageable일 수 있으므로 self와 그 자식은 뺀다.
/// distinct가 true면 한 대상의 콜라이더가 여럿이어도 처음 찾은 콜라이더 하나만 넣고,
/// false면 콜라이더마다 넣는다(콜라이더별로 각도·부채꼴을 따로 판정할 때).
/// 결과 리스트는 매번 비우고 채운다.
/// </summary>
public static class DamageableFinder
{
    private const int BufferSize = 128;

    private static readonly Collider[] Buffer = new Collider[BufferSize];
    private static readonly HashSet<IDamageable> Seen = new HashSet<IDamageable>();

    public static void OverlapSphere(Vector3 center, float radius, LayerMask mask, Transform self,
        List<DamageableHit> results, bool distinct = true)
    {
        int count = Physics.OverlapSphereNonAlloc(center, radius, Buffer, mask, QueryTriggerInteraction.Ignore);
        Collect(count, self, results, distinct);
    }

    public static void OverlapCapsule(Vector3 point0, Vector3 point1, float radius, LayerMask mask, Transform self,
        List<DamageableHit> results, bool distinct = true)
    {
        int count = Physics.OverlapCapsuleNonAlloc(point0, point1, radius, Buffer, mask,
            QueryTriggerInteraction.Ignore);
        Collect(count, self, results, distinct);
    }

    public static void OverlapBox(Vector3 center, Vector3 halfExtents, Quaternion orientation, LayerMask mask,
        Transform self, List<DamageableHit> results, bool distinct = true)
    {
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, Buffer, orientation, mask,
            QueryTriggerInteraction.Ignore);
        Collect(count, self, results, distinct);
    }

    /// <summary>collider가 self 바깥의 피해 대상에 속하면 true와 그 대상을 돌려준다.</summary>
    public static bool TryGet(Collider collider, Transform self, out IDamageable target)
    {
        target = collider.transform.IsChildOf(self) ? null : collider.GetComponentInParent<IDamageable>();
        return target != null;
    }

    private static void Collect(int count, Transform self, List<DamageableHit> results, bool distinct)
    {
        results.Clear();
        Seen.Clear();
        for (int i = 0; i < count; i++)
        {
            Collider collider = Buffer[i];
            if (!TryGet(collider, self, out IDamageable target) || (distinct && !Seen.Add(target)))
            {
                continue;
            }

            results.Add(new DamageableHit(target, collider));
        }
    }
}