using UnityEngine;

// 거미 등장 포효 때 주둥이에서 터지는 연출 : 하얀 침이 길게 튀는 파티클 + 주둥이 주변 공기가 떨리는 아지랑이(화면 왜곡)
// 주둥이 본(WebMuzzle)을 따라다니며, 머리 중심 → 주둥이 방향(입이 열린 쪽)으로 뿜는다.
// 파티클은 월드 공간에서 움직이므로 주둥이가 흔들려도 이미 튄 침은 제자리 궤적을 그린다.
// 포효 정지 연출(Timeline 정지)과 함께 Pause로 멈췄다가 Resume으로 이어서 재생한다
public class SpiderRoarMouthVFX : MonoBehaviour
{
    [Tooltip("재생·정지를 함께 다룰 루트 파티클 (자식 파티클 포함)")]
    [SerializeField] private ParticleSystem _root;
    [Tooltip("머리 중심 → 주둥이 방향에서 이만큼 아래로 기울여 뿜는다(도)")]
    [SerializeField] private float _downTilt = 12f;
    [Tooltip("주둥이 본 기준으로 앞으로 내미는 거리(m). 입 안쪽에서 시작하지 않도록 한다")]
    [SerializeField] private float _forwardOffset = 0.15f;

    private Transform _mouth;
    private Transform _head;

    public bool IsPlaying => _root != null && _root.IsAlive(true);

    private void Awake()
    {
        if (_root == null)
        {
            _root = GetComponent<ParticleSystem>();
        }
    }

    // mouth(주둥이) 위치에서 head(머리 중심) → mouth 방향으로 처음부터 재생한다
    public void Play(Transform mouth, Transform head)
    {
        if (_root == null) return;

        _mouth = mouth;
        _head = head;
        gameObject.SetActive(true);
        Follow();

        _root.Clear(true);
        _root.Play(true);
    }

    // 튄 침과 아지랑이를 그 자리에 멈춘다
    public void Pause()
    {
        if (_root != null && _root.isPlaying)
        {
            _root.Pause(true);
        }
    }

    public void Resume()
    {
        if (_root != null && _root.isPaused)
        {
            _root.Play(true);
        }
    }

    public void Stop()
    {
        if (_root != null)
        {
            _root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        _mouth = null;
        _head = null;
    }

    private void LateUpdate()
    {
        Follow();
    }

    private void Follow()
    {
        if (_mouth == null) return;

        Vector3 direction = _head != null ? _mouth.position - _head.position : _mouth.forward;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = _mouth.forward;
        }

        direction.Normalize();
        Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
        transform.SetPositionAndRotation(_mouth.position + direction * _forwardOffset, look * Quaternion.Euler(_downTilt, 0f, 0f));
    }
}
