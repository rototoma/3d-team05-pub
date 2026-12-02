using System.Collections;
using Team05.Vfx;
using UnityEngine;
using UnityEngine.AI;

// 웨이브 1개의 일반 몬스터와 수호자를 플레이어 주변에 소환만 담당한다.
// 웨이브 진행·남은 몬스터 수는 WaveController가 관리한다.
// 소환 VFX가 있으면 VFX를 먼저 재생하고, VFX의 Revealed 시점에 몬스터를 생성한다.
public class WaveSpawner : MonoBehaviour
{
    private const float NavMeshSampleRadius = 2f;

    [Header("소환 연출")]
    [Tooltip("소환 위치에 먼저 재생할 포탈 VFX (MonsterSpawn_Violet). 비우면 연출 없이 바로 생성한다.")]
    [SerializeField] private MonsterSpawnVfx _spawnVfxPrefab;
    [Tooltip("등장 순간의 시작 크기 비율. 이 값에서 원래 크기로 커진다.")]
    [SerializeField, Range(0.1f, 1f)] private float _popStartScale = 0.78f;
    [Tooltip("원래 크기까지 커지는 시간 (초)")]
    [SerializeField, Min(0f)] private float _popDuration = 0.16f;
    [Tooltip("소환 위치에서 3D로 재생할 효과음 키 (SoundManager). 비우면 재생하지 않는다.")]
    [SerializeField] private string _spawnSfxKey = "Monster_PortalSpawn";

    [Header("수호자")]
    [Tooltip("수호자를 소환할 위치 (맵 중앙). 비우면 일반 몬스터처럼 플레이어 주변에 소환한다.")]
    [SerializeField] private Transform _guardianSpawnPoint;

    private Coroutine _spawnRoutine;

    // StopSpawning 이후 아직 재생 중인 VFX가 몬스터를 생성하지 않도록 구분하는 값
    private int _spawnVersion;

    // NavMeshPath는 필드 초기화(생성자)에서 만들 수 없어 Awake에서 생성한다.
    private NavMeshPath _path;

    private void Awake()
    {
        _path = new NavMeshPath();
    }

    public void SpawnWave(WaveData wave, WaveRuleSO rule, Transform player)
    {
        StopSpawning();
        _spawnRoutine = StartCoroutine(SpawnRoutine(wave, rule, player));
    }

    public void StopSpawning()
    {
        _spawnVersion++;
        if (_spawnRoutine == null) return;

        StopCoroutine(_spawnRoutine);
        _spawnRoutine = null;
    }

    private IEnumerator SpawnRoutine(WaveData wave, WaveRuleSO rule, Transform player)
    {
        var interval = new WaitForSeconds(rule.SpawnInterval);
        float waveStartTime = Time.time;

        foreach (SpawnBatch batch in wave.Batches)
        {
            float waitTime = batch.StartTime - (Time.time - waveStartTime);
            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            foreach (SpawnGroup group in batch.Groups)
            {
                if (group.MonsterPrefab == null) continue;

                for (int i = 0; i < group.Count; i++)
                {
                    Spawn(group.MonsterPrefab.gameObject, rule, player);
                    yield return interval;
                }
            }
        }

        _spawnRoutine = null;
    }

    // 수호자는 웨이브의 일반 몬스터를 모두 처치한 뒤 WaveController가 따로 소환을 요청한다.
    // 소환 위치(맵 중앙)가 지정돼 있으면 그곳에서, 없으면 플레이어 주변에 소환한다.
    public void SpawnGuardian(GameObject guardianPrefab, WaveRuleSO rule, Transform player)
    {
        if (guardianPrefab == null) return;

        if (_guardianSpawnPoint != null)
        {
            SpawnAt(guardianPrefab, FindGuardianSpawnPosition(), player);
            return;
        }

        Spawn(guardianPrefab, rule, player);
    }

    private void Spawn(GameObject prefab, WaveRuleSO rule, Transform player)
    {
        SpawnAt(prefab, FindSpawnPosition(rule, player.position), player);
    }

