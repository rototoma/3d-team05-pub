using System.Collections.Generic;
using UnityEngine;

public class Exp : MonoBehaviour, ISpawnable
{
    // 맵에 있는 모든 구슬. AttractAll에서 거리와 관계없이 끌어당길 때 쓴다.
    private static readonly List<Exp> ActiveOrbs = new List<Exp>();

    [SerializeField] private Transform _target;
    [SerializeField] private float _duration = 0.5f; // 끌려가기 시작해서 도착까지 걸리는 시간(초)
    [SerializeField] private int _amount = 0;
    [SerializeField] private float _range = 5f; // 이 거리 안에 들어오면 끌려가기 시작
    [SerializeField] private float _arcHeight = 2f; // 곡선 제어점 높이
    [SerializeField] private float _targetHeight = 1f; // 발밑이 아닌 몸통 쪽으로 들어가도록

    [Header("튀어나오기 연출")]
    [Tooltip("생성 위치에서 튀어나와 떨어질 때까지 걸리는 시간(초)")]
    [SerializeField] private float _popDuration = 0.35f;
    [Tooltip("튀어나오는 동안 올라가는 최대 높이(m). 몬스터 몸에 가려지지 않도록 몸 위로 솟게 한다")]
    [SerializeField] private float _popHeight = 1.2f;
    [Tooltip("튀어나와 떨어지는 수평 거리 범위(m). 방향은 무작위")]
    [SerializeField] private Vector2 _popDistanceRange = new Vector2(0.6f, 1.1f);
    [Tooltip("튀어나와 떨어지는 지점의 높이(m, 생성 위치 기준)")]
    [SerializeField] private float _popLandHeight = 0.3f;

    [Header("흡수 대기")]
    [Tooltip("생성 후 이 시간(초)이 지나야 플레이어에게 끌려가기 시작한다. 튀어나오기 시간보다 짧으면 튀어나오기가 끝난 뒤 끌려간다")]
    [SerializeField] private float _attractDelay = 0.5f;

    [Header("호버링")]
    [Tooltip("착지한 뒤 위아래로 떠오르는 폭(m). 착지 지점 기준 ±이 값만큼 움직인다. 0이면 호버링하지 않음")]
    [SerializeField] private float _hoverAmplitude = 0.12f;
    [Tooltip("1초에 위아래로 오가는 횟수")]
    [SerializeField] private float _hoverFrequency = 0.8f;

    [Header("효과음")]
    [Tooltip("플레이어에게 흡수될 때 재생할 효과음 키 (비워 두면 소리 없음)")]
    [SerializeField] private string _absorbSfxKey = "Item_Exp_Absorb";
    [Tooltip("흡수 효과음의 최저 음 높이. 매번 최저~최고 사이에서 무작위로 골라 같은 소리가 반복되는 느낌을 줄인다")]
    [SerializeField, Range(0.5f, 2f)] private float _absorbSfxMinPitch = 0.5f;
    [Tooltip("흡수 효과음의 최고 음 높이")]
    [SerializeField, Range(0.5f, 2f)] private float _absorbSfxMaxPitch = 0.8f;

    // 구슬 여러 개가 한꺼번에 흡수될 때 소리가 겹쳐 터지지 않도록 두는 최소 재생 간격(초)
    private const float AbsorbSfxInterval = 0.05f;
    private static float _lastAbsorbSfxTime = float.NegativeInfinity;

    private PlayerStatus _playerStatus;
    private Vector3 _start;
    private Vector3 _middle;
    private float _t = 0f;
    private bool _isAttracted = false;
    private bool _ignoreRange = false; // true면 _range를 무시하고 거리와 관계없이 끌려간다

    private Vector3 _popStart;
    private Vector3 _popEnd;
    private float _elapsed = 0f; // 생성 후 지난 시간
    private bool _hasStarted; // Start에서 첫 초기화를 마쳤는지. 풀 재사용 시 OnSpawned가 다시 초기화한다
    private TrailRenderer _trail;

    private void Awake()
    {
        _trail = GetComponentInChildren<TrailRenderer>(true);
    }

    private void OnEnable()
    {
        ActiveOrbs.Add(this);
    }

    private void OnDisable()
    {
        ActiveOrbs.Remove(this);
    }

    private void Start()
    {
        Init();
        _hasStarted = true;
    }

    // 풀에서 다시 꺼낼 때 처음 생성된 것처럼 초기화한다. 처음 스폰될 때는 아직 Start 전이므로 Start가 초기화한다
    public void OnSpawned()
    {
        if (!_hasStarted) return;

        Init();
    }

    public void OnDespawned()
    {
    }

