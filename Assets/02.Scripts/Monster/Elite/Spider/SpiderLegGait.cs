using System.Collections.Generic;
using DistantLands;
using UnityEngine;

/// <summary>
/// 거미 다리 8개가 언제 어디로 발을 옮길지 정한다. DistantLands LegController를 대신한다.
/// 발 IK 목표를 만드는 일(Leg.Start)과 다리를 구부리는 일(LegIK)은 에셋 스크립트를 그대로 쓰고, 매 프레임 발을 옮기는 판단만 여기서 한다.
///
/// LegController와 다른 점
///  - 걸음 박자 : 다리를 대각선 두 조(A: 왼1·오2·왼3·오4, B: 오1·왼2·오3·왼4)로 나눠 한 조가 딛고 있을 때만 다른 조가 발을 뗀다.
///    "땅을 딛은 다리 수"로 막던 방식은 배열 뒤쪽인 뒷다리가 늘 순서에서 밀려 늦게 따라붙어 절뚝거렸다.
///  - 보폭 : 속도를 초당 이동량으로 계산해 프레임 속도와 관계없이 같은 거리만큼 앞에 딛는다.
///  - 디딜 곳 : 레이가 트리거·몬스터(자기 몸 포함)·플레이어를 맞히지 않게 거른다.
///  - 좁은 곳 : 몸 중심에서 다리 쪽으로 벽을 찾아, 벽에 막히면 디딜 곳을 벽 안쪽으로 당긴다.
///    다리를 벌린 폭(약 9m)이 NavMesh가 지나가는 통로보다 넓어 발이 벽 위·안에 놓이며 끌리던 문제를 막는다.
/// Leg의 수치(maxDistance, speed, legLift, groundOffset 등)는 그대로 읽어 쓴다.
/// </summary>
public class SpiderLegGait : MonoBehaviour
{
    private const int RaycastBufferSize = 16;

    [Header("걸음 박자")]
    [Tooltip("대각선 A조 : 왼1·오2·왼3·오4")]
    [SerializeField] private Leg[] _groupA;
    [Tooltip("대각선 B조 : 오1·왼2·오3·왼4")]
    [SerializeField] private Leg[] _groupB;
    [Tooltip("다리가 디딜 곳에서 Leg.maxDistance의 이 배수보다 멀어지면 다른 조가 발을 떼고 있어도 바로 옮긴다. 급하게 방향을 틀 때 다리가 끌려가지 않게 한다")]
    [SerializeField, Min(1f)] private float _forceStepRatio = 1.75f;

    [Header("보폭")]
    [Tooltip("현재 속도로 이 시간(초)만큼 갔을 때의 위치에 발을 딛는다. 기존 offsetByVelocity 7.5를 60fps 기준으로 바꾼 값이 0.125")]
    [SerializeField, Min(0f)] private float _stepLeadTime = 0.125f;

    [Header("디딜 곳")]
    [Tooltip("발을 디딜 수 있는 레이어. 트리거와 몬스터(자기 몸 포함)는 레이어와 관계없이 제외한다")]
    [SerializeField] private LayerMask _groundMask = ~((1 << 1) | (1 << 2) | (1 << 5) | (1 << 6) | (1 << 8));

    [Header("좁은 곳")]
    [Tooltip("벽을 찾는 수평 레이의 높이(m, 몸 위치 기준). 경사로를 벽으로 착각하지 않을 만큼 높게 둔다")]
    [SerializeField, Min(0f)] private float _wallProbeHeight = 1.5f;
    [Tooltip("벽에 막혔을 때 벽에서 이만큼(m) 떨어진 곳에 디딘다")]
    [SerializeField, Min(0f)] private float _wallMargin = 0.6f;

    private readonly RaycastHit[] _hits = new RaycastHit[RaycastBufferSize];
    private readonly Dictionary<Collider, bool> _ignoredColliders = new Dictionary<Collider, bool>();
    private readonly int[] _steppingCount = new int[2];

    private Leg[] _legs;
    private int[] _groupOf;
    private bool[] _isStepping;
    private Transform _owner; // 자기 몸 콜라이더를 거르는 기준 (몬스터 루트)
    private Transform _root;  // 다리들의 기준 몸 (Leg.root)
    private Vector3 _lastRootPosition;
    private Vector3 _velocity;
    private int _lastSteppedGroup;

    private void Awake()
    {
        BuildLegList();

        Monster monster = GetComponentInParent<Monster>();
        _owner = monster != null ? monster.transform : transform.root;
    }

    private void OnEnable()
    {
        // IK가 꺼졌다 켜지면(도약 낙하 등) 발 목표는 SpiderRigSwitcher가 다시 잡으므로 진행 상태만 비운다
        if (_isStepping != null)
        {
            System.Array.Clear(_isStepping, 0, _isStepping.Length);
        }

        _steppingCount[0] = 0;
        _steppingCount[1] = 0;
        _velocity = Vector3.zero;

        if (_root != null)
        {
            _lastRootPosition = _root.position;
        }
    }

    private void Update()
    {
        if (_legs.Length == 0 || _root == null) return;

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        _velocity = (_root.position - _lastRootPosition) / deltaTime;
        _lastRootPosition = _root.position;

        // 두 조가 모두 딛고 있으면 지난번에 걷지 않은 조부터 기회를 준다
        int firstGroup = 1 - _lastSteppedGroup;
        UpdateGroup(firstGroup, deltaTime);
        UpdateGroup(1 - firstGroup, deltaTime);
    }

    private void UpdateGroup(int group, float deltaTime)
    {
        for (int i = 0; i < _legs.Length; i++)
        {
            if (_groupOf[i] != group) continue;

            UpdateLeg(i, deltaTime);
        }
    }

