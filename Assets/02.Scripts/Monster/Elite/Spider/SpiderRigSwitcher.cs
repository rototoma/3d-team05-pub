using DistantLands;
using UnityEngine;
using UnityEngine.AI;

// 거미 리그를 절차적 IK(DistantLands)와 키프레임 애니메이션(Animator) 사이에서 전환한다.
// LegIK가 LateUpdate에서 다리 본을 덮어쓰기 때문에, 둘을 동시에 켜면 Animator 포즈가 무시된다.
// 평소에는 IK로 걷고 Animator는 꺼 두며, 사망 시 IK를 끄고 Animator로 Die 애니메이션을 재생한다.
[RequireComponent(typeof(Animator))]
public class SpiderRigSwitcher : MonoBehaviour
{
    private static readonly int DieStateHash = Animator.StringToHash("Die");
    private static readonly int WebPullUpStateHash = Animator.StringToHash("WebPullUp");
    private static readonly int AerialDropStateHash = Animator.StringToHash("AerialDrop");

    [SerializeField] private Animator _animator;

    [Header("전환 블렌드")]
    [Tooltip("애니메이션(패턴·피격으로 끊김 포함) → IK 걷기로 돌아갈 때 자세를 섞는 시간(초). 0이면 바로 전환")]
    [SerializeField, Min(0f)] private float _blendToProceduralTime = 0.2f;
    [Tooltip("IK 걷기 → 애니메이션을 시작할 때 자세를 섞는 시간(초). 0이면 바로 전환")]
    [SerializeField, Min(0f)] private float _blendToAnimationTime = 0.1f;

    private SpiderPoseBlender _poseBlender;
    private Behaviour[] _proceduralBehaviours;
    private Leg[] _legs;
    private Transform _legTargetRoot; // Leg가 씬 루트에 만든 발 IK 목표들을 모아 두는 부모
    private NavPlayerTracker _tracker;
    private NavMeshAgent _agent;

    public bool IsProcedural { get; private set; } = true;

    private void Awake()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        _tracker = GetComponent<NavPlayerTracker>();
        _agent = GetComponent<NavMeshAgent>();
        CacheProceduralBehaviours();

