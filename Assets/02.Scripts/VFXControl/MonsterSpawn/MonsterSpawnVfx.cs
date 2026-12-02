using UnityEngine;
using UnityEngine.Events;

namespace Team05.Vfx
{
    /// <summary>소환 위치 예고와 등장 연출만 담당한다. 몬스터 생성은 Revealed에 연결한다.</summary>
    [DisallowMultipleComponent]
    public sealed class MonsterSpawnVfx : MonoBehaviour
    {
        private static readonly int AgeId = Shader.PropertyToID("_Age");
        private static readonly int RevealTimeId = Shader.PropertyToID("_RevealTime");

        [SerializeField] private Renderer _groundRing;
        [SerializeField] private Material _receiverMaskMaterial;
        [Min(0.1f)]
        [SerializeField] private float _groundDiameter = 3.2f;
        [Tooltip("소환 기준 높이 위아래로 투영하는 전체 깊이. 주변의 다른 층까지 닿지 않게 조절한다.")]
        [Min(0.1f)]
        [SerializeField] private float _projectionDepth = 3f;
        [SerializeField] private ParticleSystem[] _particles;
        [Tooltip("몬스터를 생성하거나 표시할 시점. 파티클의 Start Delay도 함께 맞춘다.")]
        [Min(0.01f)]
        [SerializeField] private float _revealDelay = 0.5f;
        [Min(0.02f)]
        [SerializeField] private float _duration = 1.1f;
        [Tooltip("끄면 재생 종료 시 비활성화한다. 풀에서 꺼내 활성화하면 처음부터 재생한다.")]
        [SerializeField] private bool _destroyWhenFinished = true;
        [SerializeField] private UnityEvent _revealed = new UnityEvent();
        [SerializeField] private UnityEvent _completed = new UnityEvent();

        private float _elapsed;
        private bool _isPlaying;
        private bool _hasRevealed;
        private int _playbackVersion;
        private MaterialPropertyBlock _properties;

        public float RevealDelay => _revealDelay;
        public float Duration => _duration;
        public UnityEvent Revealed => _revealed;
        public UnityEvent Completed => _completed;

        private void OnEnable()
        {
            Play();
        }

        /// <summary>활성 상태에서 재사용할 때 호출한다. 비활성 풀 오브젝트는 SetActive(true)를 사용한다.</summary>
        public void Play()
        {
            _playbackVersion++;
            _elapsed = 0f;
            _hasRevealed = false;
            _isPlaying = true;
            ApplyGround(0f);
            if (_particles == null) return;

            foreach (ParticleSystem particles in _particles)
            {
                if (particles == null) continue;
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.Play(false);
            }
        }

        private void Update()
        {
            if (!_isPlaying) return;
            Advance(Time.deltaTime);
        }

        private void Advance(float deltaTime)
        {
            _elapsed += Mathf.Max(0f, deltaTime);
            ApplyGround(_elapsed);
            int version = _playbackVersion;

            if (!_hasRevealed && _elapsed >= _revealDelay)
            {
                _hasRevealed = true;
                _revealed.Invoke();
                // 이벤트에서 취소·풀 반환·재시작된 재생을 계속 진행하지 않는다.
                if (!_isPlaying || _playbackVersion != version) return;
            }

            if (_elapsed < _duration) return;
            _isPlaying = false;
            _completed.Invoke();
            if (_playbackVersion != version || this == null || !gameObject.activeInHierarchy) return;

            if (_destroyWhenFinished)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyGround(float seconds)
        {
            if (_groundRing == null) return;
            _properties ??= new MaterialPropertyBlock();
            _groundRing.GetPropertyBlock(_properties);
            _properties.SetFloat(AgeId, seconds);
            _properties.SetFloat(RevealTimeId, _revealDelay);
            _groundRing.SetPropertyBlock(_properties);
            // 박스는 투영 범위다. 실제 표시는 깊이 버퍼로 복원한 지면 위치에 그린다.
            _groundRing.transform.localScale = new Vector3(_groundDiameter, _projectionDepth, _groundDiameter);
            _groundRing.transform.rotation = Quaternion.identity;
            _groundRing.enabled = seconds < _revealDelay + 0.35f;
            if (_groundRing.enabled)
            {
                MonsterSpawnGroundProjection.Register(this, _receiverMaskMaterial);
            }
            else
            {
                MonsterSpawnGroundProjection.Unregister(this);
            }
        }

        private void OnDisable()
        {
            _playbackVersion++;
            _isPlaying = false;
            if (_groundRing != null) _groundRing.enabled = false;
            MonsterSpawnGroundProjection.Unregister(this);
            if (_particles == null) return;

            foreach (ParticleSystem particles in _particles)
            {
                if (particles != null)
                {
                    particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void OnValidate()
        {
            _revealDelay = Mathf.Max(0.01f, _revealDelay);
            _duration = Mathf.Max(_revealDelay + 0.35f, _duration);
        }

#if UNITY_EDITOR
        /// <summary>씬을 실행하거나 이벤트를 발생시키지 않고 정지 화면을 검토한다.</summary>
        public void SetEditorPreviewTime(float seconds)
        {
            _isPlaying = false;
            ApplyGround(Mathf.Max(0f, seconds));
            if (_particles == null) return;

            foreach (ParticleSystem particles in _particles)
            {
                if (particles != null)
                {
                    particles.Simulate(Mathf.Max(0f, seconds), false, true, false);
                }
            }
        }
#endif
    }
}