    private void UpdateLeg(int index, float deltaTime)
    {
        Leg leg = _legs[index];

        // Leg.Start가 아직 발 목표를 만들지 않았다
        if (leg == null || leg.IKSolver == null || leg.IKSolver.target == null || leg.currentTarget == null) return;

        int group = _groupOf[index];

        if (!leg.paused && TryFindFootPoint(leg, out Vector3 point, out Vector3 groundPoint))
        {
            if (_isStepping[index])
            {
                // 발을 옮기는 동안에도 몸이 계속 움직이므로 디딜 곳을 따라 갱신한다
                SetFootTarget(leg, point, groundPoint);
            }
            else
            {
                float distance = Vector3.Distance(leg.IKSolver.hand.position, point);
                bool needsStep = distance > leg.maxDistance;
                bool mustStep = distance > leg.maxDistance * _forceStepRatio;

                if (needsStep && (mustStep || _steppingCount[1 - group] == 0))
                {
                    SetFootTarget(leg, point, groundPoint);
                    _isStepping[index] = true;
                    _steppingCount[group]++;
                    _lastSteppedGroup = group;
                }
            }
        }

        MoveFoot(leg, deltaTime);

        float remaining = Vector3.Distance(leg.IKSolver.target.position, leg.currentTarget.position);
        if (_isStepping[index] && remaining < leg.groundSnap)
        {
            _isStepping[index] = false;
            _steppingCount[group]--;
        }

        // 다른 스크립트가 Leg.grounded를 읽을 수 있도록 맞춰 둔다
        leg.grounded = !leg.paused && !_isStepping[index];
    }

    // Leg.UpdateLeg의 발 이동과 같다 : 멀리 있으면 들어 올려 옮기고, 가까워지면 내려 디딘다
    private void MoveFoot(Leg leg, float deltaTime)
    {
        Transform target = leg.IKSolver.target;
        Vector3 goal = leg.currentTarget.position;

        if (Vector3.Distance(target.position, goal) > leg.distanceToLiftLeg)
        {
            goal += _root.up * leg.legLift;
        }

        target.position = Vector3.MoveTowards(target.position, goal, leg.speed * deltaTime);
        target.rotation = Quaternion.RotateTowards(target.rotation, leg.currentTarget.rotation, deltaTime * leg.speed * 4f);
    }

    private void SetFootTarget(Leg leg, Vector3 point, Vector3 groundPoint)
    {
        leg.currentTarget.position = point;
        leg.currentTarget.LookAt(groundPoint, _root.up);
    }

    // 다리 기준점(nextFootTarget)을 진행 방향으로 당긴 뒤, 벽에 막히면 안쪽으로 당기고 아래로 레이를 쏴 디딜 곳을 찾는다
    private bool TryFindFootPoint(Leg leg, out Vector3 point, out Vector3 groundPoint)
    {
        point = default;
        groundPoint = default;

        Vector3 up = _root.up;
        Vector3 origin = leg.nextFootTarget.position + _velocity * _stepLeadTime;

        Vector3 toFoot = Vector3.ProjectOnPlane(origin - _root.position, up);
        float reach = toFoot.magnitude;
        if (reach > 0.01f)
        {
            Vector3 direction = toFoot / reach;
            Vector3 probeStart = _root.position + up * _wallProbeHeight;

            if (TryRaycast(probeStart, direction, reach + _wallMargin, out RaycastHit wall))
            {
                float allowed = Mathf.Max(0f, wall.distance - _wallMargin);
                origin -= direction * (reach - allowed);
            }
        }

        if (!TryRaycast(origin, -up, leg.maxRayDistance, out RaycastHit ground)) return false;

        groundPoint = ground.point;
        point = ground.point + up * leg.groundOffset;
        return true;
    }

    // 가장 가까운 지면을 찾는다. 트리거·몬스터(자기 몸 포함)는 건너뛴다
    private bool TryRaycast(Vector3 origin, Vector3 direction, float distance, out RaycastHit result)
    {
        result = default;
        int count = Physics.RaycastNonAlloc(origin, direction, _hits, distance, _groundMask, QueryTriggerInteraction.Ignore);

        float bestDistance = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.distance >= bestDistance || IsIgnored(hit.collider)) continue;

            bestDistance = hit.distance;
            result = hit;
            found = true;
        }

        return found;
    }

    private bool IsIgnored(Collider collider)
    {
        if (_ignoredColliders.TryGetValue(collider, out bool ignored)) return ignored;

        ignored = collider.transform.IsChildOf(_owner) || collider.GetComponentInParent<Monster>() != null;
        _ignoredColliders[collider] = ignored;
        return ignored;
    }

    private void BuildLegList()
    {
        List<Leg> legs = new List<Leg>();
        List<int> groups = new List<int>();
        AddGroup(_groupA, 0, legs, groups);
        AddGroup(_groupB, 1, legs, groups);

        _legs = legs.ToArray();
        _groupOf = groups.ToArray();
        _isStepping = new bool[_legs.Length];

        if (_legs.Length == 0)
        {
            Debug.LogWarning($"{name}의 {nameof(SpiderLegGait)}에 다리가 연결되지 않았습니다.", this);
            return;
        }

        _root = _legs[0].root;
        _lastRootPosition = _root != null ? _root.position : transform.position;
    }

    private static void AddGroup(Leg[] group, int groupIndex, List<Leg> legs, List<int> groups)
    {
        if (group == null) return;

        foreach (Leg leg in group)
        {
            if (leg == null) continue;

            legs.Add(leg);
            groups.Add(groupIndex);
        }
    }
}
