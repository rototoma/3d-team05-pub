using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오브젝트 풀링 창구. 다른 클래스는 프리펩만 넘겨 스폰하고, 다 쓰면 Despawn으로 돌려준다.
///
/// 스폰할 때 카테고리(Monster·Exp·Projectile·Vfx)를 함께 넘긴다. 이미 등록된 프리펩은 등록된 풀에서 꺼내고,
/// 처음 보는 프리펩은 그 카테고리 풀이 새로 생성해 등록한다(로그를 남긴다). 미리 만들어 두려면 풀 인스펙터 Entries나 Register를 쓴다.
/// 꺼내 간 인스턴스가 어느 풀 출신인지는 이 매니저가 기억하므로, 반환할 때는 Despawn(gameObject)만 부르면 된다.
///
/// 씬마다 배치한다(스테이지가 씬 단위로 바뀌므로 Is Persistent는 끈다). 매니저가 없는 테스트 씬에서도 호출부가 깨지지 않도록
/// 정적 헬퍼 SpawnOrInstantiate·DespawnOrDestroy를 쓰면 매니저가 없을 때 Instantiate·Destroy로 대신한다.
/// 다른 컴포넌트의 Awake에서 Register할 수 있도록 먼저 초기화한다.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class ObjectSpawnManager : MonoBehaviourSingleton<ObjectSpawnManager>
{
    [Tooltip("이 씬에서 쓰는 풀들. 같은 종류의 풀은 하나만 둔다")]
    [SerializeField] private SpawnPool[] _pools;

    private readonly Dictionary<GameObject, SpawnPool> _poolByPrefab = new Dictionary<GameObject, SpawnPool>();
    private readonly Dictionary<GameObject, SpawnPool> _poolByInstance = new Dictionary<GameObject, SpawnPool>();
    // 지연 반환 타이머가 그사이 반환·재스폰된 인스턴스를 회수하지 않도록 스폰마다 번호를 올린다
    private readonly Dictionary<GameObject, int> _spawnIdByInstance = new Dictionary<GameObject, int>();
    private readonly HashSet<GameObject> _warnedPrefabs = new HashSet<GameObject>();

    protected override void OnDestroy()
    {
        _poolByPrefab.Clear();
        _poolByInstance.Clear();
        _spawnIdByInstance.Clear();
        _warnedPrefabs.Clear();
        base.OnDestroy();
    }

    #region Static Helpers
    /// <summary>매니저가 있으면 category 풀에서 스폰하고, 없으면 Instantiate한다.</summary>
    public static T SpawnOrInstantiate<T>(T prefab, Vector3 position, Quaternion rotation, SpawnCategory category) where T : Component
    {
        return HasInstance ? Instance.Spawn(prefab, position, rotation, category) : Instantiate(prefab, position, rotation);
    }

    /// <summary>매니저가 있으면 category 풀에서 스폰하고, 없으면 Instantiate한다.</summary>
    public static GameObject SpawnOrInstantiate(GameObject prefab, Vector3 position, Quaternion rotation, SpawnCategory category)
    {
        return HasInstance ? Instance.Spawn(prefab, position, rotation, category) : Instantiate(prefab, position, rotation);
    }

    /// <summary>
    /// 일회성 파티클 VFX를 Vfx 풀에서 꺼내(매니저가 없으면 생성) 처음부터 재생하고, lifetime초 뒤 풀로 돌려보낸다(없으면 파괴).
    /// hasColor가 false면 원본 색으로 재생한다. 재사용해도 이전 색이 남지 않도록 VFX는 Spawn 대신 이 메서드로 부른다.
    /// 생성한 이펙트를 돌려주므로 크기 조절 등 추가 처리를 할 수 있다.
    /// </summary>
    public static GameObject SpawnVfx(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime,
        bool hasColor = false, Color color = default)
    {
        if (prefab == null) return null;

        GameObject effect = SpawnOrInstantiate(prefab, position, rotation, SpawnCategory.Vfx);
        PooledParticleEffect.GetOrAdd(effect).Play(hasColor, color);
        DespawnOrDestroy(effect, lifetime);
        return effect;
    }

    /// <summary>매니저가 있으면 풀로 돌려보내고(풀 출신이 아니면 파괴), 없으면 Destroy한다.</summary>
    public static void DespawnOrDestroy(GameObject instance, float delay = 0f)
    {
        if (instance == null) return;

        if (HasInstance)
        {
            Instance.Despawn(instance, delay);
            return;
        }

        Destroy(instance, Mathf.Max(0f, delay));
    }

    /// <summary>풀에서 꺼낸 인스턴스면 풀로 돌려보내고 true. 매니저가 없거나 풀 출신이 아니면 아무것도 하지 않고 false.</summary>
    public static bool TryDespawn(GameObject instance)
    {
        if (instance == null || !HasInstance) return false;

        return Instance.DespawnIfPooled(instance);
    }
    #endregion

    /// <summary>
    /// 프리펩을 category 종류의 풀에 등록하고 prewarmCount개까지 미리 만든다. 이미 등록돼 있으면 부족한 수만 채운다.
    /// 예: Register(prefab, SpawnCategory.Projectile, 12)
    /// </summary>
    public void Register(GameObject prefab, SpawnCategory category, int prewarmCount = 0)
    {
        if (prefab == null) return;

        SpawnPool pool = GetPool(category);
        if (pool == null)
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {category} 풀이 없어 {prefab.name}을(를) 등록하지 못했습니다.", this);
            return;
        }

        SpawnPool registered = FindPool(prefab);
        if (registered != null && registered != pool)
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {prefab.name}은(는) 이미 {registered.Category} 풀에 등록되어 있어 {category} 풀에 등록하지 않습니다.", this);
            return;
        }

        pool.Register(prefab, prewarmCount);
        _poolByPrefab[prefab] = pool;
    }

    /// <summary>category 종류의 풀. 없으면 null.</summary>
    public SpawnPool GetPool(SpawnCategory category)
    {
        if (_pools == null) return null;

        foreach (SpawnPool pool in _pools)
        {
            if (pool != null && pool.Category == category) return pool;
        }

        return null;
    }

    /// <summary>프리펩을 지정한 위치·회전에 스폰하고 같은 종류의 컴포넌트를 돌려준다.</summary>
    public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, SpawnCategory category) where T : Component
    {
        if (prefab == null) return null;

        GameObject instance = Spawn(prefab.gameObject, position, rotation, category);
        return instance != null ? instance.GetComponent<T>() : null;
    }

    /// <summary>
    /// 프리펩을 지정한 위치·회전에 스폰한다. 이미 등록된 프리펩은 등록된 풀에서 꺼내고,
    /// 처음 보는 프리펩은 category 풀에 자동 등록한다. 씬에 category 풀이 없을 때만 풀링 없이 Instantiate한다.
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, SpawnCategory category)
    {
        if (prefab == null) return null;

        SpawnPool pool = FindPool(prefab);
        if (pool == null)
        {
            pool = GetPool(category);
            if (pool == null)
            {
                if (_warnedPrefabs.Add(prefab))
                {
                    Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {category} 풀이 없어 {prefab.name}을(를) 풀링 없이 생성합니다.", this);
                }

                return Instantiate(prefab, position, rotation);
            }

            // 처음 보는 프리펩: 풀이 Spawn에서 등록·생성하고 로그를 남긴다
            _poolByPrefab[prefab] = pool;
        }
        else if (pool.Category != category && _warnedPrefabs.Add(prefab))
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {prefab.name}은(는) 이미 {pool.Category} 풀에 등록되어 있어 요청한 {category} 풀 대신 그 풀에서 꺼냅니다.", prefab);
        }

        GameObject instance = pool.Spawn(prefab, position, rotation);
        _poolByInstance[instance] = pool;
        _spawnIdByInstance[instance] = _spawnIdByInstance.TryGetValue(instance, out int spawnId) ? spawnId + 1 : 1;
        return instance;
    }

    /// <summary>인스턴스를 출신 풀로 돌려보낸다. 풀 출신이 아니면 파괴한다. 이미 돌아간 인스턴스면 무시한다.</summary>
    public void Despawn(GameObject instance)
    {
        if (instance == null) return;

        if (_poolByInstance.TryGetValue(instance, out SpawnPool pool) && pool != null)
        {
            pool.Despawn(instance);
            return;
        }

        Destroy(instance);
    }

    /// <summary>delay초 뒤에 인스턴스를 출신 풀로 돌려보낸다. Destroy(gameObject, delay) 대신 쓴다.</summary>
    public void Despawn(GameObject instance, float delay)
    {
        if (instance == null) return;

        if (delay <= 0f)
        {
            Despawn(instance);
            return;
        }

        if (!_poolByInstance.ContainsKey(instance))
        {
            Destroy(instance, delay);
            return;
        }

        StartCoroutine(DespawnAfter(instance, _spawnIdByInstance[instance], delay));
    }

    /// <summary>모든 풀에서 현재 스폰되어 있는 오브젝트를 즉시 돌려받는다. 지연 반환을 기다리던 오브젝트도 포함한다.</summary>
    public void DespawnAll()
    {
        if (_pools == null) return;

        foreach (SpawnPool pool in _pools)
        {
            if (pool != null)
            {
                pool.DespawnAll();
            }
        }
    }

    /// <summary>category 종류의 풀에서 현재 스폰되어 있는 오브젝트를 즉시 돌려받는다. 예: DespawnAll(SpawnCategory.Projectile)</summary>
    public void DespawnAll(SpawnCategory category)
    {
        SpawnPool pool = GetPool(category);
        if (pool != null)
        {
            pool.DespawnAll();
        }
    }

    private bool DespawnIfPooled(GameObject instance)
    {
        if (!_poolByInstance.TryGetValue(instance, out SpawnPool pool) || pool == null) return false;

        pool.Despawn(instance);
        return true;
    }

    // 등록 정보를 캐시에서 찾고, 없으면 풀 인스펙터 등록 목록에서 찾는다
    private SpawnPool FindPool(GameObject prefab)
    {
        if (_poolByPrefab.TryGetValue(prefab, out SpawnPool cached) && cached != null) return cached;
        if (_pools == null) return null;

        foreach (SpawnPool pool in _pools)
        {
            if (pool != null && pool.Contains(prefab))
            {
                _poolByPrefab[prefab] = pool;
                return pool;
            }
        }

        return null;
    }

    private IEnumerator DespawnAfter(GameObject instance, int spawnId, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (instance == null) yield break;
        // 그사이 반환되었다가 다시 스폰됐다면 이 타이머는 지난 스폰의 것이다
        if (!_spawnIdByInstance.TryGetValue(instance, out int currentId) || currentId != spawnId) yield break;

        Despawn(instance);
    }
}
