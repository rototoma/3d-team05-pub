using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 보스 패턴의 경고 알림(TelegraphStarted / TelegraphEnded)을 받아 원형 AoE 경고를 띄우고 거둔다.
/// 진행률은 매 프레임 BossAreaTelegraph.Progress를 그대로 넘긴다. 패턴이 애니메이터 재생 시간으로 진행률을 계산하므로,
/// 채움이 끝나는 순간과 판정 순간이 일치한다.
/// 경고 오브젝트는 보스를 따라 움직이지 않도록 씬 루트에 만들고 풀링한다.
/// 부채꼴(Angle 360 미만) 경고는 아직 지원하지 않아 표시하지 않는다.
/// 돌진 패턴(BossRushPattern)의 경고(RushTelegraphStarted / RushTelegraphEnded)는 직사각형 AoE 경고로 띄운다.
/// 매 프레임 BossRushTelegraph의 위치·방향·진행률을 그대로 넘기며, 패턴이 돌진 시작 후 갱신을 멈추므로 경고는 그 자리에 남는다.
/// </summary>
public class BossTelegraphVFX : MonoBehaviour
{
    private const float FullCircleAngle = 360f;

    [Header("Patterns")]
    [Tooltip("경고를 구독할 패턴들이 있는 오브젝트. 비워 두면 보스(BossController) 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Indicator")]
    [Tooltip("원형 경고 프리팹")]
    [SerializeField] private CircleAoEIndicator _circlePrefab;
    [Tooltip("풀에 미리 잡아 둘 개수")]
    [Min(0)]
    [SerializeField] private int _defaultCapacity = 3;
    [Tooltip("돌진 경고에 쓰는 직사각형 경고 프리팹. 비워 두면 돌진 경고를 표시하지 않는다")]
    [SerializeField] private RectangleAoEIndicator _rectanglePrefab;

    private readonly Dictionary<BossAreaTelegraph, CircleAoEIndicator> _activeIndicators = new Dictionary<BossAreaTelegraph, CircleAoEIndicator>();
    private readonly List<BossAreaTelegraph> _endedTelegraphs = new List<BossAreaTelegraph>();
    private readonly List<CircleAoEIndicator> _createdIndicators = new List<CircleAoEIndicator>(); // 페이드 중인 것까지 포함한 전체
    private readonly Dictionary<BossRushTelegraph, RectangleAoEIndicator> _activeRushIndicators = new Dictionary<BossRushTelegraph, RectangleAoEIndicator>();
    private readonly List<BossRushTelegraph> _endedRushTelegraphs = new List<BossRushTelegraph>();
    private readonly List<RectangleAoEIndicator> _createdRushIndicators = new List<RectangleAoEIndicator>(); // 페이드 중인 것까지 포함한 전체
    private BossPatternBase[] _patterns;
    private BossRushPattern[] _rushPatterns;
    private ObjectPool<CircleAoEIndicator> _pool;
    private ObjectPool<RectangleAoEIndicator> _rushPool;
    private bool _hasWarnedSector;

    private void Awake()
    {
        if (_circlePrefab == null)
        {
            Debug.LogError($"[{nameof(BossTelegraphVFX)}] Circle Prefab이 비어 있습니다.", this);
            enabled = false;
            return;
        }

        Transform root = _patternRoot;
        if (root == null)
        {
            BossController boss = GetComponentInParent<BossController>();
            root = boss != null ? boss.transform : transform;
        }

        _patterns = root.GetComponentsInChildren<BossPatternBase>(true);
        _pool = new ObjectPool<CircleAoEIndicator>(
            CreateIndicator,
            actionOnGet: null,
            actionOnRelease: null,
            actionOnDestroy: DestroyIndicator,
            collectionCheck: true,
            defaultCapacity: _defaultCapacity);

        _rushPatterns = root.GetComponentsInChildren<BossRushPattern>(true);
        if (_rectanglePrefab != null)
        {
            _rushPool = new ObjectPool<RectangleAoEIndicator>(
                CreateRushIndicator,
                actionOnGet: null,
                actionOnRelease: null,
                actionOnDestroy: DestroyRushIndicator,
                collectionCheck: true,
                defaultCapacity: 1);
        }
        else if (_rushPatterns.Length > 0)
        {
            Debug.LogWarning($"[{nameof(BossTelegraphVFX)}] Rectangle Prefab이 비어 있어 돌진 경고를 표시하지 않습니다.", this);
        }
    }

    private void OnEnable()
    {
        if (_patterns == null) return;

        foreach (BossPatternBase pattern in _patterns)
        {
            pattern.TelegraphStarted += HandleTelegraphStarted;
            pattern.TelegraphEnded += HandleTelegraphEnded;
        }

        if (_rushPool == null) return;

        foreach (BossRushPattern rushPattern in _rushPatterns)
        {
            rushPattern.RushTelegraphStarted += HandleRushTelegraphStarted;
            rushPattern.RushTelegraphEnded += HandleRushTelegraphEnded;
        }
    }

    private void OnDisable()
    {
        if (_patterns != null)
        {
            foreach (BossPatternBase pattern in _patterns)
            {
                pattern.TelegraphStarted -= HandleTelegraphStarted;
                pattern.TelegraphEnded -= HandleTelegraphEnded;
            }
        }

        if (_rushPatterns != null)
        {
            foreach (BossRushPattern rushPattern in _rushPatterns)
            {
                rushPattern.RushTelegraphStarted -= HandleRushTelegraphStarted;
                rushPattern.RushTelegraphEnded -= HandleRushTelegraphEnded;
            }
        }

        HideAllImmediate();
    }

