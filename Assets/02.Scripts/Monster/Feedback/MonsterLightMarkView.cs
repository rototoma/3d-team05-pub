using UnityEngine;

namespace Team05.StageMap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class MonsterLightMarkView : MonoBehaviour
    {
        private static readonly int StackId = Shader.PropertyToID("_Stack");
        private static readonly int MaxStacksId = Shader.PropertyToID("_MaxStacks");
        private static readonly int CameraOffsetId = Shader.PropertyToID("_CameraOffset");

        [Tooltip("Optional body-center anchor. Otherwise uses the parent Monster's model bounds.")]
        [SerializeField] private Transform _modelCenter;
        [SerializeField, Min(0f)] private float _transitionSeconds = 0.14f;

        private MeshRenderer _visual;
        private MaterialPropertyBlock _properties;
        private Monster _monster;
        private Renderer[] _bodyRenderers;
        private float _displayStack;
        private float _targetStack;
        private int _maxStacks = 6;
        private bool _manual;

        private void Awake()
        {
            EnsureVisual();
        }

        private void OnEnable()
        {
            EnsureVisual();
            BindParent();
            _displayStack = 0f;
            _targetStack = 0f;
            _manual = false;
            _visual.enabled = false;
        }

        private void OnTransformParentChanged()
        {
            BindParent();
        }

        private void LateUpdate()
        {
            if (!_manual)
            {
                if (_monster == null || !_monster.isActiveAndEnabled || _monster.CurrentHealth <= 0f)
                {
                    ApplyStack(0f, _maxStacks);
                    _displayStack = 0f;
                    return;
                }

                _maxStacks = Mathf.Max(1, _monster.MaxLightStack);
                _targetStack = Mathf.Clamp(_monster.LightStack, 0, _maxStacks);
            }

            FollowModelCenter();
            if (_targetStack <= 0f)
            {
                _displayStack = 0f;
            }
            else
            {
                float step = _transitionSeconds <= 0f ? _maxStacks : _maxStacks * Time.deltaTime / _transitionSeconds;
                _displayStack = Mathf.MoveTowards(_displayStack, _targetStack, step);
            }

            ApplyStack(_displayStack, _maxStacks);
        }

        private void OnDisable()
        {
            if (_visual != null)
            {
                _visual.enabled = false;
            }

            _displayStack = 0f;
            _targetStack = 0f;
            _manual = false;
        }

        // External stack sources (for example bosses) can drive this without changing Monster.
        // Immediate application also allows isolated Editor previews without entering Play Mode.
        public void SetStack(int current, int maximum)
        {
            EnsureVisual();
            _manual = true;
            _maxStacks = Mathf.Max(1, maximum);
            _targetStack = Mathf.Clamp(current, 0, _maxStacks);
            _displayStack = _targetStack;
            FollowModelCenter();
            ApplyStack(_displayStack, _maxStacks);
        }

        public void FollowParentMonster()
        {
            _manual = false;
            BindParent();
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

        private void BindParent()
        {
            _monster = GetComponentInParent<Monster>();
            _bodyRenderers = _monster != null ? _monster.GetComponentsInChildren<Renderer>(true) : null;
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
                if (!(body is SkinnedMeshRenderer) && !(body is MeshRenderer)) continue;
                if (body.GetComponentInParent<MonsterLightMarkView>() != null) continue;
                if (body.GetComponentInParent<ParticleSystem>() != null) continue;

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
            // Place the billboard just in front of the body's bounding sphere.
            // The shader still tests scene depth, so opaque walls can hide it.
            float scale = Mathf.Max(0.001f, Mathf.Min(transform.lossyScale.x, transform.lossyScale.y));
            float cameraOffset = (bounds.extents.magnitude + 0.03f) / scale;
            _visual.GetPropertyBlock(_properties);
            _properties.SetFloat(CameraOffsetId, cameraOffset);
            _visual.SetPropertyBlock(_properties);
            _visual.localBounds = new Bounds(Vector3.zero, Vector3.one * (cameraOffset * 2f + 5f));
        }

        private void ApplyStack(float stack, int maximum)
        {
            _visual.GetPropertyBlock(_properties);
            _properties.SetFloat(StackId, stack);
            _properties.SetFloat(MaxStacksId, maximum);
            _visual.SetPropertyBlock(_properties);
            _visual.enabled = stack > 0f;
        }
    }
}
