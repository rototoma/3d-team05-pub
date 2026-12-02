using UnityEngine;

/// <summary>
/// 보스가 곡사로 던지는 Energy Ball. 발사 방향(수직 각도 포함) × 속도로 출발해 Gravity만큼 끌어내려지며 포물선을 그린다.
/// 이동·판정·피해·이펙트는 BossProjectile을 따른다. 수직 각도가 같으면 속도가 빠를수록, 속도가 같으면 45°에 가까울수록 멀리 떨어진다.
/// 발사할 때 바닥 높이(GroundHeight) 평면에 닿는 지점과 시간을 미리 계산해 LandingPoint·FlightTime으로 노출한다 (착지 예고용).
/// 실제 바닥이 그보다 낮으면 같은 포물선을 따라 계속 떨어지고, Max Lifetime이 지나면 그대로 사라진다.
///
/// 구체 파티클은 Local 시뮬레이션이어야 transform을 따라 곡선으로 움직이며, 꼬리(Trail)는 World Space로 날아온 궤적을 남긴다.
/// </summary>
public class EnergyBallProjectile : BossProjectile
{
    [Header("Flight")]
    [Tooltip("중력 가속도 (m/s²). 클수록 같은 속도·각도에서 더 가깝고 가파르게 떨어진다")]
    [Min(0.01f)]
    [SerializeField] private float _gravity = 9.81f;

    [Header("Trail")]
    [Tooltip("구체 꼬리(Trail)가 남는 시간 (초). 곡사는 속도가 계속 바뀌므로 길이 대신 시간으로 정한다. 0이면 프리팹 값을 그대로 쓴다")]
    [Min(0f)]
    [SerializeField] private float _trailDuration = 0.35f;

    private Vector3 _start;
    private Vector3 _initialVelocity;

    #region Properties
    /// <summary>발사할 때 계산한, 포물선이 바닥 높이 평면에 닿는 지점. 착지 예고(텔레그래프) 위치로 쓴다</summary>
    public Vector3 LandingPoint { get; private set; }
    /// <summary>발사부터 LandingPoint에 닿기까지 걸리는 시간 (초)</summary>
    public float FlightTime { get; private set; }
    /// <summary>발사(0)부터 LandingPoint 도달(1)까지의 진행률</summary>
    public float FlightProgress => FlightTime > 0f ? Mathf.Clamp01(Elapsed / FlightTime) : 0f;
    protected override Vector3 CurrentVelocity => EvaluateVelocity(Elapsed);
    #endregion

    protected override void OnLaunch(in BossProjectileLaunch launch)
    {
        _start = transform.position;
        _initialVelocity = ResolveDirection(launch.Direction) * Mathf.Max(0f, launch.Speed);
        PredictLanding(launch.GroundHeight);
        SetTrailDuration();
    }

    protected override Vector3 GetNextPosition(float deltaTime)
    {
        return EvaluatePosition(Elapsed);
    }

    #region Arc
    // y(t) = y0 + vy·t - ½g·t² = ground 의 양의 근. 시작점이 바닥보다 낮아 닿지 못하면 꼭대기 시점으로 둔다
    private void PredictLanding(float groundHeight)
    {
        float verticalSpeed = _initialVelocity.y;
        float height = _start.y - groundHeight;
        float discriminant = Mathf.Max(0f, verticalSpeed * verticalSpeed + 2f * _gravity * height);

        FlightTime = Mathf.Max(0f, (verticalSpeed + Mathf.Sqrt(discriminant)) / _gravity);
        LandingPoint = EvaluatePosition(FlightTime);
    }

    private Vector3 EvaluatePosition(float time)
    {
        return _start + _initialVelocity * time + Vector3.down * (0.5f * _gravity * time * time);
    }

    private Vector3 EvaluateVelocity(float time)
    {
        return _initialVelocity + Vector3.down * (_gravity * time);
    }
    #endregion

    #region Effects
    // Trail 수명은 초가 아니라 파티클 수명에 곱하는 배율이다
    private void SetTrailDuration()
    {
        ParticleSystem orb = OrbParticle;
        if (orb == null || _trailDuration <= 0f) return;

        float particleLifetime = GetStartLifetime(orb.main);
        if (particleLifetime <= 0f) return;

        ParticleSystem.TrailModule trails = orb.trails;
        trails.lifetime = _trailDuration / particleLifetime;
    }
    #endregion

    #region Gizmos
    // 날고 있을 때 남은 포물선 경로와 착지점의 폭발 범위를 보여준다
    private void OnDrawGizmosSelected()
    {
        if (!IsLaunched) return;

        const int segments = 24;
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);

        Vector3 previous = EvaluatePosition(Elapsed);
        for (int i = 1; i <= segments; i++)
        {
            float time = Mathf.Lerp(Elapsed, FlightTime, (float)i / segments);
            Vector3 point = EvaluatePosition(time);
            Gizmos.DrawLine(previous, point);
            previous = point;
        }

        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(LandingPoint, Mathf.Max(ExplosionRadius, 0.25f));
    }
    #endregion
}
