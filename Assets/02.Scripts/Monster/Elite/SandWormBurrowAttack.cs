using System.Collections;
using System.Collections.Generic;
using DistantLands;
using UnityEngine;

// 샌드웜의 공격 움직임과 피해 판정.
// 한 번의 공격(BeginCombo) = 바닥 뚫고 솟아오르기 N회 연속 → 정해진 위치에서 머리를 내밀고 노출 → 다시 땅속으로.
// 언제 공격할지(쿨타임·상태)는 SandWormEliteMonster가 정한다.
// 몸통은 DistantLands.Worm이 머리(NavTarget)를 따라오게 만들므로, 여기서는 NavTarget의 경로만 움직인다.
// Worm.Update보다 먼저 NavTarget을 옮겨야 같은 프레임에 몸통이 따라오므로 실행 순서를 앞당긴다.
[DefaultExecutionOrder(-10)]
public class SandWormBurrowAttack : MonoBehaviour
{
    // 머리가 이 속도(m/s)보다 빠르게 움직여야 땅속 이동 소리를 낸다. 땅속 이동은 최저 속도(_minUndergroundSpeed)가 있어 멈춤과 구분된다
    private const float UndergroundSfxMinSpeed = 2f;

    [Header("참조")]
    [Tooltip("비워 두면 자식에서 찾는다")]
    [SerializeField] private Worm _worm;

    [Header("연속 솟아오르기")]
    [SerializeField, Min(1)] private int _minStrikes = 4;
    [SerializeField, Min(1)] private int _maxStrikes = 5;
    [Tooltip("솟아오를 위치에 경고가 뜬 뒤 솟아오르기까지의 시간. 플레이어가 피할 수 있는 시간이다")]
    [SerializeField] private float _telegraphDuration = 1.2f;
    [Tooltip("땅에서 솟아올라 다시 땅에 박히기까지 걸리는 시간")]
    [SerializeField] private float _emergeDuration = 1.6f;
    [Tooltip("한 번 박힌 뒤 다음 솟아오르기 경고가 뜨기까지의 시간. 이 동안에도 머리는 땅속에서 계속 움직인다")]
    [SerializeField] private float _strikeInterval = 0.3f;

    [Header("궤적")]
    [Tooltip("땅속에서 대기·이동할 때의 깊이")]
    [SerializeField] private float _burrowDepth = 15f;
    [Tooltip("솟아오르는 최고 높이 (지면 기준)")]
    [SerializeField] private float _emergeHeight = 18f;
    [Tooltip("솟아오르는 궤적의 앞쪽 폭. 최고점이 앞쪽으로 얼마나 나아가는지와 낙하 시간을 정한다 (실제로 박히는 지점은 최고점에서의 플레이어 위치)")]
    [SerializeField] private float _arcSpan = 20f;
    [Tooltip("시작점을 목표 뒤쪽으로 빼는 거리. 0이면 완전히 수직으로 솟아 몸통이 비틀릴 수 있다")]
    [SerializeField] private float _riseLean = 4f;
    [Tooltip("최고점에 도달한 순간의 플레이어 위치로 내리꽂는다. 플레이어가 이보다 멀리 있으면 그 방향으로 이 거리까지만 날아간다 (최고점 기준 수평 거리)")]
    [SerializeField, Min(1f)] private float _diveMaxDistance = 30f;
    [SerializeField] private float _undergroundSpeed = 40f;
    [Tooltip("땅속 이동의 최저 속도. 머리가 멈추면 땅 위에 남은 몸통도 공중에서 멈추므로 항상 이 이상으로 움직인다")]
    [SerializeField] private float _minUndergroundSpeed = 12f;
    [Tooltip("머리 속도가 바뀌는 최대 가속도(m/s²). 솟아오를 때와 땅속 이동 사이의 속도 차이를 부드럽게 잇는다")]
    [SerializeField] private float _speedChangeRate = 80f;

    [Header("노출 (공격 기회)")]
    [Tooltip("연속 공격이 끝난 뒤 머리를 내미는 위치 : 플레이어로부터의 수평 거리")]
    [SerializeField] private float _exposeDistance = 12f;
    [Tooltip("머리를 내미는 높이 (지면 기준)")]
    [SerializeField] private float _exposeHeight = 7f;
    [Tooltip("머리를 내밀기 전 경고 시간")]
    [SerializeField] private float _exposeTelegraphDuration = 0.8f;
    [Tooltip("머리를 내밀고 버티는 시간. 이 동안 플레이어가 공격할 수 있다")]
    [SerializeField] private float _exposeDuration = 5f;
    [SerializeField] private float _exposeRiseSpeed = 15f;
    [Tooltip("노출 중 머리가 좌우로 흔들리는 폭과 속도")]
    [SerializeField] private float _exposeSwayAmount = 1.2f;
    [SerializeField] private float _exposeSwaySpeed = 1.5f;

    [Header("피해 판정")]
    [SerializeField] private float _hitRadius = 3.5f;
    [SerializeField] private LayerMask _targetMask;

    [Header("경고 표시")]
    [Tooltip("솟아오르는 지점·다시 박히는 지점에 띄울 원형 경고 (AoE_Circle)")]
    [SerializeField] private CircleAoEIndicator _indicatorPrefab;

    [Header("땅 뚫기 VFX")]
    [Tooltip("머리가 땅을 뚫고 나오는 순간 그 지점에 생성할 VFX. 머리 진행 방향(수평)을 바라보게 놓는다.\n재생이 끝나면 스스로 파괴되어야 한다 (Stop Action = Destroy)")]
    [SerializeField] private GameObject _emergeVfxPrefab;
    [Tooltip("머리가 땅속으로 파고드는 순간 그 지점에 생성할 VFX. 비우면 생성하지 않는다")]
    [SerializeField] private GameObject _diveVfxPrefab;
    [Tooltip("같은 종류의 VFX를 다시 생성하기까지의 최소 간격(초). 지면 근처에서 머리가 흔들릴 때 중복 생성을 막는다")]
    [SerializeField, Min(0f)] private float _groundVfxCooldown = 0.4f;
    [Tooltip("VFX를 놓을 실제 지면 높이를 찾는 레이캐스트 레이어")]
    [SerializeField] private LayerMask _groundMask = Physics.DefaultRaycastLayers;

