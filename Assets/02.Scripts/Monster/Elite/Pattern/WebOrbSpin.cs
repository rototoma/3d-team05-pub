using UnityEngine;

// 거미줄 공 투사체의 겉모양(자식 오브젝트)을 굴리고 살짝 맥동시킨다.
// 투사체 루트는 WebProjectile이 발사 방향으로 직진시키므로 회전은 이 자식에서만 한다
public class WebOrbSpin : MonoBehaviour
{
    [Tooltip("구르는 축 (로컬). 비스듬할수록 실뭉치가 굴러가는 것처럼 보인다")]
    [SerializeField] private Vector3 _axis = new Vector3(0.35f, 1f, 0.2f);
    [Tooltip("초당 회전 각도(도)")]
    [SerializeField] private float _degreesPerSecond = 320f;
    [Tooltip("크기가 커졌다 작아지는 비율 (0.05 = ±5%)")]
    [SerializeField, Range(0f, 0.3f)] private float _pulseAmount = 0.05f;
    [Tooltip("초당 맥동 횟수")]
    [SerializeField, Min(0f)] private float _pulseFrequency = 5f;

    private Vector3 _baseScale;
    private float _phase;

    private void Awake()
    {
        _baseScale = transform.localScale;
        _axis = _axis.sqrMagnitude > 0.0001f ? _axis.normalized : Vector3.up;
        // 발사할 때마다 감긴 모양이 다르게 보이도록 시작 자세를 섞는다
        transform.localRotation = Random.rotation;
        _phase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        transform.Rotate(_axis, _degreesPerSecond * Time.deltaTime, Space.Self);

        float pulse = 1f + _pulseAmount * Mathf.Sin(Time.time * _pulseFrequency * Mathf.PI * 2f + _phase);
        transform.localScale = _baseScale * pulse;
    }
}
