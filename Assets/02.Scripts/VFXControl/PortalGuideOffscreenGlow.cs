using UnityEngine;

/// <summary>
/// 포탈 안내 빛 구슬(PortalGuideTrail)이 날아가는 동안 화면 밖에 있으면, 구슬 방향의 화면 가장자리를 빛나게 한다.
/// PortalGuideTrail 프리팹 안의 Screen Space - Overlay 캔버스에 붙인다. 가장자리 표시는 OffscreenEdgeGlow가 맡는다.
/// </summary>
public class PortalGuideOffscreenGlow : OffscreenEdgeGlow
{
    [SerializeField] private PortalGuideTrail _trail;

    protected override void Awake()
    {
        base.Awake();
        if (_trail == null) _trail = GetComponentInParent<PortalGuideTrail>();
    }

    protected override bool TryGetTargetPosition(out Vector3 position)
    {
        position = Vector3.zero;
        if (_trail == null || !_trail.IsFlying) return false;

        position = _trail.transform.position;
        return true;
    }
}