    // 플레이어를 바라보도록 position에 소환한다
    private void SpawnAt(GameObject prefab, Vector3 position, Transform player)
    {
        Vector3 toPlayer = player.position - position;
        toPlayer.y = 0f;
        Quaternion rotation = toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;

        if (_spawnVfxPrefab == null)
        {
            PlaySpawnSfx(position);
            CreateMonster(prefab, position, rotation);
            return;
        }

        MonsterSpawnVfx vfx = Instantiate(_spawnVfxPrefab, position, Quaternion.identity);
        // 포탈이 열리는 순간부터 소리가 차오르도록 VFX와 함께 시작한다.
        PlaySpawnSfx(position);
        int version = _spawnVersion;
        vfx.Revealed.AddListener(() =>
        {
            if (version != _spawnVersion) return;

            CreateMonster(prefab, position, rotation);
        });
    }

    // 소환 위치에서 3D로 재생한다. 한꺼번에 여러 마리가 나와도 Spawn 분류는 동시에 4개까지만 겹친다.
    private void PlaySpawnSfx(Vector3 position)
    {
        if (string.IsNullOrEmpty(_spawnSfxKey)) return;

        SoundManager.PlayMonsterSfx(_spawnSfxKey, MonsterSfxType.Spawn, position);
    }

    private void CreateMonster(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        // 씬에 ObjectSpawnManager가 있으면 Monster 풀에서 꺼내고, 없으면 새로 생성한다.
        // 죽은 몬스터는 DeadState가 풀로 돌려보낸다.
        GameObject monster = ObjectSpawnManager.SpawnOrInstantiate(prefab, position, rotation, SpawnCategory.Monster);
        if (_popDuration > 0f)
        {
            StartCoroutine(PopIn(monster.transform));
        }
    }

    // 미리보기(MonsterSpawnPreview)와 같은 등장 연출: 작은 크기에서 원래 크기로 부드럽게 커진다.
    private IEnumerator PopIn(Transform target)
    {
        Vector3 originalScale = target.localScale;
        float elapsed = 0f;

        while (elapsed < _popDuration)
        {
            if (target == null) yield break;

            float scale = Mathf.SmoothStep(_popStartScale, 1f, elapsed / _popDuration);
            target.localScale = originalScale * scale;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (target != null)
        {
            target.localScale = originalScale;
        }
    }

    // 플레이어로부터 SpawnMin~MaxDistance 떨어진 NavMesh 위, 플레이어까지 걸어갈 수 있는 위치를 찾는다.
    // 모두 실패하면 플레이어 주변 FallbackSpawnRadius 안에 소환한다.
    private Vector3 FindSpawnPosition(WaveRuleSO rule, Vector3 playerPosition)
    {
        bool hasPlayerNavPosition = NavMesh.SamplePosition(playerPosition, out NavMeshHit playerHit, NavMeshSampleRadius, NavMesh.AllAreas);

        for (int i = 0; i < rule.SpawnPathRetryCount; i++)
        {
            Vector3 candidate = playerPosition + RandomHorizontalOffset(rule.SpawnMinDistance, rule.SpawnMaxDistance);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, NavMeshSampleRadius, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(hit.position.y - playerPosition.y) > rule.MaxHeightDifference) continue;

            if (hasPlayerNavPosition)
            {
                bool hasPath = NavMesh.CalculatePath(hit.position, playerHit.position, NavMesh.AllAreas, _path);
                if (!hasPath || _path.status != NavMeshPathStatus.PathComplete) continue;
            }

            return hit.position;
        }

        Vector3 fallback = playerPosition + RandomHorizontalOffset(0f, rule.FallbackSpawnRadius);
        if (NavMesh.SamplePosition(fallback, out NavMeshHit fallbackHit, rule.FallbackSpawnRadius, NavMesh.AllAreas))
        {
            return fallbackHit.position;
        }

        return hasPlayerNavPosition ? playerHit.position : playerPosition;
    }

    // 수호자 소환 위치에서 가장 가까운 NavMesh 위치. 찾지 못하면 지정 위치 그대로
    private Vector3 FindGuardianSpawnPosition()
    {
        Vector3 point = _guardianSpawnPoint.position;
        return NavMesh.SamplePosition(point, out NavMeshHit hit, NavMeshSampleRadius * 4f, NavMesh.AllAreas)
            ? hit.position
            : point;
    }

    private static Vector3 RandomHorizontalOffset(float minDistance, float maxDistance)
    {
        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction == Vector2.zero)
        {
            direction = Vector2.right;
        }

        float distance = Random.Range(minDistance, maxDistance);
        return new Vector3(direction.x, 0f, direction.y) * distance;
    }
}
