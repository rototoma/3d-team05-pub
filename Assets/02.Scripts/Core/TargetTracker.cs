using UnityEngine;

/// <summary>
/// 쫓는 대상을 보관·교체하고, 대상의 수평(XZ) 이동 속도를 샘플링하고, 대상이 수평 거리 안에 있는지 판정한다.
/// </summary>
public class TargetTracker
{
    private const float VelocitySmoothingRate = 10f;       // 속도 스무딩 강도 (1/초). 클수록 최신 값을 빨리 따라간다
    private const float TeleportSpeedThreshold = 50f;      // 이 속도(m/s)를 넘는 이동은 순간이동으로 보고 샘플을 초기화한다 (플레이어 회피 약 25 m/s보다 크게)

    private readonly Transform _owner;              // 거리 판정 기준 (보스 루트 등)
    private Vector3 _lastSampledTargetPosition;
    private bool _hasPreviousSample;                // 직전 프레임의 위치가 있어야 속도를 계산할 수 있다

    #region Properties
    public Transform Target { get; private set; }

    /// <summary>
    /// 대상의 수평(XZ) 이동 속도 (m/s)
    /// </summary>
    public Vector3 TargetHorizontalVelocity { get; private set; }
    #endregion

    public TargetTracker(Transform owner, Transform initialTarget)
    {
        _owner = owner;
        ChangeTarget(initialTarget);
    }

    /// <summary>
    /// 쫓는 대상을 바꾼다. 이전 대상과의 위치 차이로 속도가 튀지 않도록 속도 샘플을 초기화한다.
    /// </summary>
    public void ChangeTarget(Transform target)
    {
        Target = target;
        ResetVelocitySample();
    }

    /// <summary>
    /// 직전 프레임 대비 대상의 위치 변화로 수평 이동 속도를 갱신한다. 매 프레임 판단 로직보다 먼저 호출한다.
    /// </summary>
    public void SampleVelocity(float deltaTime)
    {
        // 대상이 없거나 파괴된 경우 (Unity null)
        if (Target == null)
        {
            ResetVelocitySample();
            return;
        }

        Vector3 position = Target.position;

        if (!_hasPreviousSample)
        {
            _lastSampledTargetPosition = position;
            _hasPreviousSample = true;
            return;
        }

        if (deltaTime <= 0f) return;

        Vector3 rawVelocity = (position - _lastSampledTargetPosition) / deltaTime;
        rawVelocity.y = 0f;
        _lastSampledTargetPosition = position;

        // 순간이동(리스폰, 강제 위치 이동 등)은 이동 속도로 보지 않는다
        if (rawVelocity.sqrMagnitude > TeleportSpeedThreshold * TeleportSpeedThreshold)
        {
            TargetHorizontalVelocity = Vector3.zero;
            return;
        }

        // 프레임레이트와 무관한 지수 스무딩
        float t = 1f - Mathf.Exp(-VelocitySmoothingRate * deltaTime);
        TargetHorizontalVelocity = Vector3.Lerp(TargetHorizontalVelocity, rawVelocity, t);
    }

    /// <summary>
    /// 대상이 소유자로부터 수평(XZ) 거리 range 안에 있는지. 지형 굴곡이나 대상의 점프로 인한 Y 차이는 무시한다.
    /// </summary>
    public bool IsTargetWithinHorizontalRange(float range)
    {
        if (Target == null) return false;

        Vector3 offset = Target.position - _owner.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range;
    }

    private void ResetVelocitySample()
    {
        TargetHorizontalVelocity = Vector3.zero;
        _hasPreviousSample = false;
    }
}
