using DG.Tweening;
using UnityEngine;

// 불꽃과 빛 알갱이. 켜지거나 터지면 불꽃이 사방으로 튀고, 켜져 있는 동안 주변에 작은 빛 알갱이가 계속 나타났다 사라진다.
public class LightMarkerSparkFX : LightMarkerFX
{
    [Header("구성")]
    [Tooltip("불꽃 입자를 붙일 곳. 칸 가운데")]
    [SerializeField] private RectTransform _layer;
    [SerializeField] private Material _material;
    [SerializeField] private Sprite _sprite;

    [Header("불꽃")]
    [SerializeField] private Color _sparkColor = new Color(1f, 0.88f, 0.54f, 1f);
    [SerializeField] private Vector2 _sparkSize = new Vector2(6f, 10f);

    [Header("켜짐 불꽃")]
    [SerializeField] private int _onSparkCount = 5;
    [SerializeField] private Vector2 _onSparkDistance = new Vector2(18f, 34f);
    [SerializeField] private Vector2 _onSparkLifetime = new Vector2(0.35f, 0.6f);

    [Header("폭발 불꽃")]
    [SerializeField] private int _burstSparkCount = 10;
    [SerializeField] private Vector2 _burstSparkDistance = new Vector2(30f, 60f);
    [SerializeField] private Vector2 _burstSparkLifetime = new Vector2(0.45f, 0.8f);

    [Header("켜진 동안 빛 알갱이")]
    [Tooltip("알갱이가 하나씩 나오는 간격(초)")]
    [SerializeField] private float _moteInterval = 0.25f;
    [Tooltip("칸 가운데에서 알갱이가 나타나는 거리(px)")]
    [SerializeField] private Vector2 _moteRadius = new Vector2(8f, 18f);
    [Tooltip("수명 동안 위로 떠오르는 거리(px)")]
    [SerializeField] private Vector2 _moteRise = new Vector2(6f, 14f);
    [SerializeField] private Vector2 _moteSize = new Vector2(4f, 7f);
    [SerializeField] private Vector2 _moteLifetime = new Vector2(0.6f, 1f);
    [SerializeField] private Color _moteColor = new Color(1f, 0.97f, 0.88f, 1f);

    private UI_FXParticles _particles;
    private Tween _moteTween;

    public override void PlayOn()
    {
        Kill();
        EmitSparks(_onSparkCount, _onSparkDistance, _onSparkLifetime);
        StartMotes();
    }

    public override void PlayOff()
    {
        Kill();
    }

    public override void PlayBurst()
    {
        Kill();
        EmitSparks(_burstSparkCount, _burstSparkDistance, _burstSparkLifetime);
    }

    public override void Snap(bool on)
    {
        Kill();
        _particles?.Clear();

        if (on) StartMotes();
    }

    // 빛 알갱이만 멈춘다. 이미 나온 불꽃과 알갱이는 스스로 사라지게 둔다.
    public override void Kill()
    {
        _moteTween?.Kill();
        _moteTween = null;
    }

    public override void ForgetCreatedObjects()
    {
        _particles = null;
    }

    private UI_FXParticles GetParticles()
    {
        if (_particles == null && _layer != null) _particles = new UI_FXParticles(_layer, _material);
        return _particles;
    }

    // 켜져 있는 동안 간격마다 빛 알갱이를 하나씩 내보낸다.
    private void StartMotes()
    {
        if (GetParticles() == null || _sprite == null || _moteInterval <= 0f) return;

        _moteTween = DOVirtual.DelayedCall(_moteInterval, EmitMote, ignoreTimeScale: true)
            .SetLoops(-1, LoopType.Restart)
            .SetLink(gameObject, LinkBehaviour.PauseOnDisablePlayOnEnable);
    }

    // 칸 주변 아무 곳에 작은 빛 알갱이가 나타나 살짝 떠오르며 사라진다.
    private void EmitMote()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(_moteRadius.x, _moteRadius.y);

        GetParticles()?.Emit(new UI_FXParticles.Particle
        {
            Sprite = _sprite,
            Color = _moteColor,
            Position = offset,
            Drift = new Vector2(Random.Range(-3f, 3f), Random.Range(_moteRise.x, _moteRise.y)),
            Size = Random.Range(_moteSize.x, _moteSize.y),
            Lifetime = Random.Range(_moteLifetime.x, _moteLifetime.y),
            EndScale = 0.4f,
            Spin = Random.Range(-90f, 90f),
        });
    }

    private void EmitSparks(int count, Vector2 distance, Vector2 lifetime)
    {
        UI_FXParticles particles = GetParticles();
        if (particles == null || _sprite == null) return;

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            particles.Emit(new UI_FXParticles.Particle
            {
                Sprite = _sprite,
                Color = _sparkColor,
                Position = Vector2.zero,
                Drift = direction * Random.Range(distance.x, distance.y),
                Size = Random.Range(_sparkSize.x, _sparkSize.y),
                Lifetime = Random.Range(lifetime.x, lifetime.y),
                EndScale = 0.3f,
                Spin = Random.Range(-180f, 180f),
            });
        }
    }
}
