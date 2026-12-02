using UnityEngine;

/// <summary>
/// 화면 중앙 십자선이 가리키는 조준점. 카메라에서 정면으로 쏜 레이가 처음 닿는 적 또는 지형 지점이며,
/// 아무것도 없으면 최대 거리 지점이다. 자기 자신은 무시한다.
/// </summary>
public class PlayerAim : MonoBehaviour
{
    private const int HitBufferSize = 8;

    [SerializeField] private float _maxDistance = 90f;
    [SerializeField] private LayerMask _aimMask = ~0;

    private readonly RaycastHit[] _hits = new RaycastHit[HitBufferSize];
    private Transform _cameraTransform;

    /// <summary>카메라 위치. 조준 레이의 시작점이다.</summary>
    public Transform CameraTransform => _cameraTransform;
    public Vector3 AimPoint => FindAimPoint();

    private void Awake()
    {
        _cameraTransform = Camera.main.transform;
    }

    /// <summary>origin에서 조준점을 향하는 방향(3D)</summary>
    public Vector3 GetAimDirection(Vector3 origin)
    {
        return (AimPoint - origin).normalized;
    }

    private Vector3 FindAimPoint()
    {
        Vector3 origin = _cameraTransform.position;
        Vector3 direction = _cameraTransform.forward;

        int count = Physics.RaycastNonAlloc(origin, direction, _hits, _maxDistance, _aimMask,
            QueryTriggerInteraction.Ignore);

        float nearest = _maxDistance;
        for (int i = 0; i < count; i++)
        {
            if (_hits[i].transform.IsChildOf(transform))
            {
                continue;
            }

            nearest = Mathf.Min(nearest, _hits[i].distance);
        }

        return origin + direction * nearest;
    }
}