        SetProcedural(true);
    }

    // Leg.Start가 발 목표를 만들고 씬 루트로 꺼낸 다음(첫 프레임의 Start들이 모두 끝난 뒤) 한곳으로 모은다.
    // 소환 직후 등장 낙하처럼 Leg.Start 전에 IK를 꺼 버리면 Leg.Start는 IK가 다시 켜질 때 실행되므로,
    // IK가 켜질 때까지 기다렸다가 그다음 프레임에 모은다
    private System.Collections.IEnumerator Start()
    {
        while (!IsProcedural)
        {
            yield return null;
        }

        yield return null;
        GroupLegTargets();
    }

    // 거미가 파괴되면 Leg가 만든 발 목표도 함께 지운다 (Leg에는 정리 코드가 없어 씬에 계속 쌓인다)
    private void OnDestroy()
    {
        if (_legTargetRoot != null)
        {
            Destroy(_legTargetRoot.gameObject);
        }
    }

    // Leg는 Start에서 다리마다 IK 목표(IKSolver.target)를 씬 루트로 꺼내고, 다음 디딜 지점(currentTarget)을 새로 만든다.
    // 발이 몸을 따라 끌려가지 않도록 월드 좌표에 있어야 하므로, 거미와 분리된 부모 하나 아래에 월드 위치를 유지한 채 모은다
    private void GroupLegTargets()
    {
        if (_legs == null || _legTargetRoot != null) return;

        _legTargetRoot = new GameObject($"{name}_LegTargets").transform;

        foreach (Leg leg in _legs)
        {
            if (leg == null) continue;

            if (leg.IKSolver != null && leg.IKSolver.target != null && leg.IKSolver.target.parent == null)
            {
                leg.IKSolver.target.SetParent(_legTargetRoot, true);
            }

            if (leg.currentTarget != null && leg.currentTarget.parent == null)
            {
                leg.currentTarget.SetParent(_legTargetRoot, true);
            }
        }
    }

    // IK 스크립트 중 다리/몸통 본을 직접 움직이는 것만 모은다 (꺼져 있는 Follow 등은 건드리지 않는다)
    // 발을 옮기는 판단은 SpiderLegGait가 맡으므로, 같은 일을 하는 에셋의 LegController는 항상 꺼 둔다
    private void CacheProceduralBehaviours()
    {
        foreach (var legController in GetComponentsInChildren<LegController>(true))
        {
            legController.enabled = false;
        }

        var gaits = GetComponentsInChildren<SpiderLegGait>(true);
        var legs = GetComponentsInChildren<Leg>(true);
        var legIKs = GetComponentsInChildren<LegIK>(true);
        var bodyEffectors = GetComponentsInChildren<BodyEffector>(true);
        var sinRotates = GetComponentsInChildren<SinRotate>(true);
        _legs = legs;

        _proceduralBehaviours = new Behaviour[gaits.Length + legs.Length + legIKs.Length + bodyEffectors.Length + sinRotates.Length];
        int index = 0;
        foreach (var b in gaits) _proceduralBehaviours[index++] = b;
        foreach (var b in legs) _proceduralBehaviours[index++] = b;
        foreach (var b in legIKs) _proceduralBehaviours[index++] = b;
        foreach (var b in bodyEffectors) _proceduralBehaviours[index++] = b;
        foreach (var b in sinRotates) _proceduralBehaviours[index++] = b;

        InitPoseBlender(legs, legIKs, bodyEffectors, sinRotates);
    }

    // Animator가 움직이는 본(몸통 본의 부모 = 리그 루트 아래 스킨 본)의 기본 자세를 기록해 둔다
    private void InitPoseBlender(Leg[] legs, LegIK[] legIKs, BodyEffector[] bodyEffectors, SinRotate[] sinRotates)
    {
        _poseBlender = GetComponent<SpiderPoseBlender>();
        if (_poseBlender == null)
        {
            _poseBlender = gameObject.AddComponent<SpiderPoseBlender>();
        }

        Transform body = legs.Length > 0 && legs[0] != null ? legs[0].root : null;
        Transform animatedRoot = body != null && body.parent != transform ? body.parent : body;
        BodyEffector bodyEffector = bodyEffectors.Length > 0 ? bodyEffectors[0] : null;

        _poseBlender.Init(animatedRoot, GetComponentInChildren<SkinnedMeshRenderer>(true), bodyEffector, legIKs, sinRotates);
    }

    // true: IK로 걷기 (Animator 끔) / false: Animator로 애니메이션 재생 (IK 끔)
    // blend : 방식이 바뀌는 순간 지금 보이는 자세를 기록해 새 방식의 자세로 섞는다.
    //         소환 직후 공중 자세로 바로 시작하는 경우(등장 포효·등장 낙하)처럼 지금 자세에서 이어지면 안 될 때는 false
    public void SetProcedural(bool useProcedural, bool blend = true)
    {
        bool wasProcedural = IsProcedural;
        IsProcedural = useProcedural;

        if (useProcedural != wasProcedural && _poseBlender != null)
        {
            float duration = useProcedural ? _blendToProceduralTime : _blendToAnimationTime;
            _poseBlender.BeginBlend(useProcedural, blend ? duration : 0f);
        }

        foreach (var behaviour in _proceduralBehaviours)
        {
            if (behaviour != null)
            {
                behaviour.enabled = useProcedural;
            }
        }

        _animator.enabled = !useProcedural;

        // 애니메이션(도약 낙하 등)이 끝나 IK로 돌아올 때 발 목표를 지금 위치에 다시 잡는다
        if (useProcedural && !wasProcedural)
        {
            SnapLegTargets();
        }
    }

    // Leg는 Start에서 발 IK 목표(IKSolver.target, currentTarget)를 몸에서 떼어 월드 좌표에 둔다.
    // 애니메이션 동안 Leg가 꺼진 채 몸이 이동하면(착지 지점으로 이동 등) 목표가 옛 자리에 남아,
    // 다시 켜는 순간 다리가 옛 자리로 뻗으며 관절이 비틀린다. Leg.Start와 같은 방식으로 지금 발밑 지면에 다시 놓는다
    private void SnapLegTargets()
    {
        if (_legs == null) return;

        foreach (Leg leg in _legs)
        {
            if (leg == null || leg.IKSolver == null || leg.currentTarget == null || leg.nextFootTarget == null || leg.root == null) continue;

            Vector3 up = leg.root.up;

            if (!Physics.Raycast(leg.nextFootTarget.position, -up, out RaycastHit hit, leg.maxRayDistance, leg.layerMask)) continue;

            Vector3 point = hit.point + up * leg.groundOffset;
            leg.IKSolver.target.position = point;
            leg.IKSolver.target.LookAt(hit.point, up);
            leg.currentTarget.position = point;
            leg.currentTarget.LookAt(hit.point, up);
        }
    }

    // IK를 끄고 stateHash 스테이트를 처음부터 재생한다.
    // Animator에 해당 스테이트가 없으면(애니메이션 미제작) IK 걷기를 유지하고 false를 반환한다.
    // blend : IK 자세에서 섞으며 시작할지 (SetProcedural 참고)
    public bool TryPlayState(int stateHash, bool blend = true)
    {
        SetProcedural(false, blend);

        if (!_animator.HasState(0, stateHash))
        {
            // 섞을 필요 없이 원래 IK 자세 그대로 돌아간다
            SetProcedural(true, blend: false);
            return false;
        }

        _animator.Play(stateHash, 0, 0f);
        return true;
    }

    // 이미 Animator로 재생 중이면 stateHash 스테이트로 fixedDuration(초) 동안 섞어 넘어간다.
    // startTime : 넘어간 스테이트를 클립의 몇 초 지점부터 재생할지.
    // IK 상태였다면 섞을 포즈가 없으므로 TryPlayState처럼 바로 재생한다.
    // 이 경우는 상승 없이 바로 공중 자세(등장 낙하 등)로 들어가는 것이라, 땅 위 IK 자세에서 섞지 않고 즉시 전환한다
    public bool TryCrossFadeState(int stateHash, float fixedDuration, float startTime = 0f)
    {
        if (IsProcedural)
        {
            if (!TryPlayState(stateHash, blend: false)) return false;
            _animator.PlayInFixedTime(stateHash, 0, startTime);
            return true;
        }

        if (!_animator.HasState(0, stateHash)) return false;

        _animator.CrossFadeInFixedTime(stateHash, fixedDuration, 0, startTime);
        return true;
    }

    // IK를 끄고 이동을 멈춘 뒤 Die 스테이트를 처음부터 재생한다
    [ContextMenu("Play Die")]
    public void PlayDie()
    {
        StopMovement();
        SetProcedural(false);
        _animator.Play(DieStateHash, 0, 0f);
    }

    // IK를 끄고 이동을 멈춘 뒤 거미줄에 끌려 수직으로 올라가는 WebPullUp 스테이트를 처음부터 재생한다.
    // 클립이 몸을 공중으로 끌어올린 상태로 끝나므로, 이후 처리(착지·IK 복귀 등)는 호출하는 쪽에서 정한다
    [ContextMenu("Play Web Pull Up")]
    public void PlayWebPullUp()
    {
        StopMovement();
        TryPlayState(WebPullUpStateHash);
    }

    // IK를 끄고 이동을 멈춘 뒤 공중에서 수직 낙하해 착지 공격하는 AerialDrop 스테이트를 처음부터 재생한다.
    // 클립이 공중(루트 위)에서 시작해 제자리 기본 자세로 끝나므로, 끝난 뒤 SetProcedural(true)로 IK 걷기에 바로 돌아갈 수 있다
    [ContextMenu("Play Aerial Drop")]
    public void PlayAerialDrop()
    {
        StopMovement();
        TryPlayState(AerialDropStateHash);
    }

    private void StopMovement()
    {
        if (_tracker != null)
        {
            _tracker.enabled = false;
        }

        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
        }
    }
}
