using UnityEngine;

/// <summary>
/// 보스 직선 구체 투사체. 발사 방향으로 일정한 속도로 곧게 날아간다. 이동·판정·피해·이펙트는 BossProjectile을 따른다.
/// 구체 파티클은 World 시뮬레이션이며, 발사할 때 투사체 속도를 시작 속도로 넣어 transform과 함께 날아간다.
/// 그래야 이동 거리로 생기는 반짝이, 속도를 물려받아 진행 방향으로 늘어나는 바람이 NamuFX 원본 투사체처럼 나온다.
/// (경로가 휘는 투사체에는 이 방식이 맞지 않는다. BossHomingProjectile 참고)
/// </summary>
public class BossOrbProjectile : BossProjectile
{
    [Header("Trail")]
    [Tooltip("구체 꼬리(Trail) 길이 (m). 발사 속도에 맞춰 Trail 수명을 계산해 속도와 상관없이 이 길이를 유지한다. 0이면 프리팹의 Trail 수명을 그대로 쓴다")]
    [Min(0f)]
    [SerializeField] private float _trailLength = 3f;

    private Vector3 _direction;
    private float _speed;

    #region Properties
    protected override Vector3 CurrentVelocity => _direction * _speed;
    #endregion

    protected override void OnLaunch(in BossProjectileLaunch launch)
    {
        _direction = ResolveDirection(launch.Direction);
        _speed = Mathf.Max(0f, launch.Speed);
        SetOrbParticleMotion(_speed);
    }

    protected override Vector3 GetNextPosition(float deltaTime)
    {
        return transform.position + CurrentVelocity * deltaTime;
    }

    // 날아온 방향으로 튀도록 진행 반대 방향을 바라보게 한다
    protected override Vector3 GetImpactForward(RaycastHit hit)
    {
        return -_direction;
    }

    // 구체 파티클(World 시뮬레이션)이 투사체와 같은 속도로 오브젝트 정면을 따라 날아가게 하고, 꼬리 길이를 맞춘다
    private void SetOrbParticleMotion(float speed)
    {
        ParticleSystem orb = OrbParticle;
        if (orb == null) return;

        ParticleSystem.MainModule main = orb.main;
        main.startSpeed = speed;

        if (_trailLength <= 0f || speed <= 0f) return;

        float particleLifetime = GetStartLifetime(main);
        if (particleLifetime <= 0f) return;

        // Trail 수명은 초가 아니라 파티클 수명에 곱하는 배율이다. 길이 = 속도 × (파티클 수명 × 배율)
        ParticleSystem.TrailModule trails = orb.trails;
        trails.lifetime = _trailLength / speed / particleLifetime;
    }
}
