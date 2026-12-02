using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 캐릭터의 잔상을 남기는 이펙트. 이 오브젝트가 켜져 있는 동안 Spawn Interval마다 대상 렌더러의 지금 모습을 본뜬 잔상을 남긴다.
/// 단, 직전 잔상 이후 캐릭터 루트(Target Root)가 Min Move Distance 이상 움직였을 때만 남긴다. 제자리에 서 있으면 잔상이 생기지 않는다.
/// 캐릭터 아래에 프리팹으로 넣고, 잔상이 필요할 때 이 오브젝트를 켜고(SetActive(true)) 끝나면 끈다.
/// 꺼도 이미 남긴 잔상은 각자 수명 동안 사라진다.
///
/// 대상 렌더러는 Awake에서 한 번 모은다. Renderers가 비어 있으면 Target Root 아래의 SkinnedMeshRenderer
/// (Include Mesh Renderers를 켜면 MeshRenderer까지)를 모두 쓴다. Target Root가 비어 있으면 부모를 쓴다.
/// 이 오브젝트 아래의 렌더러는 제외한다. 다른 이펙트가 런타임에 렌더러를 추가하는 경우(예: 아웃라인 복제)는
/// Awake보다 늦게 생기면 자동으로 빠지지만, 확실히 하려면 Renderers에 직접 넣는다.
///
/// 잔상은 캐릭터를 따라 움직이지 않도록 씬 루트의 별도 오브젝트 아래에 만들고 풀링한다.
/// </summary>
public class AfterImageVFX : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("잔상을 본뜰 캐릭터 루트. 비워 두면 이 오브젝트의 부모를 쓴다")]
    [SerializeField] private Transform _targetRoot;
    [Tooltip("잔상을 본뜰 렌더러. 비워 두면 Target Root 아래에서 자동으로 모은다")]
    [SerializeField] private Renderer[] _renderers;
    [Tooltip("자동으로 모을 때 MeshRenderer(무기 등 움직이지 않는 메시)도 포함한다")]
    [SerializeField] private bool _includeMeshRenderers = true;

    [Header("Look")]
    [Tooltip("잔상 머티리얼. _BaseColor를 쓰는 투명 셰이더여야 한다 (색은 Color로 덮어쓴다)")]
    [SerializeField] private Material _material;
    [Tooltip("잔상 색. 알파는 생겼을 때의 불투명도이며 수명 동안 0까지 줄어든다. HDR 값은 Bloom에 걸린다")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _color = new Color(1f, 0.8f, 0.35f, 0.35f);

    [Header("Timing")]
    [Tooltip("잔상이 생기는 간격(초)")]
    [Min(0.01f)]
    [SerializeField] private float _spawnInterval = 0.06f;
    [Tooltip("직전 잔상 이후 캐릭터 루트가 이 거리(m) 이상 움직여야 새 잔상을 남긴다. 0이면 움직이지 않아도 남긴다")]
    [Min(0f)]
    [SerializeField] private float _minMoveDistance = 0.05f;
    [Tooltip("잔상 하나가 사라지기까지 걸리는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float _lifetime = 0.4f;

    private readonly List<Renderer> _sources = new List<Renderer>();
    private readonly Stack<AfterImageGhost> _pool = new Stack<AfterImageGhost>();
    private readonly List<AfterImageGhost> _created = new List<AfterImageGhost>();
    private Transform _ghostRoot;   // 잔상이 사는 곳. 캐릭터를 따라 움직이지 않도록 씬 루트에 둔다
    private Transform _owner;       // 움직임을 판단하는 캐릭터 루트
    private Vector3 _lastSpawnPosition;
    private float _timer;

    #region Properties
    public Color Color
    {
        get => _color;
        set => _color = value;
    }

    public float SpawnInterval
    {
        get => _spawnInterval;
        set => _spawnInterval = Mathf.Max(value, 0.01f);
    }

    public float Lifetime
    {
        get => _lifetime;
        set => _lifetime = Mathf.Max(value, 0.01f);
    }

    public float MinMoveDistance
    {
        get => _minMoveDistance;
        set => _minMoveDistance = Mathf.Max(value, 0f);
    }
    #endregion

    private void Awake()
    {
        if (_material == null)
        {
            Debug.LogError($"[{nameof(AfterImageVFX)}] Material이 비어 있어 잔상을 만들지 않습니다.", this);
            enabled = false;
            return;
        }

        _owner = _targetRoot != null ? _targetRoot : transform.parent;
        if (_owner == null)
        {
            _owner = transform;
        }

        CollectSources();
        if (_sources.Count == 0)
        {
            Debug.LogWarning($"[{nameof(AfterImageVFX)}] 잔상을 본뜰 렌더러가 없습니다.", this);
        }
    }

    // 켜진 자리를 기준으로 삼아, 켜진 뒤 움직이기 시작하면 바로 첫 잔상을 남긴다
    private void OnEnable()
    {
        _timer = _spawnInterval;
        if (_owner != null)
        {
            _lastSpawnPosition = _owner.position;
        }
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer < _spawnInterval) return;

        // 충분히 움직이지 않았으면 타이머를 그대로 두고 다음 프레임에 다시 확인한다
        Vector3 position = _owner.position;
        if ((position - _lastSpawnPosition).sqrMagnitude < _minMoveDistance * _minMoveDistance) return;

        // 프레임이 길어도 한 번에 여러 장을 겹쳐 찍지 않는다
        _timer %= _spawnInterval;
        _lastSpawnPosition = position;
        SpawnGhosts();
    }

    // 잔상은 씬 루트에 있으므로 이 오브젝트가 사라질 때 함께 정리한다
    private void OnDestroy()
    {
        foreach (AfterImageGhost ghost in _created)
        {
            if (ghost != null)
            {
                Destroy(ghost.gameObject);
            }
        }

        _created.Clear();
        _pool.Clear();

        if (_ghostRoot != null)
        {
            Destroy(_ghostRoot.gameObject);
        }
    }

    private void CollectSources()
    {
        _sources.Clear();
        if (_renderers != null && _renderers.Length > 0)
        {
            foreach (Renderer source in _renderers)
            {
                if (source is SkinnedMeshRenderer || source is MeshRenderer)
                {
                    _sources.Add(source);
                }
            }

            return;
        }

        foreach (Renderer source in _owner.GetComponentsInChildren<Renderer>(true))
        {
            if (source.transform.IsChildOf(transform)) continue;

            bool isTarget = source is SkinnedMeshRenderer || (_includeMeshRenderers && source is MeshRenderer);
            if (isTarget && !IsDuplicateSkin(source))
            {
                _sources.Add(source);
            }
        }
    }

    // 같은 메시·같은 뼈를 쓰는 SkinnedMeshRenderer(아웃라인 등 다른 이펙트가 복제한 렌더러)는 똑같은 잔상이 겹치므로 하나만 쓴다
    private bool IsDuplicateSkin(Renderer source)
    {
        if (!(source is SkinnedMeshRenderer skinned)) return false;

        foreach (Renderer collected in _sources)
        {
            if (collected is SkinnedMeshRenderer other
                && other.sharedMesh == skinned.sharedMesh
                && other.rootBone == skinned.rootBone)
            {
                return true;
            }
        }

        return false;
    }

    private void SpawnGhosts()
    {
        foreach (Renderer source in _sources)
        {
            if (source == null || !source.enabled || !source.gameObject.activeInHierarchy) continue;

            RentGhost().Show(source, _material, _color, _lifetime);
        }
    }

    private AfterImageGhost RentGhost()
    {
        if (_pool.Count > 0)
        {
            return _pool.Pop();
        }

        if (_ghostRoot == null)
        {
            _ghostRoot = new GameObject($"AfterImages_{_owner.name}").transform;
        }

        // 켜진 상태에서 컴포넌트를 붙여야 AfterImageGhost.Awake가 바로 실행된다
        GameObject go = new GameObject("AfterImage");
        go.transform.SetParent(_ghostRoot, false);
        AfterImageGhost ghost = go.AddComponent<AfterImageGhost>();
        go.SetActive(false);
        ghost.Released += ReturnGhost;
        _created.Add(ghost);
        return ghost;
    }

    private void ReturnGhost(AfterImageGhost ghost)
    {
        _pool.Push(ghost);
    }
}
