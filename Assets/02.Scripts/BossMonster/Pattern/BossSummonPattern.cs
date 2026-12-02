using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 일반 몬스터 소환: 제자리에서 소환 동작을 하며 보스 주변(원형 고리 범위)의 무작위 지점에 일반 몬스터를 차례로 소환한다.
//
// 시점은 클립 이벤트가 정한다.
//   OnTelegraph(0) : 마법진 시작. SummonStarted를 알린다. (없으면 OnHit(0)에서 함께 알린다)
//   OnHit(0)       : 소환 시작. 첫 마리를 바로 소환하고, 이후 Spawn Interval마다 한 마리씩 소환한다.
//   OnPatternEnd() : 클립이 끝났다는 표시만 한다. 이벤트가 없어도 클립을 끝까지 재생했거나 State를 빠져나가면 끝난 것으로 본다.
// 클립이 끝나고 모든 몬스터를 소환했으면 Finish한다. 마리 수 × 간격이 클립보다 길면 클립이 끝난 뒤에도 소환이 끝날 때까지 패턴이 유지된다.
//
// 소환 순서: SO의 Groups 배열 순서대로, 그룹 안에서는 Count만큼 차례로 소환한다.
// 소환 위치: 보스 루트를 중심으로 Min ~ Max Radius 사이에서 무작위로 고른 뒤, 가까운 NavMesh 위치로 맞춘다.
//   높이 차가 크거나 보스까지 걸어갈 수 없는 위치면 다시 고르고, 모두 실패하면 보스 근처 NavMesh에 소환한다.
//
// 소환 알림: SummonStarted(마법진 시작), MonsterSpawned(소환 위치), SummonEnded(마법진 종료)를 알린다.
//   보스 VFX 컨트롤러(BossSummonVFX)가 구독해 마법진과 몬스터 등장 이펙트를 재생한다.
//   SummonEnded는 정상 종료와 취소(그로기·사망·타임아웃) 모두에서 한 번만 알린다.
// 패턴이 취소되면 아직 나오지 않은 몬스터는 소환하지 않는다. 이미 나온 몬스터는 그대로 남는다.
//
// 행동 속도 배율(BossStatus.ActionSpeedMultiplier, 2페이즈 ×1.2)을 패턴 시작 시 읽어 적용한다. 소환 간격 ÷ 배율.
public class BossSummonPattern : BossPatternBase
{
    private const int SummonEventIndex = 0;     // 클립 이벤트의 Int 값
    private const float DurationMargin = 0.5f;  // MaxDuration 경고 계산 시 더하는 여유 시간 (초)

    private static readonly Color MinRadiusGizmoColor = new Color(0.6f, 0.3f, 1f, 0.6f);
    private static readonly Color MaxRadiusGizmoColor = new Color(0.8f, 0.4f, 1f, 0.9f);

    [SerializeField] private BossSummonPatternSO _data;

    private readonly List<Monster> _spawnQueue = new List<Monster>();   // 소환 순서대로 펼친 프리팹 목록 (초기화 때 만든다)
    private NavMeshPath _path;

    private int _spawnIndex;
    private float _spawnTimer;
    private bool _hasStartedSpawning;
    private bool _hasEnteredClip;
    private bool _isClipEnded;
    private float _actionSpeedMultiplier = 1f;   // 패턴 시작 시 고정한 행동 속도 배율 (패턴 도중에는 페이즈가 바뀌지 않는다)
    private bool _isSummonNotified;              // SummonStarted를 알린 뒤 아직 SummonEnded를 알리지 않았으면 true

    #region Properties
    public override BossPatternSO Data => _data;
    #endregion

    // 마법진 시작 알림
    public event Action SummonStarted;

    // 소환 시작 알림 (첫 마리를 소환하기 직전에 한 번)
    public event Action SpawningStarted;

    // 몬스터 한 마리를 소환할 때마다 소환 위치를 넘긴다
    public event Action<Vector3> MonsterSpawned;

    // 마법진 종료 알림. 모두 소환해 끝났거나 패턴이 취소되면 한 번 알린다
    public event Action SummonEnded;

    protected override bool OnInitialize()
    {
        if (!BuildSpawnQueue()) return false;

        if (!TryGetEventTimes(nameof(BossAnimationEventRelay.OnHit), 1, out float[] hitTimes)) return false;

        if (!HasEvent(nameof(BossAnimationEventRelay.OnTelegraph)))
        {
            Debug.LogWarning($"[{nameof(BossSummonPattern)}] 클립 '{_data.Clip.name}'에 OnTelegraph 이벤트가 없어 OnHit 순간에 마법진을 함께 시작합니다.", this);
        }

        if (!HasEvent(nameof(BossAnimationEventRelay.OnPatternEnd)))
        {
            Debug.LogWarning($"[{nameof(BossSummonPattern)}] 클립 '{_data.Clip.name}'에 OnPatternEnd 이벤트가 없습니다. 클립 재생 위치로 끝을 판정합니다.", this);
        }

        float spawnEndTime = hitTimes[0] + (_spawnQueue.Count - 1) * _data.SpawnInterval;
        float expected = Mathf.Max(_data.Clip.length, spawnEndTime) + DurationMargin;
        if (_data.MaxDuration < expected)
        {
            Debug.LogWarning(
                $"[{nameof(BossSummonPattern)}] {_data.name}의 MaxDuration({_data.MaxDuration:F2}s)이 예상 소요 시간({expected:F2}s)보다 짧아 소환 도중 강제 종료될 수 있습니다.",
                this);
        }

        _path = new NavMeshPath();
        RegisterMonsterPools();
        return true;
    }