    private void Init()
    {
        _t = 0f;
        _isAttracted = false;
        _ignoreRange = false;
        _elapsed = 0f;

        // 재사용할 때 이전 위치에서 새 위치까지 꼬리가 그어지지 않도록 지운다
        if (_trail != null)
        {
            _trail.Clear();
        }

        _popStart = transform.position;

        Vector2 direction = Random.insideUnitCircle.normalized;
        float distance = Random.Range(_popDistanceRange.x, _popDistanceRange.y);
        _popEnd = _popStart + new Vector3(direction.x, 0f, direction.y) * distance + Vector3.up * _popLandHeight;

        if (PlayerManager.Instance == null)
        {
            Debug.LogError("PlayerManager의 Instance가 비어있습니다.");
            enabled = false;
            return;
        }

        _target = PlayerManager.Instance.Player;
        _playerStatus = _target.GetComponent<PlayerStatus>();
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;

        // 튀어나오는 중에는 끌려가지 않는다
        if (_elapsed < _popDuration)
        {
            UpdatePop(_elapsed / _popDuration);
            return;
        }

        if (!_isAttracted)
        {
            // 착지 지점을 기준으로 위아래로 둥둥 떠 있는다. 착지 순간(오프셋 0)부터 시작해 튀어나오기와 끊김 없이 이어진다
            transform.position = _popEnd + Vector3.up * GetHoverOffset(_elapsed - _popDuration);
        }

        if (_target == null) return;

        if (!_isAttracted)
        {
            if (_elapsed < _attractDelay) return;

            if (!_ignoreRange && Vector3.Distance(transform.position, _target.position) > _range)
            {
                return;
            }

            // 끌려가기 시작한 순간의 시작점과 제어점을 고정
            _start = transform.position;
            _middle = _start + Vector3.up * _arcHeight;
            _isAttracted = true;
        }

        Vector3 end = _target.position + Vector3.up * _targetHeight;

        _t += Time.deltaTime / _duration;

        if (_t >= 1f)
        {
            Absorb();
            return;
        }

        Vector3 a = Vector3.Lerp(_start, _middle, _t);
        Vector3 b = Vector3.Lerp(_middle, end, _t);

        transform.position = Vector3.Lerp(a, b, _t);
    }

    // 수평으로는 감속하며 이동하고, 높이는 포물선으로 솟았다가 착지 지점으로 내려온다
    private void UpdatePop(float progress)
    {
        float horizontal = 1f - (1f - progress) * (1f - progress);
        Vector3 position = Vector3.Lerp(_popStart, _popEnd, horizontal);
        position.y = Mathf.Lerp(_popStart.y, _popEnd.y, progress) + 4f * _popHeight * progress * (1f - progress);

        transform.position = position;
    }

    private float GetHoverOffset(float hoverTime)
    {
        return _hoverAmplitude * Mathf.Sin(hoverTime * _hoverFrequency * 2f * Mathf.PI);
    }

    private void Absorb()
    {
        if (_playerStatus != null)
        {
            _playerStatus.AddExp(_amount);
        }

        PlayAbsorbSfx();
        // 풀에서 꺼냈으면 풀로 돌려보내고, 아니면(매니저가 없는 씬) 파괴한다
        ObjectSpawnManager.DespawnOrDestroy(gameObject);
    }

    private void PlayAbsorbSfx()
    {
        if (string.IsNullOrEmpty(_absorbSfxKey)) return;
        // 플레이를 다시 시작해 Time.time이 처음부터 세어지면(지난 기록보다 작으면) 막지 않는다
        float sinceLast = Time.time - _lastAbsorbSfxTime;
        if (sinceLast >= 0f && sinceLast < AbsorbSfxInterval) return;

        _lastAbsorbSfxTime = Time.time;
        float pitch = Random.Range(Mathf.Min(_absorbSfxMinPitch, _absorbSfxMaxPitch), Mathf.Max(_absorbSfxMinPitch, _absorbSfxMaxPitch));
        SoundManager.PlaySfx(_absorbSfxKey, pitch);
    }

    public void SetAmount(int amount)
    {
        _amount = amount;
    }

    /// <summary>
    /// 이 구슬을 거리와 관계없이 플레이어에게 끌어당긴다.
    /// 튀어나오기 연출과 흡수 대기 시간(_attractDelay)이 끝난 뒤부터 끌려간다.
    /// </summary>
    public void AttractFromAnywhere()
    {
        _ignoreRange = true;
    }

    /// <summary>
    /// 지금 맵에 있는 모든 경험치 구슬을 거리와 관계없이 플레이어에게 끌어당긴다.
    /// 포탈이 열릴 때(모든 웨이브 클리어) 호출한다.
    /// </summary>
    public static void AttractAll()
    {
        for (int i = 0; i < ActiveOrbs.Count; i++)
        {
            ActiveOrbs[i].AttractFromAnywhere();
        }
    }
}
