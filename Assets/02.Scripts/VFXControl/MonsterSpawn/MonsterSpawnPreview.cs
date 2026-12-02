using UnityEngine;

namespace Team05.Vfx
{
    /// <summary>전용 데모 씬용. 게임 몬스터와 AI를 건드리지 않고 모델의 등장만 보여준다.</summary>
    public sealed class MonsterSpawnPreview : MonoBehaviour
    {
        [SerializeField] private MonsterSpawnVfx _effect;
        [SerializeField] private Transform _model;
        [Min(1.5f)]
        [SerializeField] private float _repeatInterval = 2.2f;
        private float _elapsed;

        private void Start()
        {
            RestartPreview();
        }

        private void Update()
        {
            if (_effect == null || _model == null) return;
            _elapsed += Time.deltaTime;
            SetModelTime(_elapsed);

            if (_elapsed >= Mathf.Max(_effect.Duration + 0.2f, _repeatInterval))
            {
                RestartPreview();
            }
        }

        [ContextMenu("Restart Preview")]
        public void RestartPreview()
        {
            if (_effect == null || _model == null) return;
            _elapsed = 0f;
            _model.gameObject.SetActive(false);

            if (_effect.gameObject.activeSelf)
            {
                _effect.Play();
            }
            else
            {
                _effect.gameObject.SetActive(true);
            }
        }

        private void SetModelTime(float seconds)
        {
            bool visible = seconds >= _effect.RevealDelay;
            _model.gameObject.SetActive(visible);
            float pop = Mathf.SmoothStep(0.78f, 1f, (seconds - _effect.RevealDelay) / 0.16f);
            _model.localScale = Vector3.one * pop;
        }

#if UNITY_EDITOR
        public void SetEditorPreviewTime(float seconds)
        {
            _effect.SetEditorPreviewTime(seconds);
            SetModelTime(seconds);
        }
#endif
    }
}