    // 전투 중 생성 스파이크가 없도록 한 번 소환할 몬스터를 프리팹별 마리 수만큼 Monster 풀에 미리 채운다
    private void RegisterMonsterPools()
    {
        if (!ObjectSpawnManager.HasInstance) return;

        Dictionary<Monster, int> counts = new Dictionary<Monster, int>();
        foreach (Monster prefab in _spawnQueue)
        {
            counts.TryGetValue(prefab, out int count);
            counts[prefab] = count + 1;
        }

        foreach (KeyValuePair<Monster, int> pair in counts)
        {
            ObjectSpawnManager.Instance.Register(pair.Key.gameObject, SpawnCategory.Monster, pair.Value);
        }
    }

    protected override void OnBegin()
    {
        boss.Movement.StopImmediately(); // 추적 중 바로 패턴에 들어오면 감속하며 미끄러지지 않게 한다
        _actionSpeedMultiplier = Mathf.Max(0.01f, boss.Status.ActionSpeedMultiplier);
        _spawnIndex = 0;
        _spawnTimer = 0f;
        _hasStartedSpawning = false;
        _hasEnteredClip = false;
        _isClipEnded = false;
    }

    protected override void OnTick()
    {
        if (!_hasStartedSpawning && boss.Target != null)
        {
            boss.Movement.RotateTowards(boss.Target.position);
        }

        UpdateClipEnded();

        // 클립이 끝날 때까지 OnHit이 오지 않았으면(크로스페이드로 이벤트를 건너뛴 경우 등) 지금 소환을 시작한다
        if (_isClipEnded && !_hasStartedSpawning)
        {
            StartSpawning();
        }

        if (_hasStartedSpawning)
        {
            TickSpawning();
        }

        if (_isClipEnded && IsAllSpawned())
        {
            Finish();
        }
    }

    protected override void OnTelegraph(int attackIndex)
    {
        if (attackIndex != SummonEventIndex) return;

        NotifySummonStarted();
    }

    protected override void OnHit(int attackIndex)
    {
        if (attackIndex != SummonEventIndex || _hasStartedSpawning) return;

        StartSpawning();
    }

    // 클립이 끝나도 남은 몬스터를 모두 소환할 때까지 기다리므로 바로 Finish하지 않는다
    protected override void OnPatternEnd()
    {
        _isClipEnded = true;
    }

    protected override void OnCancel()
    {
        NotifySummonEnded();
    }

    protected override void OnFinish()
    {
        NotifySummonEnded();
    }

    #region Spawning
    private bool BuildSpawnQueue()
    {
        _spawnQueue.Clear();

        SpawnGroup[] groups = _data.Groups;
        if (groups == null || groups.Length == 0)
        {
            Debug.LogError($"[{nameof(BossSummonPattern)}] {_data.name}의 Groups가 비어 있습니다.", this);
            return false;
        }

        for (int i = 0; i < groups.Length; i++)
        {
            SpawnGroup group = groups[i];
            if (group == null || group.MonsterPrefab == null)
            {
                Debug.LogError($"[{nameof(BossSummonPattern)}] {_data.name}의 {i}번 그룹에 몬스터 프리팹이 없습니다.", this);
                return false;
            }

            if (group.MonsterPrefab.GetComponent<NavMeshAgent>() == null)
            {
                Debug.LogError($"[{nameof(BossSummonPattern)}] {_data.name}의 {i}번 그룹 프리팹 '{group.MonsterPrefab.name}'에 NavMeshAgent가 없습니다.", this);
                return false;
            }

            for (int count = 0; count < group.Count; count++)
            {
                _spawnQueue.Add(group.MonsterPrefab);
            }
        }

        if (_spawnQueue.Count == 0)
        {
            Debug.LogError($"[{nameof(BossSummonPattern)}] {_data.name}의 소환 마리 수가 0입니다.", this);
            return false;
        }

        return true;
    }

    private void StartSpawning()
    {
        // OnTelegraph가 없는 클립이면 여기서 마법진을 시작한다
        NotifySummonStarted();

        _hasStartedSpawning = true;
        _spawnTimer = 0f;
        SpawningStarted?.Invoke();
        SpawnNext();
    }

