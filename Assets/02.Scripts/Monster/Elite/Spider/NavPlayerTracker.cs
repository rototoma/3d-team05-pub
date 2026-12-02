using UnityEngine;
using UnityEngine.AI;

// NavMeshAgent로 플레이어를 계속 따라가게 하는 최소 이동 컴포넌트
// TODO : 엘리트 몬스터를 Monster 상태 머신(TrackingState)에 연결하면 제거
[RequireComponent(typeof(NavMeshAgent))]
public class NavPlayerTracker : MonoBehaviour
{
    [Tooltip("목적지를 다시 계산하는 간격(초). 매 프레임 계산하지 않도록 한다")]
    [SerializeField] private float _repathInterval = 0.2f;

    private NavMeshAgent _agent;
    private Transform _target;
    private float _repathTimer;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (PlayerManager.Instance == null)
        {
            Debug.LogError("PlayerManager의 Instance를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        _target = PlayerManager.Instance.Player;
    }

    private void Update()
    {
        if (_target == null) return;

        // NavMesh 밖에 배치되면 SetDestination이 오류를 내므로 건너뛴다
        if (!_agent.isOnNavMesh) return;

        _repathTimer -= Time.deltaTime;
        if (_repathTimer > 0f) return;

        _repathTimer = _repathInterval;
        _agent.SetDestination(_target.position);
    }
}
