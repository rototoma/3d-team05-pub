using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프리펩별 인스턴스를 모아 두고 재사용하는 풀. 씬에 종류(SpawnCategory)마다 하나씩 두고 인스펙터에서 Category를 지정한다.
///
/// 대기 중인 인스턴스는 비활성 자식(_storage) 아래에 둔다. 사전 생성 때 Awake·OnEnable·Start가 돌지 않아
/// 생성 비용만 미리 내고, 처음 꺼낼 때 초기화된다. 꺼낸 인스턴스는 이 풀 오브젝트 바로 아래로 옮긴다.
/// 인스펙터 Entries에 등록한 프리펩은 Awake에서 미리 채운다. 실행 중에 Register로 추가할 수도 있다.
/// </summary>
public class SpawnPool : MonoBehaviour, ISpawnPool
{
    private const string StorageName = "_storage";

    [Tooltip("이 풀의 종류. ObjectSpawnManager가 이 값으로 풀을 찾는다")]
    [SerializeField] private SpawnCategory _category;
    [Tooltip("이 풀에서 관리할 프리펩과 미리 만들어 둘 개수")]
    [SerializeField] private List<SpawnPoolEntry> _entries = new List<SpawnPoolEntry>();

    private readonly Dictionary<GameObject, Stack<GameObject>> _idleByPrefab = new Dictionary<GameObject, Stack<GameObject>>();
    private readonly Dictionary<GameObject, int> _createdCountByPrefab = new Dictionary<GameObject, int>();
    private readonly Dictionary<GameObject, GameObject> _prefabByInstance = new Dictionary<GameObject, GameObject>();
    private readonly Dictionary<GameObject, ISpawnable[]> _spawnablesByInstance = new Dictionary<GameObject, ISpawnable[]>();
    private readonly HashSet<GameObject> _activeInstances = new HashSet<GameObject>();
    private readonly List<GameObject> _despawnBuffer = new List<GameObject>();

    private Transform _storage;
    private bool _isInitialized;

    public SpawnCategory Category => _category;

    /// <summary>현재 꺼내져 있는 인스턴스 수.</summary>
    public int ActiveCount => _activeInstances.Count;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        _idleByPrefab.Clear();
        _createdCountByPrefab.Clear();
        _prefabByInstance.Clear();
        _spawnablesByInstance.Clear();
        _activeInstances.Clear();
    }

    public bool Contains(GameObject prefab)
    {
        EnsureInitialized();
        return prefab != null && _idleByPrefab.ContainsKey(prefab);
    }

    public void Register(GameObject prefab, int prewarmCount)
    {
        if (prefab == null) return;

        EnsureInitialized();
        if (!_idleByPrefab.TryGetValue(prefab, out Stack<GameObject> idle))
        {
            idle = new Stack<GameObject>();
            _idleByPrefab.Add(prefab, idle);
            _createdCountByPrefab.Add(prefab, 0);
        }

        while (_createdCountByPrefab[prefab] < prewarmCount)
        {
            idle.Push(CreateInstance(prefab));
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        // 미리 등록하지 않은 프리펩은 여기서 등록하고 새로 만든다. 사전 생성이 필요하면 Entries에 추가하라고 알린다
        if (!Contains(prefab))
        {
            Debug.LogWarning($"[{nameof(SpawnPool)}] 등록되지 않은 프리펩 {prefab.name}을(를) {_category} 풀에 새로 등록합니다. 미리 만들어 두려면 이 풀의 Entries에 추가하세요.", this);
            Register(prefab, 0);
        }

        GameObject instance = TakeIdle(prefab);
        if (instance == null)
        {
            instance = CreateInstance(prefab);
        }

        // 비활성 보관소 안에서 위치를 먼저 잡은 뒤 활성 부모로 옮긴다. OnEnable이 새 위치에서 불린다.
        Transform instanceTransform = instance.transform;
        instanceTransform.localScale = prefab.transform.localScale;
        instanceTransform.SetPositionAndRotation(position, rotation);
        instanceTransform.SetParent(transform, true);

        _activeInstances.Add(instance);
        if (!instance.activeSelf)
        {
            instance.SetActive(true);
        }

        foreach (ISpawnable spawnable in _spawnablesByInstance[instance])
        {
            spawnable.OnSpawned();
        }

        return instance;
    }

    public void Despawn(GameObject instance)
    {
        if (instance == null || !_activeInstances.Remove(instance)) return;

        foreach (ISpawnable spawnable in _spawnablesByInstance[instance])
        {
            spawnable.OnDespawned();
        }

        instance.transform.SetParent(_storage, false);
        _idleByPrefab[_prefabByInstance[instance]].Push(instance);
    }

    public void DespawnAll()
    {
        // OnDespawned 콜백이 다른 인스턴스를 반환해도 순회가 깨지지 않도록 복사본으로 돈다
        _despawnBuffer.Clear();
        _despawnBuffer.AddRange(_activeInstances);

        foreach (GameObject instance in _despawnBuffer)
        {
            if (instance == null)
            {
                // 밖에서 파괴된 인스턴스는 추적만 정리한다
                _activeInstances.Remove(instance);
                continue;
            }

            Despawn(instance);
        }

        _despawnBuffer.Clear();
    }

    /// <summary>이 풀이 만든 인스턴스인지 여부(대기 중인 것 포함).</summary>
    public bool Owns(GameObject instance)
    {
        return instance != null && _prefabByInstance.ContainsKey(instance);
    }

    private void EnsureInitialized()
    {
        if (_isInitialized) return;

        _isInitialized = true;

        GameObject storage = new GameObject(StorageName);
        storage.SetActive(false);
        _storage = storage.transform;
        _storage.SetParent(transform, false);

        foreach (SpawnPoolEntry entry in _entries)
        {
            if (entry == null || entry.Prefab == null) continue;

            Register(entry.Prefab, entry.PrewarmCount);
        }
    }

    // 외부에서 파괴된 인스턴스는 건너뛰고 대기 중인 인스턴스를 꺼낸다
    private GameObject TakeIdle(GameObject prefab)
    {
        Stack<GameObject> idle = _idleByPrefab[prefab];
        while (idle.Count > 0)
        {
            GameObject instance = idle.Pop();
            if (instance != null) return instance;
        }

        return null;
    }

    private GameObject CreateInstance(GameObject prefab)
    {
        GameObject instance = Instantiate(prefab, _storage);
        instance.name = prefab.name;

        _createdCountByPrefab[prefab]++;
        _prefabByInstance.Add(instance, prefab);
        _spawnablesByInstance.Add(instance, instance.GetComponentsInChildren<ISpawnable>(true));
        return instance;
    }
}