    private void TickSpawning()
    {
        if (IsAllSpawned()) return;

        float interval = _data.SpawnInterval / _actionSpeedMultiplier;
        _spawnTimer += Time.deltaTime;

        // 간격이 프레임보다 짧으면 한 프레임에 여러 마리를 소환한다
        while (!IsAllSpawned() && _spawnTimer >= interval)
        {
            _spawnTimer -= interval;
            SpawnNext();
        }
    }

    private bool IsAllSpawned()
    {
        return _spawnIndex >= _spawnQueue.Count;
    }

    private void SpawnNext()
    {
        if (IsAllSpawned()) return;

        Monster prefab = _spawnQueue[_spawnIndex];
        _spawnIndex++;

        Vector3 position = FindSpawnPosition();
        ObjectSpawnManager.SpawnOrInstantiate(prefab, position, GetSpawnRotation(position), SpawnCategory.Monster);
        MonsterSpawned?.Invoke(position);
    }

    // 대상(플레이어)을 바라보게 한다. 대상이 없으면 보스 반대쪽(바깥)을 바라본다
    private Quaternion GetSpawnRotation(Vector3 position)
    {
        Vector3 forward = boss.Target != null ? boss.Target.position - position : position - boss.transform.position;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward) : Quaternion.identity;
    }

    // 보스 주변 Min ~ Max Radius 고리 안에서 NavMesh 위, 보스까지 걸어갈 수 있는 위치를 찾는다
    private Vector3 FindSpawnPosition()
    {
        Vector3 origin = boss.transform.position;
        float sampleRadius = _data.NavMeshSampleRadius;
        bool hasOriginNavPosition = NavMesh.SamplePosition(origin, out NavMeshHit originHit, sampleRadius, NavMesh.AllAreas);

        for (int i = 0; i < _data.PositionRetryCount; i++)
        {
            Vector3 candidate = origin + RandomRingOffset(_data.MinRadius, _data.MaxRadius);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(hit.position.y - origin.y) > _data.MaxHeightDifference) continue;

            if (hasOriginNavPosition)
            {
                bool hasPath = NavMesh.CalculatePath(hit.position, originHit.position, NavMesh.AllAreas, _path);
                if (!hasPath || _path.status != NavMeshPathStatus.PathComplete) continue;
            }

            return hit.position;
        }

        // 고리 안에서 찾지 못하면 범위를 넓혀 가까운 NavMesh 위치를 쓴다
        Vector3 fallback = origin + RandomRingOffset(_data.MinRadius, _data.MaxRadius);
        if (NavMesh.SamplePosition(fallback, out NavMeshHit fallbackHit, Mathf.Max(_data.MaxRadius, sampleRadius), NavMesh.AllAreas))
        {
            return fallbackHit.position;
        }

        return hasOriginNavPosition ? originHit.position : origin;
    }

    // 고리 넓이에 고르게 퍼지도록 거리의 제곱을 균등하게 뽑는다
    private static Vector3 RandomRingOffset(float minRadius, float maxRadius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Mathf.Sqrt(Random.Range(minRadius * minRadius, maxRadius * maxRadius));
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
    }
    #endregion

    #region Clip
    // OnPatternEnd 이벤트가 없을 때의 종료 판정. 클립을 끝까지 재생했거나, State에 들어간 뒤 빠져나갔으면 끝난 것으로 본다
    private void UpdateClipEnded()
    {
        if (_isClipEnded) return;

        float clipTime = GetClipTime();
        if (clipTime >= 0f)
        {
            _hasEnteredClip = true;
            if (clipTime >= _data.Clip.length)
            {
                _isClipEnded = true;
            }

            return;
        }

        if (_hasEnteredClip)
        {
            _isClipEnded = true;
        }
    }
    #endregion

    #region Notify
    private void NotifySummonStarted()
    {
        if (_isSummonNotified) return;

        _isSummonNotified = true;
        SummonStarted?.Invoke();
    }

    // 마법진 종료를 한 번만 알린다 (정상 종료, 취소 모두 이 경로를 지난다)
    private void NotifySummonEnded()
    {
        if (!_isSummonNotified) return;

        _isSummonNotified = false;
        SummonEnded?.Invoke();
    }
    #endregion

    #region Gizmos
    // 선택했을 때 현재 보스 위치 기준으로 소환 범위(고리)를 보여준다
    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        Transform bossTransform = GetBossTransform();
        Vector3 forward = Vector3.ProjectOnPlane(bossTransform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }

        DrawAreaGizmo(bossTransform.position, forward, _data.MinRadius, 360f, 0f, MinRadiusGizmoColor);
        DrawAreaGizmo(bossTransform.position, forward, _data.MaxRadius, 360f, 0f, MaxRadiusGizmoColor);

#if UNITY_EDITOR
        string label = IsRunning ? $"Summon: {_spawnIndex}/{_spawnQueue.Count}" : $"Summon x{_data.TotalCount}";
        Handles.Label(bossTransform.position + Vector3.up * 4f, label);
#endif
    }
    #endregion
}
