using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 절벽에 깔린 NavMeshLink(Spider 전용)를 지날 때 순간이동하지 않고 벽을 타고 오르내리게 한다.
/// NavMeshAgent의 자동 링크 이동을 끄고, 링크에 올라서면 직접 위치를 옮긴 뒤 CompleteOffMeshLink로 돌려준다.
///  - 올라갈 때 : 먼저 벽을 타고 위로 오른 뒤, 꼭대기에서 가장자리를 넘어 안쪽으로 들어간다.
///  - 내려갈 때 : 가장자리를 넘어 벽에 붙은 뒤 벽을 타고 내려온다.
/// 링크를 지나는 동안에는 SpiderEliteMonster가 새 공격을 고르지 않는다(Agent.isOnOffMeshLink).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class SpiderCliffClimber : MonoBehaviour
{
    [Tooltip("벽을 타고 오르내리는 속도(m/s)")]
    [SerializeField, Min(0.1f)] private float _climbSpeed = 3f;
    [Tooltip("벽 위아래에서 수평으로 기어가는 속도(m/s)")]
    [SerializeField, Min(0.1f)] private float _crawlSpeed = 4f;
    [Tooltip("링크를 지나는 동안 진행 방향으로 몸을 돌리는 속도(도/초)")]
    [SerializeField, Min(0f)] private float _turnSpeed = 360f;

    private NavMeshAgent _agent;
    private Coroutine _routine;

    public bool IsClimbing => _routine != null;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.autoTraverseOffMeshLink = false;
    }

    private void OnDisable()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    private void Update()
    {
        if (_routine != null) return;
        if (!_agent.enabled || !_agent.isOnNavMesh || !_agent.isOnOffMeshLink) return;

        _routine = StartCoroutine(Traverse(_agent.currentOffMeshLinkData));
    }

    private IEnumerator Traverse(OffMeshLinkData link)
    {
        Vector3 start = transform.position;
        Vector3 end = link.endPos + Vector3.up * _agent.baseOffset;

        float height = end.y - start.y;
        Vector3 flat = end - start;
        flat.y = 0f;

        float duration = Mathf.Max(Mathf.Abs(height) / _climbSpeed, flat.magnitude / _crawlSpeed, 0.1f);
        Quaternion facing = flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : transform.rotation;
        bool isClimbingUp = height >= 0f;

        float t = 0f;
        while (t < 1f)
        {
            // 사망·풀 반환 등으로 에이전트가 꺼지거나 링크에서 벗어나면 멈춘다
            if (!_agent.enabled || !_agent.isOnOffMeshLink)
            {
                _routine = null;
                yield break;
            }

            t = Mathf.Min(1f, t + Time.deltaTime / duration);

            // 올라갈 때는 높이가 먼저 차고 수평 이동이 나중에, 내려갈 때는 반대로 움직인다
            float rise = isClimbingUp ? EaseOut(t) : EaseIn(t);
            float move = isClimbingUp ? EaseIn(t) : EaseOut(t);

            Vector3 position = Vector3.Lerp(start, end, move);
            position.y = Mathf.Lerp(start.y, end.y, rise);

            Quaternion rotation = Quaternion.RotateTowards(transform.rotation, facing, _turnSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(position, rotation);

            yield return null;
        }

        _agent.CompleteOffMeshLink();
        _routine = null;
    }

    private static float EaseIn(float t)
    {
        return t * t;
    }

    private static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
}
