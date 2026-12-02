using UnityEngine;

public class FloatingFragment : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("시작 위치를 기준으로 위아래로 이동할 최대 거리 (진폭)")]
    [SerializeField] private float _moveDistance = 2.0f;

    [Tooltip("왕복 이동 속도")]
    [SerializeField] private float _moveSpeed = 2.0f;

    private Vector3 _startWorldPos;
    private float _randomPositionOffset = 0f;

    private void Awake()
    {
        // 오브젝트의 초기 월드 좌표 저장
        _startWorldPos = transform.position;
        _randomPositionOffset = Random.Range(-1f, 1f);
    }

    private void Update()
    {
        float newY = _startWorldPos.y + Mathf.Sin(Time.time * _moveSpeed + _randomPositionOffset) * _moveDistance;
        transform.position = new Vector3(_startWorldPos.x, newY, _startWorldPos.z);
    }
}
