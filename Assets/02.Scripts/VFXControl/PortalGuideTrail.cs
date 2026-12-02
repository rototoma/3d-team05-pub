using System.Collections;
using UnityEngine;

/// <summary>
/// 포탈이 열리면 플레이어 정면에서 포탈까지 날아가며 작게 빛나는 꼬리를 남기는 안내 이펙트.
/// 프리팹 루트에 붙이고, 자식 파티클(머리 구슬·꼬리 리본·반짝이)을 이 오브젝트가 움직이는 동안만 방출한다.
/// 꼬리·반짝이 파티클은 World 시뮬레이션 + Rate over Distance로 지나간 자리에 남는다.
/// StagePortal이 생성해 Play(포탈 Transform)를 부르고, 포탈이 사라지면 함께 정리한다.
/// </summary>
public class PortalGuideTrail : MonoBehaviour
{
    [Header("경로")]
    [Tooltip("플레이어 앞 몇 m에서 출발할지(수평 거리)")]
    [SerializeField, Min(0f)] private float _startForwardDistance = 1.5f;
    [Tooltip("출발점 높이(플레이어 피벗 기준, m)")]
    [SerializeField] private float _startHeight = 1.1f;
    [Tooltip("도착점 = 포탈 위치 + 이 값(월드 기준, m)")]
    [SerializeField] private Vector3 _targetOffset = Vector3.zero;
    [Tooltip("경로 가운데가 위로 휘는 높이(m)")]
    [SerializeField, Min(0f)] private float _arcHeight = 1.2f;
    [Tooltip("비행 속도(m/s)")]
    [SerializeField, Min(0.1f)] private float _speed = 10f;
    [Tooltip("최소 비행 시간(초). 포탈이 가까워도 이 시간 동안은 날아간다")]
    [SerializeField, Min(0.05f)] private float _minFlightTime = 0.4f;

    [Header("출발 연출")]
    [Tooltip("출발점에서 플레이어를 마주 보는 면으로 한 바퀴 도는 원의 반지름(m)")]
    [SerializeField, Min(0f)] private float _introRadius = 0.5f;
    [Tooltip("한 바퀴 도는 데 걸리는 시간(초). 0이면 돌지 않는다")]
    [SerializeField, Min(0f)] private float _introDuration = 0.7f;
    [Tooltip("한 바퀴를 돈 뒤 포탈로 날아가기 전에 멈칫하는 시간(초)")]
    [SerializeField, Min(0f)] private float _introPause = 0.2f;

    [Header("흔들림")]
    [Tooltip("진행 방향 옆으로 흔들리는 폭(m). 출발·도착점에서는 0")]
    [SerializeField, Min(0f)] private float _swayAmplitude = 0.3f;
    [Tooltip("한 번 날아가는 동안 흔들리는 횟수")]
    [SerializeField, Min(0f)] private float _swayCount = 1.5f;

    [Header("반복")]
    [Tooltip("도착 후 다음 안내까지 기다리는 시간(초). 0이면 한 번만 날아간다")]
    [SerializeField, Min(0f)] private float _repeatInterval = 2.5f;
    [Tooltip("플레이어가 포탈과 이 거리(수평, m) 안에 있으면 안내하지 않는다")]
    [SerializeField, Min(0f)] private float _hideDistance = 4f;
    [Tooltip("방출을 멈춘 뒤 남은 파티클이 사라질 때까지 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float _fadeOutTime = 1.2f;

    [Header("잔류 입자")]
    [Tooltip("다시 날아갈 때 지우지 않고 수명(Start Lifetime)이 끝날 때까지 월드에 남겨 둘 파티클. 궤적에 흩뿌리는 빛 입자 등")]
    [SerializeField] private ParticleSystem[] _persistentParticles;

    private ParticleSystem[] _particles;
    private Transform _target;
    private Coroutine _routine;

    /// <summary>빛 구슬이 화면에 나와 움직이는 중인지(출발 연출 ~ 포탈 도착). 화면 밖 표시가 참고한다.</summary>
    public bool IsFlying { get; private set; }

    private void Awake()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
        SetEmitting(false, true);
    }

    /// <summary>target(포탈)을 향한 안내를 시작한다. 이미 진행 중이면 처음부터 다시 시작한다.</summary>
    public void Play(Transform target)
    {
        _target = target;
        if (_routine != null) StopCoroutine(_routine);

        _routine = StartCoroutine(GuideLoop());
    }

    /// <summary>안내를 멈추고, 남은 파티클이 사라지면 오브젝트를 제거한다.</summary>
    public void StopAndRelease()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        IsFlying = false;
        SetEmitting(false, false);
        Destroy(gameObject, GetReleaseDelay());
    }

    private IEnumerator GuideLoop()
    {
        while (_target != null)
        {
            // 컷신·일시정지 중이거나 플레이어가 이미 포탈 가까이 있으면 날리지 않고 기다린다.
            if (!CanGuide(out Vector3 start, out Vector3 forward))
            {
                yield return null;
                continue;
            }

            yield return Fly(start, forward);

            if (_repeatInterval <= 0f) break;

            yield return new WaitForSeconds(_repeatInterval);
        }

        _routine = null;
        StopAndRelease();
    }