    [Header("카메라 흔들림")]
    [Tooltip("몸 전체가 땅속에 있어 보이지 않는 동안 계속 거는 작은 카메라 흔들림. 지속 시간을 주기보다 길게 두면 끊기지 않고 이어진다")]
    [SerializeField] private MonsterCameraShake _moveShake = new MonsterCameraShake(0.04f, 0.35f, 8f, 30f);
    [Tooltip("땅속 흔들림을 다시 거는 주기(초)")]
    [SerializeField, Min(0.05f)] private float _moveShakeInterval = 0.2f;
    [Tooltip("머리가 땅을 뚫고 솟아오르는 순간의 카메라 흔들림")]
    [SerializeField] private MonsterCameraShake _emergeShake = new MonsterCameraShake(0.2f, 0.4f, 8f, 30f);
    [Tooltip("머리가 땅에 내리꽂혀 파고드는 순간의 카메라 흔들림")]
    [SerializeField] private MonsterCameraShake _diveShake = new MonsterCameraShake(0.25f, 0.45f, 8f, 30f);
    [Tooltip("사망 연출에서 쓰러지는 몸통 마디가 땅에 닿을 때마다 거는 카메라 흔들림 (마디 효과음과 같은 순간)")]
    [SerializeField] private MonsterCameraShake _deathCollapseShake = new MonsterCameraShake(0.06f, 0.25f, 8f, 30f);
    [Tooltip("사망 연출 마지막에 머리가 땅에 부딪히는 순간의 카메라 흔들림")]
    [SerializeField] private MonsterCameraShake _deathImpactShake = new MonsterCameraShake(0.35f, 0.6f, 8f, 35f);

    [Header("사망 연출")]
    [Tooltip("사망 시 땅속으로 들어갔다가 다시 솟아오를 때, 지면 위로 내미는 몸 길이 비율 (0.5 = 몸통 절반)")]
    [SerializeField, Range(0.1f, 0.9f)] private float _deathRiseRatio = 0.5f;
    [Tooltip("죽은 자리에서 땅속으로 파고드는 시간")]
    [SerializeField, Min(0.1f)] private float _deathDiveDuration = 1.2f;
    [Tooltip("땅속에서 솟아오를 지점 아래로 돌아가는 시간")]
    [SerializeField, Min(0.1f)] private float _deathTunnelDuration = 0.8f;
    [Tooltip("수직으로 솟아오르는 시간")]
    [SerializeField, Min(0.1f)] private float _deathRiseDuration = 2.4f;
    [Tooltip("솟아오른 뒤 꿈틀거리는 시간")]
    [SerializeField, Min(0f)] private float _deathWriggleDuration = 1.4f;
    [Tooltip("꿈틀거리는 폭(m)과 속도(회/초)")]
    [SerializeField] private float _deathWriggleAmount = 1.6f;
    [SerializeField] private float _deathWriggleSpeed = 2.2f;
    [Tooltip("쓰러지는 시간. 처음엔 천천히, 땅에 가까울수록 빠르게 넘어간다")]
    [SerializeField, Min(0.1f)] private float _deathFallDuration = 1.8f;
    [Tooltip("쓰러진 몸통 마디가 지면 위에 놓이는 높이 (몸통 반지름 정도). 몸통이 땅에 파묻히지 않게 한다")]
    [SerializeField, Min(0f)] private float _deathRestHeight = 2.3f;
    [Tooltip("쓰러져 땅에 부딪힐 때 머리 쪽과 몸통 중간에 생성할 VFX. 비우면 생성하지 않는다")]
    [SerializeField] private GameObject _deathImpactVfxPrefab;

    private readonly List<DamageableHit> _hitBuffer = new List<DamageableHit>();
    private readonly RaycastHit[] _groundHits = new RaycastHit[8];
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();

    private Transform _head;      // NavTarget : 직접 움직이는 목표
    private Transform _headBone;  // 실제 머리 본 : 지면 위인지 판단
    private Transform _owner;     // 피해 판정에서 자기 자신을 제외할 기준 (몬스터 루트)
    private float _bodyLength;
    private float _groundY;
    private int _damage;
    private float _headSpeed; // 직전 프레임의 머리 속도. 다음 이동이 이 속도에서 이어지도록 기억한다
    private Coroutine _routine;

    private CircleAoEIndicator _emergeIndicator;
    private CircleAoEIndicator _diveIndicator;

    // 머리 본이 지면을 지나는 순간을 잡기 위한 직전 프레임 위치
    private Vector3 _prevHeadBonePos;
    private Vector3 _wormUp; // 사망 연출이 바꾸기 전의 Worm.up
    private float _nextEmergeVfxTime;
    private float _nextDiveVfxTime;

    // 효과음 (없으면 소리 없이 동작)
    private MonsterSfxFeedback _sfxFeedback;
    private float _nextBurrowSfxTime;

    private float _nextMoveShakeTime;

    // 연속 공격 ~ 노출 ~ 잠수까지 진행 중
    public bool IsBusy { get; private set; }
    // 머리를 내밀고 버티는 중 (공격 기회)
    public bool IsExposed { get; private set; }
    // 머리 본이 지면 위에 있는지
    public bool IsHeadAboveGround => _headBone.position.y > _groundY;
    // 머리든 몸통이든 한 마디라도 지면 위에 나와 있는지 (머리가 먼저 들어가도 몸통이 아직 보이는 동안 true)
    public bool IsAnyPartAboveGround => !IsBodyHidden();

    // 실제 머리 본의 위치. 루트는 배치된 자리에 고정되어 있으므로 머리에 내야 하는 연출은 이 위치를 쓴다
    public Vector3 HeadPosition => _headBone.position;

    // 실제 머리 본. 등장 연출이 턱(Jaw) 본을 찾을 때 쓴다
    public Transform HeadBone => _headBone;

    // 몸통이 따라오는 이동 목표(NavTarget)의 위치. 등장 연출이 여기서부터 머리를 끌고 간다
    public Vector3 HeadTargetPosition => _head.position;

    private void Reset()
    {
        _targetMask = LayerMask.GetMask("Player");
    }

    private void Awake()
    {
        if (_worm == null)
        {
            _worm = GetComponentInChildren<Worm>();
        }

        _owner = transform;
        _groundY = transform.position.y;
        _wormUp = _worm.up;
        _sfxFeedback = GetComponent<MonsterSfxFeedback>();

        // Worm.tail[0]이 NavTarget, tail[1]이 Head 본이다
        _head = _worm.tail[0];
        _headBone = _worm.tail[1];
        _bodyLength = Vector3.Distance(_worm.tail[0].position, _worm.tail[_worm.tail.Length - 1].position);

        // Worm.Start가 마디 간격을 계산하기 전에 몸 전체를 땅속으로 내린다.
        // 몬스터 루트(NavMeshAgent)는 NavMesh 위에 남겨 두고 Armature만 내린다
        _worm.transform.position += Vector3.down * (_burrowDepth + _emergeHeight);
        _prevHeadBonePos = _headBone.position;
    }

    private void OnDisable()
    {
        // 사망 연출 중 바꿔 둔 Worm 설정을 되돌린다 (다시 활성화될 때를 대비)
        if (_worm != null)
        {
            _worm.enabled = true;
            _worm.up = _wormUp;
        }

        HideIndicators();
        IsBusy = false;
        IsExposed = false;
        _routine = null;

        if (_sfxFeedback != null)
        {
            _sfxFeedback.SetUndergroundMoving(false);
        }
    }

    private void OnDestroy()
    {
        if (_emergeIndicator != null) Destroy(_emergeIndicator.gameObject);
        if (_diveIndicator != null) Destroy(_diveIndicator.gameObject);
    }

