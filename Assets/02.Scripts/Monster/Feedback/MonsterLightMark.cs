using UnityEngine;

// 몬스터 몸 중앙에 표시되는 빛 스택 표식.
// 스스로 스택을 읽지 않고, Monster가 스택이 바뀔 때마다 SetStack()을 호출해 갱신한다.
// 스택이 쌓일수록 표식이 점점 진해지고(불투명도) 셰이더 쪽 밝기·크기도 함께 커진다.
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public sealed class MonsterLightMark : MonoBehaviour
{
    private static readonly int StackId = Shader.PropertyToID("_Stack");
    private static readonly int MaxStacksId = Shader.PropertyToID("_MaxStacks");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private static readonly int CameraOffsetId = Shader.PropertyToID("_CameraOffset");

    [Tooltip("표식을 띄울 몸 중심. 비워 두면 몬스터 모델 Bounds의 중심을 사용한다.")]
    [SerializeField] private Transform _modelCenter;

    [Tooltip("스택이 바뀔 때 표시값이 목표값까지 따라가는 시간(초)")]
    [SerializeField, Min(0f)] private float _transitionSeconds = 0.14f;

    [Tooltip("스택 1일 때의 불투명도")]
    [SerializeField, Range(0f, 1f)] private float _minOpacity = 0.3f;

    [Tooltip("최대 스택일 때의 불투명도")]
    [SerializeField, Range(0f, 1f)] private float _maxOpacity = 1f;

    private MeshRenderer _visual;
    private MaterialPropertyBlock _properties;
    private Renderer[] _bodyRenderers;
    private float _displayStack;
    private float _targetStack;
    private int _maxStacks = 1;

    private void Awake()
    {
        EnsureVisual();
        _visual.enabled = false;
    }

    private void OnDisable()
    {
        Hide();
    }

    private void LateUpdate()
    {
        if (_targetStack <= 0f && _displayStack <= 0f) return;

        FollowModelCenter();

        float step = _transitionSeconds <= 0f ? _maxStacks : _maxStacks * Time.deltaTime / _transitionSeconds;
        _displayStack = Mathf.MoveTowards(_displayStack, _targetStack, step);

        Apply();
    }

    // Monster.InitComponent()에서 1회 호출. 위치 계산에 쓸 몸체 렌더러를 수집한다
    public void Bind(Monster owner)
    {
        EnsureVisual();

        var renderers = owner.GetComponentsInChildren<Renderer>(true);
        var bodies = new System.Collections.Generic.List<Renderer>(renderers.Length);
        foreach (var body in renderers)
        {
            if (!(body is SkinnedMeshRenderer) && !(body is MeshRenderer)) continue;
            if (body.GetComponentInParent<MonsterLightMark>() != null) continue;
            if (body.GetComponentInParent<ParticleSystem>() != null) continue;
            bodies.Add(body);
        }

        _bodyRenderers = bodies.ToArray();
        Hide();
    }

    // Monster가 빛 스택이 바뀔 때마다 호출
    public void SetStack(int current, int maximum)
    {
        EnsureVisual();

        _maxStacks = Mathf.Max(1, maximum);
        _targetStack = Mathf.Clamp(current, 0, _maxStacks);

        // 스택이 사라질 때는 서서히 줄이지 않고 즉시 끈다 (빛 폭발 직후 잔상 방지)
        if (_targetStack <= 0f)
        {
            Hide();
            return;
        }

        FollowModelCenter();
        Apply();
    }

    // 사망·풀 반환 시 즉시 숨김
    public void Hide()
    {
        _targetStack = 0f;
        _displayStack = 0f;

        if (_visual != null)
        {
            _visual.enabled = false;
        }
    }

    private void EnsureVisual()
    {
        if (_visual == null)
        {
            _visual = GetComponent<MeshRenderer>();
        }

        if (_properties == null)
        {
            _properties = new MaterialPropertyBlock();
        }
    }

    private void Apply()
    {
        // 스택 1 → _minOpacity, 최대 스택 → _maxOpacity
        float fill = _maxStacks <= 1 ? 1f : Mathf.Clamp01((_displayStack - 1f) / (_maxStacks - 1f));
        float opacity = Mathf.Lerp(_minOpacity, _maxOpacity, fill);

        _visual.GetPropertyBlock(_properties);
        _properties.SetFloat(StackId, _displayStack);
        _properties.SetFloat(MaxStacksId, _maxStacks);
        _properties.SetFloat(OpacityId, opacity);
        _visual.SetPropertyBlock(_properties);
        _visual.enabled = _displayStack > 0f;
    }

    private void FollowModelCenter()
    {
        if (_modelCenter != null)
        {
            transform.position = _modelCenter.position;
            return;
        }

        if (_bodyRenderers == null) return;

        Bounds bounds = default;
        bool found = false;
        foreach (var body in _bodyRenderers)
        {
            if (body == null || !body.enabled || !body.gameObject.activeInHierarchy) continue;

            if (found)
            {
                bounds.Encapsulate(body.bounds);
            }
            else
            {
                bounds = body.bounds;
                found = true;
            }
        }

        if (!found) return;

        transform.position = bounds.center;

        // 빌보드를 몸체 바운딩 구 바로 앞쪽(카메라 방향)으로 띄워 몸에 파묻히지 않게 한다
        float scale = Mathf.Max(0.001f, Mathf.Min(transform.lossyScale.x, transform.lossyScale.y));
        float cameraOffset = (bounds.extents.magnitude + 0.03f) / scale;
        _visual.GetPropertyBlock(_properties);
        _properties.SetFloat(CameraOffsetId, cameraOffset);
        _visual.SetPropertyBlock(_properties);
        _visual.localBounds = new Bounds(Vector3.zero, Vector3.one * (cameraOffset * 2f + 5f));
    }
}