    // 출발점(center)에서 한 바퀴 돌고 멈칫한 뒤 포탈로 날아간다.
    private IEnumerator Fly(Vector3 center, Vector3 forward)
    {
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        // 이전 비행의 파티클을 지우고 출발점으로 옮긴 뒤 방출한다. 옮기는 동안 방출하면 순간이동 경로에 꼬리가 남는다.
        // 옮긴 뒤 한 프레임 기다려 파티클이 새 위치를 기준으로 잡게 한다(Rate over Distance가 순간이동 거리만큼 뿌리지 않도록).
        SetEmitting(false, true);
        transform.position = EvaluateIntroCircle(center, right, 0f);
        yield return null;
        SetEmitting(true, false);
        IsFlying = true;

        yield return PlayIntro(center, right);
        if (_target == null) yield break;

        Vector3 start = transform.position;
        Vector3 end = GetEndPoint();
        float duration = Mathf.Max(_minFlightTime, Vector3.Distance(start, end) / _speed);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (_target == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // 포탈이 움직여도 따라가도록 도착점을 매 프레임 갱신한다.
            end = GetEndPoint();
            transform.position = EvaluatePath(start, end, t);
            yield return null;
        }

        IsFlying = false;
        SetEmitting(false, false);
    }

    // 플레이어를 마주 보는 면(right·up)에서 아래쪽 점부터 한 바퀴 돈 뒤 _introPause만큼 멈춘다.
    private IEnumerator PlayIntro(Vector3 center, Vector3 right)
    {
        float elapsed = 0f;
        while (elapsed < _introDuration)
        {
            if (_target == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _introDuration));
            transform.position = EvaluateIntroCircle(center, right, t);
            yield return null;
        }

        if (_introPause > 0f) yield return new WaitForSeconds(_introPause);
    }

    // t(0~1)에 따라 center 아래쪽에서 출발해 원을 한 바퀴 도는 위치.
    private Vector3 EvaluateIntroCircle(Vector3 center, Vector3 right, float t)
    {
        float angle = t * Mathf.PI * 2f;
        return center + (right * Mathf.Sin(angle) - Vector3.up * Mathf.Cos(angle)) * _introRadius;
    }

    // 위로 휜 2차 베지어 경로 + 옆으로 흔들림. 흔들림은 양 끝에서 0이 되도록 sin(πt)를 곱한다.
    private Vector3 EvaluatePath(Vector3 start, Vector3 end, float t)
    {
        Vector3 control = (start + end) * 0.5f + Vector3.up * _arcHeight;
        float u = 1f - t;
        Vector3 point = u * u * start + 2f * u * t * control + t * t * end;

        Vector3 flatDirection = end - start;
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude < 0.0001f) return point;

        Vector3 side = Vector3.Cross(Vector3.up, flatDirection.normalized);
        float sway = Mathf.Sin(t * Mathf.PI * 2f * _swayCount) * Mathf.Sin(t * Mathf.PI) * _swayAmplitude;
        return point + side * sway;
    }

    // 출발점(플레이어 눈앞)과 플레이어의 수평 정면 방향을 구한다. 안내할 수 없는 상태면 false.
    private bool CanGuide(out Vector3 start, out Vector3 forward)
    {
        start = Vector3.zero;
        forward = Vector3.forward;
        if (PlayerManager.IsInputBlocked) return false;
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return false;

        Transform player = PlayerManager.Instance.Player;
        Vector3 toTarget = _target.position - player.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude <= _hideDistance * _hideDistance) return false;

        forward = player.forward;
        forward.y = 0f;
        forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : toTarget.normalized;

        start = player.position + forward * _startForwardDistance + Vector3.up * _startHeight;
        return true;
    }

    private Vector3 GetEndPoint()
    {
        return _target.position + _targetOffset;
    }

    private void SetEmitting(bool emitting, bool clear)
    {
        foreach (ParticleSystem system in _particles)
        {
            if (system == null) continue;

            if (emitting)
            {
                system.Play(false);
            }
            else
            {
                // 잔류 입자는 지우지 않고 방출만 멈춰 이미 뿌린 입자가 수명대로 남게 한다.
                bool shouldClear = clear && !IsPersistent(system);
                ParticleSystemStopBehavior behavior = shouldClear
                    ? ParticleSystemStopBehavior.StopEmittingAndClear
                    : ParticleSystemStopBehavior.StopEmitting;
                system.Stop(false, behavior);
            }
        }
    }

    private bool IsPersistent(ParticleSystem system)
    {
        if (_persistentParticles == null) return false;

        foreach (ParticleSystem persistent in _persistentParticles)
        {
            if (persistent == system) return true;
        }

        return false;
    }

    // 오브젝트를 지우기 전에 기다릴 시간. 잔류 입자가 있으면 그 최대 수명만큼 기다려 도중에 사라지지 않게 한다.
    private float GetReleaseDelay()
    {
        float delay = _fadeOutTime;
        if (_persistentParticles == null) return delay;

        foreach (ParticleSystem persistent in _persistentParticles)
        {
            if (persistent == null) continue;

            delay = Mathf.Max(delay, persistent.main.startLifetime.constantMax);
        }

        return delay;
    }
}