    // 머리 본은 Worm.Update에서 NavTarget을 따라 움직이므로, 이동이 끝난 LateUpdate에서 지면 통과를 확인한다.
    // 연속 솟아오르기·노출·중단 후 잠수 등 어느 경로든 머리가 지면을 지나면 VFX·효과음이 나온다
    private void LateUpdate()
    {
        Vector3 current = _headBone.position;
        Vector3 previous = _prevHeadBonePos;
        _prevHeadBonePos = current;

        bool wasAbove = previous.y > _groundY;
        bool isAbove = current.y > _groundY;

        UpdateUndergroundSfx(current - previous, isAbove);
        UpdateHiddenShake(current);

        if (wasAbove == isAbove) return;

        // 두 프레임 사이에서 지면 높이를 지난 지점
        float t = Mathf.InverseLerp(previous.y, current.y, _groundY);
        Vector3 crossing = Vector3.Lerp(previous, current, t);

        if (isAbove)
        {
            SpawnGroundVfx(_emergeVfxPrefab, crossing, current - previous, ref _nextEmergeVfxTime);
            _emergeShake.Play(crossing);
        }
        else
        {
            SpawnGroundVfx(_diveVfxPrefab, crossing, current - previous, ref _nextDiveVfxTime);
            _diveShake.Play(crossing);
        }

        PlayBurrowSfx();
    }

    // 땅속 이동 소리를 켜고 끈다. 꺼질 때는 서서히 줄어든다
    //  - 공격하지 않을 때(IsBusy == false) : 땅속에서 대기·이동하므로 항상 소리를 낸다
    //  - 공격·사망 연출 중 : 머리가 땅속에서 움직이는 동안만 낸다 (지면 위로 솟아오른 동안에는 줄어든다)
    //    사망 연출은 IsBusy를 켠 채로 끝나므로, 죽은 뒤에는 소리가 다시 켜지지 않는다
    private void UpdateUndergroundSfx(Vector3 headMove, bool isAbove)
    {
        if (_sfxFeedback == null) return;

        if (!IsBusy)
        {
            _sfxFeedback.SetUndergroundMoving(true);
            return;
        }

        // 시간이 멈춘 프레임은 이동량이 0이라 멈춘 것으로 잘못 판단하므로 건너뛴다
        if (Time.deltaTime <= 0f) return;

        float minMove = UndergroundSfxMinSpeed * Time.deltaTime;
        bool isMovingUnderground = !isAbove && headMove.sqrMagnitude > minMove * minMove;
        _sfxFeedback.SetUndergroundMoving(isMovingUnderground);
    }

    // 몸 전체가 땅속에 있어 보이지 않는 동안 짧은 흔들림을 주기적으로 다시 걸어 계속 흔들리게 한다.
    // CameraController의 지속 흔들림(SetSustainedShake)은 값 하나를 플레이어 스킬과 같이 쓰므로, 서로 덮어쓰지 않도록 순간 흔들림을 반복한다
    private void UpdateHiddenShake(Vector3 headPosition)
    {
        if (Time.time < _nextMoveShakeTime) return;
        if (!IsBodyHidden()) return;

        _nextMoveShakeTime = Time.time + _moveShakeInterval;
        // 머리는 땅속 깊이 있으므로, 깊이 때문에 약해지지 않도록 바로 위 지면에서 일어난 것으로 본다
        _moveShake.Play(new Vector3(headPosition.x, _groundY, headPosition.z));
    }

    // 머리부터 꼬리까지 모든 마디가 지면 아래에 있는지. tail[0]은 보이지 않는 이동 목표(NavTarget)라 건너뛴다
    private bool IsBodyHidden()
    {
        Transform[] tail = _worm.tail;
        for (int i = 1; i < tail.Length; i++)
        {
            if (tail[i].position.y > _groundY) return false;
        }

        return true;
    }

    // 땅을 뚫고 나오거나 들어갈 때. 지면 근처에서 머리가 흔들릴 때 겹쳐 나지 않도록 VFX와 같은 최소 간격을 둔다
    private void PlayBurrowSfx()
    {
        if (_sfxFeedback == null || Time.time < _nextBurrowSfxTime) return;

        _nextBurrowSfxTime = Time.time + _groundVfxCooldown;
        _sfxFeedback.PlayBurrow();
    }

    private void SpawnGroundVfx(GameObject prefab, Vector3 point, Vector3 moveDelta, ref float nextTime)
    {
        if (prefab == null || Time.time < nextTime) return;

        nextTime = Time.time + _groundVfxCooldown;

        Vector3 forward = moveDelta;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = transform.forward;

        // TODO : 오브젝트 풀링 적용
        Instantiate(prefab, FindGroundPoint(point), Quaternion.LookRotation(forward.normalized, Vector3.up));
    }

    // 지형이 평평하지 않으므로 실제 지면을 찾아 그 위에 놓는다. 자기 몸 콜라이더는 건너뛴다
    private Vector3 FindGroundPoint(Vector3 point)
    {
        const float probeHeight = 10f;
        Vector3 origin = new Vector3(point.x, _groundY + probeHeight, point.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, probeHeight * 2f, _groundMask, QueryTriggerInteraction.Ignore);

        float bestDistance = float.MaxValue;
        Vector3 result = new Vector3(point.x, _groundY, point.z);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _groundHits[i];
            if (hit.collider.transform.IsChildOf(_owner)) continue;
            if (hit.distance >= bestDistance) continue;

            bestDistance = hit.distance;
            result = hit.point;
        }

