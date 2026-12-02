using UnityEngine;

/// <summary>
/// 보스 추적 투사체. 세 구간으로 날아간다.
///   Straight : 발사 뒤 Straight Duration 동안 발사 방향으로 곧게 난다.
///   Homing   : 매 프레임 조준점(목표 + Aim Height Offset) 쪽으로 진행 방향을 초당 Turn Rate까지 돌린다.
///              조준점과의 거리가 Lock Distance 이하가 되면 끝난다.
///   Locked   : 그 뒤로는 그 순간의 방향으로 고정해 곧게 난다.
///
/// 속도는 바뀌지 않고 방향만 돈다. Turn Rate가 작으면 회전 반경이 커져 목표 주위를 맴돌 수 있으므로,
/// Max Homing Duration이 지나면 거리와 상관없이 고정한다 (0이면 제한 없이 투사체 수명까지 따라간다).
/// 고정된 뒤에는 더 따라가지 않으므로 그때부터 옆으로 움직이면 피할 수 있다.
/// 목표가 없거나 Homing 도중 사라지면 그때 방향으로 고정해 곧게 난다.
///
/// 경로가 휘므로 VFX는 스스로 날아가지 않고 transform을 따라가야 한다 (EnergyBallProjectile과 같은 구성).
///   구체 본체·글로우·바람: Local 시뮬레이션, 시작 속도 0, 속도 상속 끔. 바람 메시는 Velocity가 아닌 Local 정렬 (투사체가 진행 방향을 바라본다).
///   꼬리(Trail): Local 시뮬레이션 위에서 World Space로 날아온 궤적을 남긴다.
///   꼬리 반짝이: 구체의 서브 이미터가 아닌 독립 이미터(World, Rate over Distance)로 둬서, 투사체가 움직인 자리에 남긴다.
/// World 시뮬레이션으로 스스로 날아가는 BossOrbProjectile의 VFX를 그대로 쓰면 글로우·바람이 발사 지점에 남고 반짝이가 나오지 않는다.
/// </summary>
public class BossHomingProjectile : BossProjectile
{
    private enum FlightPhase
    {
        Straight,
        Homing,
        Locked
    }

    [Header("Homing")]
    [Tooltip("발사 뒤 곧게 나는 시간 (초)")]
    [Min(0f)]
    [SerializeField] private float _straightDuration = 0.5f;
    [Tooltip("Homing 구간에서 진행 방향을 돌리는 최대 각속도 (도/초). 클수록 급하게 꺾는다")]
    [Min(0f)]
    [SerializeField] private float _turnRate = 180f;
    [Tooltip("조준점과의 거리가 이 값 이하가 되면 추적을 멈추고 그 방향으로 곧게 난다 (m)")]
    [Min(0f)]
    [SerializeField] private float _lockDistance = 4f;
    [Tooltip("Homing 구간의 최대 시간 (초). 지나면 거리와 상관없이 고정한다. 0이면 제한 없음")]
    [Min(0f)]
    [SerializeField] private float _maxHomingDuration = 2f;
    [Tooltip("목표 기준점(발밑)에서 조준점까지의 높이 (m)")]
    [SerializeField] private float _aimHeightOffset = 1f;

    [Header("Trail")]
    [Tooltip("구체 꼬리(Trail) 길이 (m). 발사 속도에 맞춰 Trail 수명을 계산한다. 0이면 프리팹의 Trail 수명을 그대로 쓴다")]
    [Min(0f)]
    [SerializeField] private float _trailLength = 3f;

    private Transform _target;
    private FlightPhase _phase;
    private float _phaseElapsed;
    private float _speed;
    private Vector3 _direction;
    private Vector3 _velocity;

    #region Properties
    protected override Vector3 CurrentVelocity => _velocity;
    private Vector3 AimPoint => _target.position + Vector3.up * _aimHeightOffset;
    #endregion

    protected override void OnLaunch(in BossProjectileLaunch launch)
    {
        _target = launch.Target;
        _speed = Mathf.Max(0f, launch.Speed);
        _direction = ResolveDirection(launch.Direction);
        _velocity = _direction * _speed;
        _phase = FlightPhase.Straight;
        _phaseElapsed = 0f;

        SetTrailLength();
    }

    protected override Vector3 GetNextPosition(float deltaTime)
    {
        _phaseElapsed += deltaTime;

        if (_phase == FlightPhase.Straight && _phaseElapsed >= _straightDuration)
        {
            BeginHoming(_phaseElapsed - _straightDuration);
        }

        if (_phase == FlightPhase.Homing)
        {
            UpdateHoming(deltaTime);
        }

        _velocity = _direction * _speed;
        return transform.position + _velocity * deltaTime;
    }

    #region Homing
    // 직진 구간을 넘어선 시간(overflow)만큼 Homing 구간을 이미 진행한 것으로 시작한다
    private void BeginHoming(float overflow)
    {
        _phase = _target != null ? FlightPhase.Homing : FlightPhase.Locked;
        _phaseElapsed = overflow;
    }

    // 고정 조건을 먼저 확인하고, 아니면 조준점 쪽으로 이번 프레임에 돌 수 있는 만큼만 방향을 돌린다
    private void UpdateHoming(float deltaTime)
    {
        if (ShouldLock(out Vector3 toAim))
        {
            _phase = FlightPhase.Locked;
            return;
        }

        float maxRadians = _turnRate * Mathf.Deg2Rad * deltaTime;
        Vector3 turned = Vector3.RotateTowards(_direction, toAim.normalized, maxRadians, 0f);
        if (turned.sqrMagnitude > MinDirectionSqr)
        {
            _direction = turned.normalized;
        }
    }

    private bool ShouldLock(out Vector3 toAim)
    {
        toAim = Vector3.zero;
        if (_target == null) return true;
        if (_maxHomingDuration > 0f && _phaseElapsed >= _maxHomingDuration) return true;

        toAim = AimPoint - transform.position;
        return toAim.sqrMagnitude <= _lockDistance * _lockDistance || toAim.sqrMagnitude <= MinDirectionSqr;
    }
    #endregion

    #region Effects
    // Trail 수명은 초가 아니라 파티클 수명에 곱하는 배율이다. 길이 = 속도 × (파티클 수명 × 배율)
    private void SetTrailLength()
    {
        ParticleSystem orb = OrbParticle;
        if (orb == null || _trailLength <= 0f || _speed <= 0f) return;

        float particleLifetime = GetStartLifetime(orb.main);
        if (particleLifetime <= 0f) return;

        ParticleSystem.TrailModule trails = orb.trails;
        trails.lifetime = _trailLength / _speed / particleLifetime;
    }
    #endregion

    #region Gizmos
    // 추적 중이면 조준점과 고정 거리(Lock Distance) 범위를 보여준다
    private void OnDrawGizmosSelected()
    {
        if (!IsLaunched || _phase != FlightPhase.Homing || _target == null) return;

        Vector3 aimPoint = AimPoint;
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawLine(transform.position, aimPoint);
        Gizmos.DrawWireSphere(aimPoint, _lockDistance);
    }
    #endregion
}