    // 경고 오브젝트는 씬 루트에 있으므로 보스가 사라질 때 함께 정리한다
    private void OnDestroy()
    {
        foreach (CircleAoEIndicator indicator in _createdIndicators)
        {
            DestroyIndicator(indicator);
        }

        _createdIndicators.Clear();
        _pool?.Clear();

        foreach (RectangleAoEIndicator indicator in _createdRushIndicators)
        {
            DestroyRushIndicator(indicator);
        }

        _createdRushIndicators.Clear();
        _rushPool?.Clear();
    }

    private void LateUpdate()
    {
        _endedTelegraphs.Clear();
        foreach (KeyValuePair<BossAreaTelegraph, CircleAoEIndicator> pair in _activeIndicators)
        {
            // 종료 알림 없이 꺼진 경고(패턴 쪽 예외 상황)도 남지 않도록 정리한다
            if (!pair.Key.IsActive)
            {
                _endedTelegraphs.Add(pair.Key);
                continue;
            }

            pair.Value.SetProgress(pair.Key.Progress);
        }

        foreach (BossAreaTelegraph telegraph in _endedTelegraphs)
        {
            HandleTelegraphEnded(telegraph);
        }

        UpdateRushIndicators();
    }

    private void UpdateRushIndicators()
    {
        _endedRushTelegraphs.Clear();
        foreach (KeyValuePair<BossRushTelegraph, RectangleAoEIndicator> pair in _activeRushIndicators)
        {
            // 종료 알림 없이 꺼진 경고(패턴 쪽 예외 상황)도 남지 않도록 정리한다
            if (!pair.Key.IsActive)
            {
                _endedRushTelegraphs.Add(pair.Key);
                continue;
            }

            ApplyRushPose(pair.Value, pair.Key);
            pair.Value.SetProgress(pair.Key.Progress);
        }

        foreach (BossRushTelegraph telegraph in _endedRushTelegraphs)
        {
            HandleRushTelegraphEnded(telegraph);
        }
    }

    private void HandleTelegraphStarted(BossAreaTelegraph telegraph)
    {
        if (telegraph.Angle < FullCircleAngle)
        {
            if (!_hasWarnedSector)
            {
                _hasWarnedSector = true;
                Debug.LogWarning($"[{nameof(BossTelegraphVFX)}] 부채꼴 경고(Angle {telegraph.Angle})는 아직 표시하지 않습니다.", this);
            }

            return;
        }

        if (_activeIndicators.TryGetValue(telegraph, out CircleAoEIndicator previous))
        {
            previous.HideImmediate();
        }

        CircleAoEIndicator indicator = _pool.Get();
        if (telegraph.Forward.sqrMagnitude > Mathf.Epsilon)
        {
            indicator.transform.rotation = Quaternion.LookRotation(telegraph.Forward, Vector3.up);
        }

        indicator.Show(telegraph.Center, telegraph.Radius);
        indicator.SetProgress(telegraph.Progress);
        _activeIndicators[telegraph] = indicator;
    }

    private void HandleTelegraphEnded(BossAreaTelegraph telegraph)
    {
        if (!_activeIndicators.TryGetValue(telegraph, out CircleAoEIndicator indicator)) return;

        _activeIndicators.Remove(telegraph);
        indicator.Hide();
    }

    private void HandleRushTelegraphStarted(BossRushTelegraph telegraph)
    {
        if (_activeRushIndicators.TryGetValue(telegraph, out RectangleAoEIndicator previous))
        {
            previous.HideImmediate();
        }

        RectangleAoEIndicator indicator = _rushPool.Get();
        ApplyRushPose(indicator, telegraph);
        indicator.Show(telegraph.Length, telegraph.Width);
        indicator.SetProgress(telegraph.Progress);
        _activeRushIndicators[telegraph] = indicator;
    }

    private void HandleRushTelegraphEnded(BossRushTelegraph telegraph)
    {
        if (!_activeRushIndicators.TryGetValue(telegraph, out RectangleAoEIndicator indicator)) return;

        _activeRushIndicators.Remove(telegraph);
        indicator.Hide();
    }

    private static void ApplyRushPose(RectangleAoEIndicator indicator, BossRushTelegraph telegraph)
    {
        Quaternion rotation = telegraph.Forward.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(telegraph.Forward, Vector3.up)
            : indicator.transform.rotation;
        indicator.transform.SetPositionAndRotation(telegraph.Origin, rotation);
    }

    private void HideAllImmediate()
    {
        foreach (CircleAoEIndicator indicator in _activeIndicators.Values)
        {
            indicator.HideImmediate();
        }

        _activeIndicators.Clear();

        foreach (RectangleAoEIndicator indicator in _activeRushIndicators.Values)
        {
            indicator.HideImmediate();
        }

        _activeRushIndicators.Clear();
    }

    private CircleAoEIndicator CreateIndicator()
    {
        CircleAoEIndicator indicator = Instantiate(_circlePrefab);
        indicator.gameObject.SetActive(false);
        indicator.Released += _ => _pool.Release(indicator);
        _createdIndicators.Add(indicator);
        return indicator;
    }

    private static void DestroyIndicator(CircleAoEIndicator indicator)
    {
        if (indicator != null)
        {
            Destroy(indicator.gameObject);
        }
    }

    private RectangleAoEIndicator CreateRushIndicator()
    {
        RectangleAoEIndicator indicator = Instantiate(_rectanglePrefab);
        indicator.gameObject.SetActive(false);
        indicator.Released += _ => _rushPool.Release(indicator);
        _createdRushIndicators.Add(indicator);
        return indicator;
    }

    private static void DestroyRushIndicator(RectangleAoEIndicator indicator)
    {
        if (indicator != null)
        {
            Destroy(indicator.gameObject);
        }
    }
}