        return result;
    }

    // target : 공격 대상 (매 솟아오르기마다 그 순간의 위치를 노린다)
    public void BeginCombo(Transform target, int damage)
    {
        StopRoutine();

        _damage = damage;
        _routine = StartCoroutine(Combo(target));
    }

    // 등장 연출(SandWormIntroCutscene)이 머리를 직접 움직이기 시작한다. 공격은 하지 않고 IsBusy로 둔다.
    // groundY : 등장 구멍의 지면 높이 (머리가 이 높이를 지날 때 땅 뚫기 VFX·효과음이 난다)
    // bodyUp : 수직으로 솟아오르는 동안 쓸 몸통의 등 방향. Worm의 기본 up(월드 위쪽)과 진행 방향이 겹치면 마디가 비틀리므로 수평 방향을 준다
    public void BeginIntro(float groundY, Vector3 bodyUp)
    {
        StopRoutine();
        HideIndicators();
        IsExposed = false;
        IsBusy = true;
        _groundY = groundY;

        if (bodyUp.sqrMagnitude > 0.0001f)
        {
            _worm.up = bodyUp.normalized;
        }
    }

    // 등장 연출 중 매 프레임 머리 이동 목표를 옮긴다 (몸통은 Worm이 따라오게 한다)
    public void SetIntroHeadPosition(Vector3 position)
    {
        SetHeadPosition(position);
    }

    // 등장 연출에서 머리를 내밀고 포효하는 순간
    public void PlayIntroRoar()
    {
        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayExpose();
        }
    }

    // 등장 연출을 마치고 공격 흐름으로 돌려준다
    public void EndIntro()
    {
        _worm.up = _wormUp;
        IsBusy = false;
    }

    // 스턴·사망 등으로 공격이 끊기면 판정을 멈추고 지금 위치에서 바로 땅속으로 파고든다
    public void Abort()
    {
        StopRoutine();
        HideIndicators();
        IsExposed = false;
        _routine = StartCoroutine(DiveAway());
    }

    // 사망 연출 : 땅속으로 들어갔다가 → 죽은 자리에서 몸통 일부를 수직으로 내밀고 → 꿈틀거리다 → 옆으로 쓰러진다.
    // viewer : 쓰러지는 방향을 정하는 기준 (보통 플레이어). 이 방향에서 잘 보이도록 시선과 직각으로 쓰러진다.
    // 반환값 : 연출 전체 길이(초). 사망 페이드는 이 시간이 지난 뒤 시작해야 한다
    public float PlayDeath(Transform viewer)
    {
        StopRoutine();
        HideIndicators();
        IsExposed = false;
        IsBusy = true;

        _routine = StartCoroutine(DeathRoutine(viewer));

        return _deathDiveDuration + _deathTunnelDuration + _deathRiseDuration
            + _deathWriggleDuration + _deathFallDuration + DeathSettleDuration;
    }

    private const float DeathSettleDuration = 0.4f; // 쓰러진 뒤 살짝 튕겼다 가라앉는 시간
    private const float DeathRiseMargin = 8f;       // 솟아오르기 시작 깊이에 더하는 여유. 지면 위 몸통이 곧게 서도록 아래에서부터 곧게 올라온다

    private IEnumerator DeathRoutine(Transform viewer)
    {
        // 죽은 자리 바로 아래 지면을 구멍(회전축)으로 삼는다
        Vector3 hole = FindGroundPoint(_headBone.position);
        _groundY = hole.y;

        Vector3 toViewer = viewer != null ? viewer.position - hole : -transform.forward;
        toViewer.y = 0f;
        toViewer = toViewer.sqrMagnitude > 0.01f ? toViewer.normalized : -transform.forward;
        Vector3 side = Vector3.Cross(Vector3.up, toViewer);
        // 플레이어 시선과 직각인 쪽(좌·우 중 하나)으로 쓰러진다
        Vector3 fallDir = Random.value < 0.5f ? side : -side;

        // 몸이 수직으로 서면 Worm이 쓰는 월드 위쪽(up)과 진행 방향이 겹쳐 마디가 비틀린다.
        // 솟아오르는 동안 등이 쓰러질 반대쪽을 보게 해 두면, 그대로 넘어갔을 때 등이 위를 향한다
        _worm.up = -fallDir;

        float riseHeight = _bodyLength * _deathRiseRatio;

        // 1. 플레이어 반대쪽으로 파고들어 지면 위 몸통을 모두 땅속으로 끌고 들어간다
        Vector3 diveEnd = hole - toViewer * 12f + Vector3.down * 20f;
        yield return MoveHeadOverTime(diveEnd, _deathDiveDuration, EaseInOut);

        // 2. 땅속에서 구멍 바로 아래, 지면 위로 내밀 길이보다 깊은 곳으로 돌아간다
        Vector3 riseStart = hole + Vector3.down * (riseHeight + DeathRiseMargin);
        yield return MoveHeadOverTime(riseStart, _deathTunnelDuration, EaseInOut);

        // 3. 수직으로 솟아오른다 (위로 갈수록 느려진다). 솟아오르며 포효한다
        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayDeathRise();
        }

        Vector3 top = hole + Vector3.up * riseHeight;
        yield return MoveHeadOverTime(top, _deathRiseDuration, EaseOut);

        // 4. 꿈틀거린다. 좌우로 크게, 앞뒤·위아래로 작게 흔들리며 점점 잦아든다
        Vector3 wriggleOffset = Vector3.zero;
        for (float elapsed = 0f; elapsed < _deathWriggleDuration; elapsed += Time.deltaTime)
        {
            float phase = elapsed * _deathWriggleSpeed * Mathf.PI * 2f;
            float fade = 1f - 0.6f * (elapsed / _deathWriggleDuration);
            // 시작 순간에 튀지 않도록 처음 0.2초 동안 폭을 키운다
            float ramp = Mathf.Clamp01(elapsed / 0.2f);

            wriggleOffset = (side * Mathf.Sin(phase)
                + toViewer * (Mathf.Sin(phase * 1.37f + 1.1f) * 0.5f)
                + Vector3.up * (Mathf.Sin(phase * 2f) * 0.3f)) * (_deathWriggleAmount * fade * ramp);

            SetHeadPosition(top + wriggleOffset);
            yield return null;
        }

        // 5. 구멍을 축으로 옆으로 쓰러진다. 나무가 넘어가듯 처음엔 느리고 점점 빨라진다.
        //    Worm은 머리만 끌고 다니고 나머지 마디는 앞 마디를 따라오기만 하므로, 머리만 눕히면 몸통이 공중에 아치로 남는다.
        //    그래서 쓰러지는 동안에는 Worm을 끄고 지면 위 마디를 직접 배치한다
        yield return FallOver(hole, fallDir);

        _routine = null;
    }

    private IEnumerator FallOver(Vector3 hole, Vector3 fallDir)
    {
        Transform[] tail = _worm.tail;

        // 머리 쪽부터 세어 처음으로 지면 아래에 있는 마디 앞까지가 쓰러질 몸통
        int count = tail.Length;
        for (int i = 0; i < tail.Length; i++)
        {
            if (tail[i].position.y < _groundY)
            {
                count = i;
                break;
            }
        }

        if (count == 0) yield break;

        _worm.enabled = false;

        // 각 마디의 구멍으로부터의 몸 길이(구멍 쪽 마디부터 머리 쪽으로 누적)와 시작 위치
        float[] lengths = new float[count];
        Vector3[] from = new Vector3[count];
        Vector3[] to = new Vector3[count];

        lengths[count - 1] = Mathf.Max(0f, tail[count - 1].position.y - _groundY);
        for (int i = count - 2; i >= 0; i--)
        {
            lengths[i] = lengths[i + 1] + Vector3.Distance(tail[i].position, tail[i + 1].position);
        }

        for (int i = 0; i < count; i++)
        {
            from[i] = tail[i].position;
        }

        // 지면 쪽 몸통부터 차례로 무너진다 : '무너진 앞쪽(front)'이 구멍에서 머리 쪽으로 올라가며 그 아래를 눕힌다.
        // 아직 무너지지 않은 위쪽은 서 있다가 점점 기울고, 머리는 맨 마지막에 떨어진다
        float bodyLength = lengths[0];
        float frontEnd = bodyLength + CollapseBendLength; // 머리까지 다 눕는 front 위치
        Vector3 side = Vector3.Cross(Vector3.up, fallDir);
        float meanderPhase = Random.Range(0f, Mathf.PI * 2f);
        bool midImpactSpawned = false;

        // 마디가 땅에 닿는 소리 : 구멍 쪽 마디부터 차례로 닿는다 (구멍 근처 휘어지는 부분은 내려앉지 않으므로 건너뛴다)
        int nextLandIndex = count - 1;
        while (nextLandIndex > 0 && lengths[nextLandIndex] < DeathBendLength) nextLandIndex--;
        float nextThudTime = 0f;

        for (float elapsed = Time.deltaTime; elapsed < _deathFallDuration; elapsed += Time.deltaTime)
        {
            float u = elapsed / _deathFallDuration;
            // 처음엔 천천히 무너지다 위로 갈수록 빨라져 머리가 털썩 떨어진다
            float front = frontEnd * Mathf.Pow(u, 1.5f);
            float lean = CollapseMaxLean * u * u;
            LayCollapse(hole, fallDir, side, front, lean, meanderPhase, 0f, lengths, to);

            // 꿈틀거리던 마지막 자세에서 자연스럽게 이어지도록 처음 15% 동안 섞는다
            float blend = Mathf.SmoothStep(0f, 1f, u / 0.15f);
            for (int i = 0; i < count; i++)
            {
                tail[i].position = Vector3.Lerp(from[i], to[i], blend);
            }

            OrientBody(count, fallDir);

            // 몸통 중간이 땅에 닿는 순간 흙먼지
            if (!midImpactSpawned && front >= bodyLength * 0.5f)
            {
                midImpactSpawned = true;
                SpawnDeathImpactVfx(to[MidIndex(lengths, bodyLength * 0.5f)], fallDir);
            }

            // 새로 땅에 닿은 마디마다 '쿠'. 무너지는 속도가 빨라질수록 잦아져 '쿠쿠구구구' 하고 굴러간다.
            // 한 프레임에 여러 마디가 닿거나 너무 촘촘하면 최소 간격으로 묶는다. 머리(0번)는 마지막 '궁'이 맡는다
            bool landed = false;
            while (nextLandIndex > 0 && lengths[nextLandIndex] <= front - CollapseBendLength * 0.6f)
            {
                landed = true;
                nextLandIndex--;
            }

            if (landed && Time.time >= nextThudTime)
            {
                nextThudTime = Time.time + CollapseThudMinInterval;
                _deathCollapseShake.Play(to[nextLandIndex]);

                if (_sfxFeedback != null)
                {
                    _sfxFeedback.PlayDeathCollapseThud();
                }
            }

            yield return null;
        }

        // 6. 마지막으로 머리가 땅에 부딪히는 순간 흙먼지와 '궁', 살짝 튕겼다 가라앉는다
        LayCollapse(hole, fallDir, side, frontEnd, CollapseMaxLean, meanderPhase, 0f, lengths, to);
        SpawnDeathImpactVfx(to[0], fallDir);
        _deathImpactShake.Play(to[0]);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayDeathCollapseImpact();
        }

        for (float elapsed = 0f; elapsed < DeathSettleDuration; elapsed += Time.deltaTime)
        {
            float u = elapsed / DeathSettleDuration;
            LayCollapse(hole, fallDir, side, frontEnd, CollapseMaxLean, meanderPhase, Mathf.Sin(u * Mathf.PI) * 0.8f * (1f - u), lengths, to);
            ApplyBody(to, count, fallDir);
            yield return null;
        }

        LayCollapse(hole, fallDir, side, frontEnd, CollapseMaxLean, meanderPhase, 0f, lengths, to);
        ApplyBody(to, count, fallDir);
    }

    // 구멍으로부터 몸 길이가 length에 가장 가까운 마디
    private static int MidIndex(float[] lengths, float length)
    {
        int best = 0;
        for (int i = 1; i < lengths.Length; i++)
        {
            if (Mathf.Abs(lengths[i] - length) < Mathf.Abs(lengths[best] - length)) best = i;
        }

        return best;
    }

    // 무너지는 도중의 자세를 계산한다. 몸을 구멍부터 머리 쪽으로 따라가며 방향을 이어 붙인다.
    //  - front보다 아래(구멍 쪽)는 누워 있고, 위는 lean만큼 기운 채 서 있다. 그 사이(CollapseBendLength)는 둥글게 휜다
    //  - 누운 부분은 진행 방향이 좌우로 흔들려(CollapseMeander) 구불구불하게 놓인다
    //  - 구멍 근처(DeathBendLength)는 땅에서 곧게 나와 둥글게 휘어지며, 지면을 뚫지 않도록 지면 위(몸통 반지름)로 올린다
    // lengths : 각 마디의 구멍으로부터의 몸 길이 (인덱스가 작을수록 머리 쪽, 값이 크다)
    private void LayCollapse(Vector3 hole, Vector3 fallDir, Vector3 side, float front, float leanDeg, float meanderPhase, float lift, float[] lengths, Vector3[] result)
    {
        const float step = 0.5f;
        Vector3 point = hole;
        float walked = 0f;
        int index = lengths.Length - 1;

        while (index >= 0)
        {
            float holeBend = Smooth01(walked / DeathBendLength);
            float fallen = 1f - Smooth01((walked - (front - CollapseBendLength)) / CollapseBendLength);
            float angleDeg = Mathf.Lerp(leanDeg, 90f, fallen) * holeBend;
            float angle = angleDeg * Mathf.Deg2Rad;

            // 좌우로 구불구불 : 몸 길이를 따라 진행 방향이 사인 곡선으로 흔들린다
            float meander = CollapseMeanderAngle * Mathf.Deg2Rad * holeBend
                * Mathf.Sin(walked / CollapseMeanderWavelength * Mathf.PI * 2f + meanderPhase);
            Vector3 horizontal = fallDir * Mathf.Cos(meander) + side * Mathf.Sin(meander);
            Vector3 dir = Vector3.up * Mathf.Cos(angle) + horizontal * Mathf.Sin(angle);
            float next = walked + step;

            while (index >= 0 && lengths[index] <= next)
            {
                Vector3 p = point + dir * (lengths[index] - walked);
                float floor = FindGroundPoint(p).y + _deathRestHeight * Smooth01(lengths[index] / DeathBendLength);
                // 거의 누운 부분은 지형 높이에 맞춰 내려놓는다. 구멍 근처 휘어짐 때문에 몸통이 떠 있지 않도록
                float lay = Smooth01((angleDeg - 60f) / 30f);
                p.y = Mathf.Lerp(Mathf.Max(p.y, floor), floor, lay) + lift;
                result[index] = p;
                index--;
            }

            point += dir * step;
            walked = next;
        }
    }

    private static float Smooth01(float t) => Mathf.SmoothStep(0f, 1f, t);

    private void ApplyBody(Vector3[] positions, int count, Vector3 fallDir)
    {
        for (int i = 0; i < count; i++)
        {
            _worm.tail[i].position = positions[i];
        }

        OrientBody(count, fallDir);
    }

    // Worm이 하던 것처럼 각 마디가 앞 마디(머리 쪽)를 바라보게 한다. 지면 아래 첫 마디까지 포함해 이음매가 꺾이지 않게 한다.
    // 등 방향 : 서 있을 때는 쓰러지는 반대쪽, 누우면 위쪽을 향해 몸이 비틀리지 않는다.
    // 구불구불하게 누운 마디는 진행 방향이 제각각이라, 마디마다 그 수평 진행 방향을 기준으로 등 방향을 잡는다
    private void OrientBody(int count, Vector3 fallDir)
    {
        Transform[] tail = _worm.tail;
        int last = Mathf.Min(count, tail.Length - 1);
        Vector3 fallAxis = Vector3.Cross(Vector3.up, fallDir);

        for (int i = 1; i <= last; i++)
        {
            Vector3 forward = tail[i - 1].position - tail[i].position;
            Vector3 horizontal = new Vector3(forward.x, 0f, forward.z);
            // 거의 수직으로 서 있으면 수평 진행 방향이 없으므로 쓰러지는 방향 기준으로 정한다
            Vector3 axis = horizontal.sqrMagnitude > 0.01f * forward.sqrMagnitude
                ? Vector3.Cross(Vector3.up, horizontal)
                : fallAxis;
            // 꿈틀거리던 자세에서 뒤로 살짝 기운 마디는 축이 반대로 나와 몸이 뒤집히므로 쓰러지는 방향 쪽으로 맞춘다
            if (Vector3.Dot(axis, fallAxis) < 0f)
            {
                axis = -axis;
            }

            Vector3 back = Vector3.Cross(forward, axis);
            tail[i].LookAt(tail[i - 1], back.sqrMagnitude > 1e-6f ? back : Vector3.up);
        }
    }

    private const float DeathBendLength = 5f; // 쓰러질 때 구멍 근처에서 몸통이 둥글게 휘어지는 구간 길이(m)
    private const float CollapseBendLength = 4f; // 무너진 부분과 서 있는 부분 사이가 둥글게 휘어지는 길이(m)
    private const float CollapseMaxLean = 40f; // 무너지는 동안 아직 서 있는 위쪽이 쓰러지는 쪽으로 기우는 최대 각도
    private const float CollapseMeanderAngle = 30f; // 누운 몸통이 좌우로 구불거리는 최대 각도
    private const float CollapseMeanderWavelength = 14f; // 구불거림 한 번(좌→우→좌)의 몸 길이(m)
    private const float CollapseThudMinInterval = 0.07f; // 마디가 땅에 닿는 소리 사이 최소 간격(초)

    private void SpawnDeathImpactVfx(Vector3 point, Vector3 forward)
    {
        if (_deathImpactVfxPrefab == null) return;

        // TODO : 오브젝트 풀링 적용
        Instantiate(_deathImpactVfxPrefab, FindGroundPoint(point), Quaternion.LookRotation(forward, Vector3.up));
    }

    // duration 동안 ease 곡선을 따라 destination까지 이동한다 (사망 연출처럼 시간이 정해진 이동용)
    private IEnumerator MoveHeadOverTime(Vector3 destination, float duration, System.Func<float, float> ease)
    {
        Vector3 from = _head.position;

        for (float elapsed = Time.deltaTime; elapsed < duration; elapsed += Time.deltaTime)
        {
            SetHeadPosition(Vector3.LerpUnclamped(from, destination, ease(elapsed / duration)));
            yield return null;
        }

        SetHeadPosition(destination);
    }

    private static float EaseInOut(float t) => t * t * (3f - 2f * t);
    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    private void StopRoutine()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    private IEnumerator Combo(Transform target)
    {
        IsBusy = true;

        int strikes = Random.Range(_minStrikes, _maxStrikes + 1);
        Vector3 lastDir = transform.forward;

        for (int i = 0; i < strikes; i++)
        {
            if (target == null) break;

            // 첫 번째는 바로 경고를 띄우고, 이후에는 박힌 뒤 _strikeInterval만큼 땅속을 이동한 다음 경고를 띄운다
            float interval = i == 0 ? 0f : _strikeInterval;
            yield return Strike(target, interval, lastDir, dir => lastDir = dir);
        }

        // 꼬리까지 구멍을 다 빠져나가도록 몸 길이만큼 더 파고든 뒤 노출 위치로 이동
        Vector3 diveEnd = _head.position + lastDir * _bodyLength + Vector3.down * _burrowDepth * 0.5f;
        yield return MoveHead(diveEnd, _undergroundSpeed);

        if (target != null)
        {
            yield return Expose(target);
        }

        IsBusy = false;
        _routine = null;
    }

    // 솟아오르기 1회. onDirection : 이번에 진행한 수평 방향 (다음 단계에서 이어서 파고들 방향)
    // interval : 경고를 띄우기 전에 땅속에서 이동하는 시간. 직전 진행 방향(prevDir)으로 계속 파고든다
    private IEnumerator Strike(Transform targetTransform, float interval, Vector3 prevDir, System.Action<Vector3> onDirection)
    {
        _hitTargets.Clear();

        // 0. 경고 전 구간 : 직전 방향으로 계속 이동만 한다 (머리가 멈추면 땅 위에 남은 몸통이 공중에서 멈춘다).
        //    도착할 일이 없도록 충분히 먼 지점을 향해 감속하며 나아간다
        Vector3 farAhead = _head.position + (prevDir + Vector3.down * 0.3f).normalized * 1000f;
        float intervalEnd = Time.time + interval;
        while (Time.time < intervalEnd)
        {
            StepHeadToward(farAhead, Mathf.Max(_undergroundSpeed * 0.5f, _minUndergroundSpeed));
            yield return null;
        }

        // 경고가 뜨는 순간의 대상 위치를 목표로 고정한다 (이후 움직이면 피할 수 있다)
        Vector3 target = targetTransform.position;
        _groundY = target.y;

        Vector3 dir = target - _head.position;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
        onDirection(dir);

        // 2차 베지어 궤적 : 땅속 시작점 → 위로 솟구침 → 앞쪽 땅속 끝점
        Vector3 start = target - dir * _riseLean + Vector3.down * _burrowDepth;
        Vector3 end = target + dir * _arcSpan + Vector3.down * _burrowDepth;
        Vector3 control = target + dir * (_arcSpan * 0.35f) + Vector3.up * (_emergeHeight * 2f + _burrowDepth);

        // 궤적이 지면을 지나는 두 시점 (올라올 때·박힐 때)과 최고점, 솟아오르는 위치에 경고를 띄운다
        SolveGroundCrossings(start.y, control.y, end.y, _groundY, out float tEmerge, out float tDive);
        float tApex = SolveApex(start.y, control.y, end.y);
        Vector3 emergePoint = FlattenToGround(Bezier(start, control, end, tEmerge));

        ShowIndicator(ref _emergeIndicator, emergePoint);

        // 1. 경고 시간이 다 차는 순간 시작점에 도착하도록 속도를 맞춰 땅속으로 이동한다 (도착 후 대기 없음)
        float telegraphStart = Time.time;
        yield return MoveHeadTimed(start, telegraphStart + _telegraphDuration,
            () => SetIndicatorProgress(_emergeIndicator, (Time.time - telegraphStart) / _telegraphDuration));

        // 2. 최고점까지 솟아오른다. 머리가 지면 위에 있는 동안 피해 판정
        // 머리는 이미 start에 있으므로 t = 0인 프레임을 건너뛴다 (그 프레임에 머리가 멈춰 보이지 않도록)
        for (float t = Time.deltaTime / _emergeDuration; t < tApex; t += Time.deltaTime / _emergeDuration)
        {
            SetHeadPosition(Bezier(start, control, end, t));

            if (t >= tEmerge)
            {
                HideIndicator(_emergeIndicator);
            }

            if (_head.position.y > _groundY)
            {
                DealDamage();
            }

            yield return null;
        }

        Vector3 apex = Bezier(start, control, end, tApex);
        SetHeadPosition(apex);
        HideIndicator(_emergeIndicator);

        // 3. 최고점에 도달한 순간의 플레이어 위치로 내리꽂는다.
        //    낙하 시간은 원래 궤적에서 최고점 → 지면까지 걸리던 시간과 같게 해 떨어지는 속도감을 유지한다
        Vector3 divePoint = targetTransform != null
            ? targetTransform.position
            : FlattenToGround(Bezier(start, control, end, tDive));
        Vector3 apexForward = BezierTangent(start, control, end, tApex);
        float fallDuration = Mathf.Max(0.2f, (tDive - tApex) * _emergeDuration);

        yield return DiveAt(apex, apexForward, divePoint, fallDuration, onDirection);

        HideIndicator(_diveIndicator);
    }

    // 최고점(apex)에서 divePoint로 떨어져 땅에 박히고, 그대로 _burrowDepth 깊이까지 파고든다.
    // 수평 경로는 최고점의 진행 방향(apexForward)을 이어받아 휘어지며 divePoint에 닿는 2차 베지어이고,
    // 높이는 최고점에서 멈췄다가 점점 빨라지는 포물선(낙하)이다
    private IEnumerator DiveAt(Vector3 apex, Vector3 apexForward, Vector3 divePoint, float fallDuration, System.Action<Vector3> onDirection)
    {
        // 너무 먼 곳으로 날아가지 않도록 최고점에서의 수평 거리를 제한한다
        Vector3 apexFlat = new Vector3(apex.x, 0f, apex.z);
        Vector3 diveFlat = new Vector3(divePoint.x, 0f, divePoint.z);
        Vector3 toDive = diveFlat - apexFlat;
        if (toDive.magnitude > _diveMaxDistance)
        {
            diveFlat = apexFlat + toDive.normalized * _diveMaxDistance;
            toDive = diveFlat - apexFlat;
        }

        _groundY = divePoint.y;
        divePoint = new Vector3(diveFlat.x, _groundY, diveFlat.z);

        // 진행 방향을 이어받는 정도 : 플레이어가 앞쪽에 있을수록 크게 휘어 들어가고, 뒤쪽이면 곧장 방향을 튼다
        apexForward.y = 0f;
        apexForward = apexForward.sqrMagnitude > 0.0001f ? apexForward.normalized : transform.forward;
        float lead = Mathf.Clamp(Vector3.Dot(toDive, apexForward), 0f, toDive.magnitude) * 0.5f;
        Vector3 controlFlat = apexFlat + apexForward * lead;

        // 지면 아래로 파고드는 방향 (divePoint에서의 진행 방향). 다음 솟아오르기·잠수가 이 방향을 이어받는다
        Vector3 exitVelocity = 2f * (diveFlat - controlFlat); // 수평 베지어의 s = 1에서의 미분
        Vector3 exitDir = exitVelocity.sqrMagnitude > 0.0001f ? exitVelocity.normalized : apexForward;
        onDirection(exitDir);

        ShowIndicator(ref _diveIndicator, divePoint);

        // y(s) = apex.y - h·s² : s = 1에서 지면, sEnd에서 _burrowDepth만큼 아래
        float height = Mathf.Max(apex.y - _groundY, 1f);
        float sEnd = Mathf.Sqrt(1f + _burrowDepth / height);

        for (float s = Time.deltaTime / fallDuration; s < sEnd; s += Time.deltaTime / fallDuration)
        {
            Vector3 flat = s <= 1f
                ? Bezier(apexFlat, controlFlat, diveFlat, s)
                : diveFlat + exitVelocity * (s - 1f);
            SetHeadPosition(new Vector3(flat.x, apex.y - height * s * s, flat.z));

            SetIndicatorProgress(_diveIndicator, s);

            if (_head.position.y > _groundY)
            {
                DealDamage();
            }

            yield return null;
        }

        Vector3 last = diveFlat + exitVelocity * (sEnd - 1f);
        SetHeadPosition(new Vector3(last.x, apex.y - height * sEnd * sEnd, last.z));
    }

    // 플레이어에서 조금 떨어진 곳에서 머리만 내밀고 버틴다 (공격 기회)
    private IEnumerator Expose(Transform target)
    {
        _hitTargets.Clear();
        _groundY = target.position.y;

        // 지금 웜이 있는 쪽에서 플레이어를 바라보는 위치에 나온다
        Vector3 away = _head.position - target.position;
        away.y = 0f;
        away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;

        Vector3 exposePoint = target.position + away * _exposeDistance;
        exposePoint.y = _groundY;
        Vector3 toPlayer = -away;

        // 완전히 수직으로 올라오면 몸통이 비틀리므로 플레이어 반대쪽 아래에서 비스듬히 올라온다
        Vector3 below = exposePoint - toPlayer * _riseLean + Vector3.down * _burrowDepth;
        Vector3 top = exposePoint + toPlayer * (_riseLean * 0.5f) + Vector3.up * _exposeHeight;

        ShowIndicator(ref _emergeIndicator, exposePoint);
        float telegraphStart = Time.time;
        yield return MoveHeadTimed(below, telegraphStart + _exposeTelegraphDuration,
            () => SetIndicatorProgress(_emergeIndicator, (Time.time - telegraphStart) / _exposeTelegraphDuration));

        HideIndicator(_emergeIndicator);
        yield return MoveHead(top, _exposeRiseSpeed);

        // 머리를 내밀고 좌우로 흔들며 버틴다
        IsExposed = true;

        // 머리를 다 내민 순간 포효한다 (공격 기회가 열렸다는 신호)
        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayExpose();
        }
        Vector3 side = Vector3.Cross(Vector3.up, toPlayer);
        for (float elapsed = 0f; elapsed < _exposeDuration; elapsed += Time.deltaTime)
        {
            SetHeadPosition(top + side * (Mathf.Sin(elapsed * _exposeSwaySpeed * Mathf.PI * 2f) * _exposeSwayAmount));
            yield return null;
        }

        IsExposed = false;

        // 왔던 쪽으로 다시 파고든다
        ShowIndicator(ref _diveIndicator, exposePoint);
        SetIndicatorProgress(_diveIndicator, 1f);
        Vector3 diveEnd = exposePoint - toPlayer * _bodyLength + Vector3.down * (_burrowDepth + _emergeHeight);
        yield return MoveHead(below, _exposeRiseSpeed);
        HideIndicator(_diveIndicator);
        yield return MoveHead(diveEnd, _undergroundSpeed);
    }

    private IEnumerator DiveAway()
    {
        Vector3 dir = _head.forward;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;

        Vector3 diveEnd = _head.position + dir * _bodyLength + Vector3.down * (_burrowDepth + _emergeHeight);
        yield return MoveHead(diveEnd, _undergroundSpeed);

        IsBusy = false;
        _routine = null;
    }

    // 목표 속도까지 가속도 제한을 두고 바꿔 가며 destination까지 이동한다
    private IEnumerator MoveHead(Vector3 destination, float speed)
    {
        while ((_head.position - destination).sqrMagnitude > 0.01f)
        {
            StepHeadToward(destination, speed);
            yield return null;
        }
    }

    // arriveTime에 destination에 도착하도록 매 프레임 속도를 다시 계산하며 이동한다.
    // 일찍 도착해서 멈춰 기다리는 일이 없도록 남은 거리 ÷ 남은 시간으로 속도를 맞춘다
    private IEnumerator MoveHeadTimed(Vector3 destination, float arriveTime, System.Action onTick)
    {
        while ((_head.position - destination).sqrMagnitude > 0.01f)
        {
            float remainTime = arriveTime - Time.time;
            float remainDistance = Vector3.Distance(_head.position, destination);
            float desired = remainTime > 0.05f
                ? remainDistance / remainTime
                : Mathf.Max(_undergroundSpeed, _headSpeed); // 시간이 지났으면 서둘러 도착한다

            StepHeadToward(destination, desired);
            onTick?.Invoke();
            yield return null;
        }

        // 가속도 제한 때문에 일찍 도착했다면 그 자리에서 아래로 내려갔다가 시간에 맞춰 다시 올라온다.
        // 땅속이라 보이지 않고, 머리가 멈추지 않으므로 땅 위에 남은 몸통도 계속 움직인다
        float early = arriveTime - Time.time;
        if (early > 0.05f)
        {
            float dipDepth = _minUndergroundSpeed * early * 0.5f;
            for (float elapsed = Time.deltaTime; elapsed < early; elapsed += Time.deltaTime)
            {
                float f = elapsed / early;
                SetHeadPosition(destination + Vector3.down * (dipDepth * (1f - Mathf.Abs(2f * f - 1f))));
                onTick?.Invoke();
                yield return null;
            }

            SetHeadPosition(destination);
        }

        onTick?.Invoke();
    }

    // 한 프레임 이동. 속도는 _speedChangeRate로 서서히 바뀌고, 땅속에서는 최저 속도 아래로 떨어지지 않는다
    private void StepHeadToward(Vector3 destination, float desiredSpeed)
    {
        float speed = Mathf.MoveTowards(_headSpeed, desiredSpeed, _speedChangeRate * Time.deltaTime);
        if (_head.position.y < _groundY)
        {
            speed = Mathf.Max(speed, _minUndergroundSpeed);
        }

        Vector3 previous = _head.position;
        _head.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);
        _headSpeed = speed;
    }

    // 궤적을 직접 지정할 때. 다음 이동이 이어받을 수 있도록 실제 속도를 기록한다
    private void SetHeadPosition(Vector3 position)
    {
        if (Time.deltaTime > 0f)
        {
            _headSpeed = Vector3.Distance(_head.position, position) / Time.deltaTime;
        }

        _head.position = position;
    }

    // 머리 주변의 대상에게 솟아오르기 1회당 한 번씩만 피해를 준다
    private void DealDamage()
    {
        DamageableFinder.OverlapSphere(_head.position, _hitRadius, _targetMask, _owner, _hitBuffer);

        foreach (var hit in _hitBuffer)
        {
            if (!_hitTargets.Add(hit.Target))
            {
                continue;
            }

            Vector3 hitDirection = (hit.Collider.transform.position - _head.position).normalized;
            hit.Target.TakeDamage(new DamageInfo(_damage, attacker: gameObject, hitPoint: _head.position,
                hitDirection: hitDirection));
        }
    }

    // 경고 표시는 몬스터를 따라가지 않도록 씬 루트에 만들어 재사용한다
    private void ShowIndicator(ref CircleAoEIndicator indicator, Vector3 point)
    {
        if (_indicatorPrefab == null) return;

        if (indicator == null)
        {
            indicator = Instantiate(_indicatorPrefab);
            indicator.name = $"{name}_BurrowIndicator";
            indicator.gameObject.SetActive(false);
        }

        indicator.Show(point, _hitRadius);
    }

    private static void SetIndicatorProgress(CircleAoEIndicator indicator, float progress)
    {
        if (indicator != null && indicator.IsShowing)
        {
            indicator.SetProgress(Mathf.Clamp01(progress));
        }
    }

    private static void HideIndicator(CircleAoEIndicator indicator)
    {
        if (indicator != null)
        {
            indicator.Hide();
        }
    }

    private void HideIndicators()
    {
        HideIndicator(_emergeIndicator);
        HideIndicator(_diveIndicator);
    }

    private Vector3 FlattenToGround(Vector3 point)
    {
        point.y = _groundY;
        return point;
    }

    // 2차 베지어의 y가 groundY가 되는 두 t (올라올 때 tEmerge, 내려갈 때 tDive)
    private static void SolveGroundCrossings(float y0, float y1, float y2, float groundY, out float tEmerge, out float tDive)
    {
        // y(t) = (y0 - 2y1 + y2)t² + 2(y1 - y0)t + y0
        float a = y0 - 2f * y1 + y2;
        float b = 2f * (y1 - y0);
        float c = y0 - groundY;
        float disc = b * b - 4f * a * c;

        if (Mathf.Abs(a) < 0.0001f || disc < 0f)
        {
            tEmerge = 0.25f;
            tDive = 0.75f;
            return;
        }

        float sqrt = Mathf.Sqrt(disc);
        float r1 = (-b + sqrt) / (2f * a);
        float r2 = (-b - sqrt) / (2f * a);
        tEmerge = Mathf.Clamp01(Mathf.Min(r1, r2));
        tDive = Mathf.Clamp01(Mathf.Max(r1, r2));
    }

    private static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }

    // 2차 베지어의 t에서의 진행 방향(미분)
    private static Vector3 BezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        return 2f * (1f - t) * (p1 - p0) + 2f * t * (p2 - p1);
    }

    // 2차 베지어의 y가 가장 높은 t
    private static float SolveApex(float y0, float y1, float y2)
    {
        float a = y0 - 2f * y1 + y2;
        if (Mathf.Abs(a) < 0.0001f) return 0.5f;

        return Mathf.Clamp01((y0 - y1) / a);
    }

    private void OnDrawGizmosSelected()
    {
        if (_head == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(_head.position, _hitRadius);
    }
}
