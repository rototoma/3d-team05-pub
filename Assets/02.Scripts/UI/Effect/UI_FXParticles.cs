using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// UI Image를 풀링해 입자처럼 움직이는 도우미. Overlay 캔버스에서는 ParticleSystem이 보이지 않으므로 Image를 쓴다.
// 증강 보드는 시간이 멈춘 채(timeScale 0) 보이므로 모든 입자는 실제 시간(unscaled)으로 움직인다.
// 입자 하나는 진행도(0→1) 트윈 하나로 위치·크기·회전·투명도를 함께 움직여 트윈 수를 줄인다.
public class UI_FXParticles
{
    public struct Particle
    {
        public Sprite Sprite;
        public Color Color;
        public Vector2 Position; // 레이어 가운데 기준 위치(px)
        public Vector2 Drift; // 수명 동안 움직이는 거리(px)
        public float Size;
        public float Lifetime;
        public float EndScale; // 수명이 끝날 때의 크기 배율
        public float Spin; // 수명 동안 도는 각도(도)
    }

    private const float FadeInRatio = 0.15f;

    private readonly RectTransform _layer;
    private readonly Material _material;
    private readonly Stack<Image> _pool = new Stack<Image>();
    private readonly List<Image> _live = new List<Image>();

    public RectTransform Layer => _layer;

    public UI_FXParticles(RectTransform layer, Material material)
    {
        _layer = layer;
        _material = material;
    }

    public void Emit(Particle info)
    {
        if (_layer == null || info.Sprite == null || info.Lifetime <= 0f) return;

        Image particle = GetParticle();
        RectTransform rect = particle.rectTransform;
        float startAngle = Random.Range(0f, 360f);

        particle.sprite = info.Sprite;
        rect.anchoredPosition = info.Position;
        rect.sizeDelta = new Vector2(info.Size, info.Size);
        rect.localScale = Vector3.one;
        rect.localEulerAngles = new Vector3(0f, 0f, startAngle);
        particle.color = UI_FXUtil.WithAlpha(info.Color, 0f);
        particle.gameObject.SetActive(true);
        _live.Add(particle);

        float progress = 0f;
        DOTween.To(() => progress, value =>
            {
                progress = value;
                Apply(particle, rect, value, info, startAngle);
            }, 1f, info.Lifetime)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetTarget(particle)
            .SetLink(particle.gameObject)
            .OnComplete(() => Release(particle));
    }

    // 살아 있는 입자를 모두 즉시 거둔다.
    public void Clear()
    {
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            Image particle = _live[i];
            if (particle == null) continue;

            DOTween.Kill(particle);
            particle.gameObject.SetActive(false);
            _pool.Push(particle);
        }

        _live.Clear();
    }

    private static void Apply(Image particle, RectTransform rect, float t, Particle info, float startAngle)
    {
        float move = 1f - (1f - t) * (1f - t) * (1f - t); // OutCubic
        rect.anchoredPosition = info.Position + info.Drift * move;

        float scale = Mathf.Lerp(1f, info.EndScale, t * t);
        rect.localScale = new Vector3(scale, scale, 1f);
        rect.localEulerAngles = new Vector3(0f, 0f, startAngle + info.Spin * t);

        // 짧게 나타났다가 천천히 사라진다.
        float fade;
        if (t < FadeInRatio)
        {
            fade = t / FadeInRatio;
        }
        else
        {
            float fadeOut = (t - FadeInRatio) / (1f - FadeInRatio);
            fade = 1f - fadeOut * fadeOut;
        }

        particle.color = UI_FXUtil.WithAlpha(info.Color, info.Color.a * fade);
    }

    private Image GetParticle()
    {
        while (_pool.Count > 0)
        {
            Image pooled = _pool.Pop();
            if (pooled != null) return pooled;
        }

        return UI_FXUtil.CreateImage("FX_Particle", _layer, null, Color.clear, _material, Vector2.one);
    }

    private void Release(Image particle)
    {
        if (particle == null) return;

        _live.Remove(particle);
        particle.gameObject.SetActive(false);
        _pool.Push(particle);
    }
}
