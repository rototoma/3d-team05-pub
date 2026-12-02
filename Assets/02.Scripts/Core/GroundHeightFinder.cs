using UnityEngine;

/// <summary>
/// 위에서 아래로 레이를 쏴서 바닥 높이를 찾는다. 자기 자신과 적(IDamageable)은 바닥으로 보지 않는다.
/// </summary>
public static class GroundHeightFinder
{
    private const int HitBufferSize = 8;
    // 레이를 쏘기 시작하는 높이(기준 위치 위, m). 레이 길이는 이 값의 3배다.
    private const float RayHeight = 30f;

    private static readonly RaycastHit[] Hits = new RaycastHit[HitBufferSize];

    /// <summary>
    /// position 위에서 쏜 레이가 처음 닿는 바닥 높이. self와 그 자식, 적은 건너뛰고, 아무것도 없으면 fallback을 돌려준다.
    /// </summary>
    public static float Find(Vector3 position, float fallback, LayerMask groundMask, Transform self)
    {
        Vector3 origin = new Vector3(position.x, Mathf.Max(position.y, fallback) + RayHeight, position.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, Hits, RayHeight * 3f, groundMask,
            QueryTriggerInteraction.Ignore);

        float nearest = float.PositiveInfinity;
        float height = fallback;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Hits[i];
            if (hit.distance >= nearest || hit.transform.IsChildOf(self)
                || hit.collider.GetComponentInParent<IDamageable>() != null)
            {
                continue;
            }

            nearest = hit.distance;
            height = hit.point.y;
        }

        return height;
    }
}
