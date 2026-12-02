using UnityEngine;

/// <summary>
/// 파티클 시스템들의 색조(Hue)를 대상 색의 색조로 바꾸고, 채도는 원본 채도 × 대상 채도로 낮춘다.
/// 원본 VFX가 진한 색이어도 대상 색이 연하면 결과도 연해진다 (대상 채도가 1이면 원본 채도 그대로).
/// 각 색의 밝기(HDR 포함)·알파는 원본 그대로 둔다.
/// 대상: main.startColor, customData의 Color 모드 스트림(Custom1·Custom2), colorOverLifetime(켜져 있을 때),
/// trails의 colorOverLifetime·colorOverTrail(켜져 있을 때).
/// 생성할 때 원본 색을 저장해 두고, Apply할 때마다 원본에서 새로 계산하므로 여러 번 적용해도 색이 누적되지 않는다.
/// </summary>
public class ParticleHueTint
{
    private const float MinTargetSaturation = 0.01f;     // 이보다 채도가 낮은 대상 색(흰색·회색)은 색조가 없으므로 원본 색으로 되돌린다

    private static readonly ParticleSystemCustomData[] CustomDataStreams = { ParticleSystemCustomData.Custom1, ParticleSystemCustomData.Custom2 };

    private readonly Entry[] _entries;

    private class Entry
    {
        public ParticleSystem Particle;
        public ParticleSystem.MinMaxGradient StartColor;
        public bool[] HasCustomColor;
        public ParticleSystem.MinMaxGradient[] CustomColors;
        public bool HasLifetimeColor;
        public ParticleSystem.MinMaxGradient LifetimeColor;
        public bool HasTrailColor;
        public ParticleSystem.MinMaxGradient TrailLifetimeColor;
        public ParticleSystem.MinMaxGradient TrailColor;
    }

    public ParticleHueTint(ParticleSystem[] particles)
    {
        if (particles == null)
        {
            _entries = new Entry[0];
            return;
        }

        _entries = new Entry[particles.Length];
        for (int i = 0; i < particles.Length; i++)
        {
            _entries[i] = CreateEntry(particles[i]);
        }
    }

    /// <summary>
    /// 모든 대상 색의 색조를 target의 색조로 바꾸고, 채도에 target의 채도를 곱한다. target의 밝기는 쓰지 않는다.
    /// </summary>
    public void Apply(Color target)
    {
        Color.RGBToHSV(target, out float hue, out float saturation, out _);
        if (saturation < MinTargetSaturation)
        {
            Restore();
            return;
        }

        foreach (Entry entry in _entries)
        {
            if (entry.Particle == null) continue;

            ParticleSystem.MainModule main = entry.Particle.main;
            main.startColor = ShiftHue(entry.StartColor, hue, saturation);

            ParticleSystem.CustomDataModule customData = entry.Particle.customData;
            for (int i = 0; i < CustomDataStreams.Length; i++)
            {
                if (entry.HasCustomColor[i])
                {
                    customData.SetColor(CustomDataStreams[i], ShiftHue(entry.CustomColors[i], hue, saturation));
                }
            }

            if (entry.HasLifetimeColor)
            {
                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = entry.Particle.colorOverLifetime;
                colorOverLifetime.color = ShiftHue(entry.LifetimeColor, hue, saturation);
            }

            if (entry.HasTrailColor)
            {
                ParticleSystem.TrailModule trails = entry.Particle.trails;
                trails.colorOverLifetime = ShiftHue(entry.TrailLifetimeColor, hue, saturation);
                trails.colorOverTrail = ShiftHue(entry.TrailColor, hue, saturation);
            }
        }
    }

    /// <summary>
    /// 저장해 둔 원본 색으로 되돌린다.
    /// </summary>
    public void Restore()
    {
        foreach (Entry entry in _entries)
        {
            if (entry.Particle == null) continue;

            ParticleSystem.MainModule main = entry.Particle.main;
            main.startColor = entry.StartColor;

            ParticleSystem.CustomDataModule customData = entry.Particle.customData;
            for (int i = 0; i < CustomDataStreams.Length; i++)
            {
                if (entry.HasCustomColor[i])
                {
                    customData.SetColor(CustomDataStreams[i], entry.CustomColors[i]);
                }
            }

            if (entry.HasLifetimeColor)
            {
                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = entry.Particle.colorOverLifetime;
                colorOverLifetime.color = entry.LifetimeColor;
            }

            if (entry.HasTrailColor)
            {
                ParticleSystem.TrailModule trails = entry.Particle.trails;
                trails.colorOverLifetime = entry.TrailLifetimeColor;
                trails.colorOverTrail = entry.TrailColor;
            }
        }
    }

    private static Entry CreateEntry(ParticleSystem particle)
    {
        var entry = new Entry
        {
            Particle = particle,
            HasCustomColor = new bool[CustomDataStreams.Length],
            CustomColors = new ParticleSystem.MinMaxGradient[CustomDataStreams.Length]
        };

        if (particle == null) return entry;

        // 모듈에서 읽은 Gradient는 파티클 시스템의 실제 값과 연결되어 있어, 나중에 모듈 색을 바꾸면 함께 바뀐다.
        // 원본으로 되돌릴 수 있도록 모두 복사해서 저장한다
        entry.StartColor = Copy(particle.main.startColor);

        ParticleSystem.CustomDataModule customData = particle.customData;
        if (customData.enabled)
        {
            for (int i = 0; i < CustomDataStreams.Length; i++)
            {
                if (customData.GetMode(CustomDataStreams[i]) == ParticleSystemCustomDataMode.Color)
                {
                    entry.HasCustomColor[i] = true;
                    entry.CustomColors[i] = Copy(customData.GetColor(CustomDataStreams[i]));
                }
            }
        }

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particle.colorOverLifetime;
        if (colorOverLifetime.enabled)
        {
            entry.HasLifetimeColor = true;
            entry.LifetimeColor = Copy(colorOverLifetime.color);
        }

        ParticleSystem.TrailModule trails = particle.trails;
        if (trails.enabled)
        {
            entry.HasTrailColor = true;
            entry.TrailLifetimeColor = Copy(trails.colorOverLifetime);
            entry.TrailColor = Copy(trails.colorOverTrail);
        }

        return entry;
    }

    private static ParticleSystem.MinMaxGradient ShiftHue(ParticleSystem.MinMaxGradient source, float hue, float saturation)
    {
        switch (source.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(ShiftHue(source.color, hue, saturation));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(ShiftHue(source.colorMin, hue, saturation), ShiftHue(source.colorMax, hue, saturation));
            case ParticleSystemGradientMode.Gradient:
                return new ParticleSystem.MinMaxGradient(ShiftHue(source.gradient, hue, saturation));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(ShiftHue(source.gradientMin, hue, saturation), ShiftHue(source.gradientMax, hue, saturation));
            case ParticleSystemGradientMode.RandomColor:
                var randomColor = new ParticleSystem.MinMaxGradient(ShiftHue(source.gradient, hue, saturation));
                randomColor.mode = ParticleSystemGradientMode.RandomColor;
                return randomColor;
            default:
                return source;
        }
    }

    private static ParticleSystem.MinMaxGradient Copy(ParticleSystem.MinMaxGradient source)
    {
        switch (source.mode)
        {
            case ParticleSystemGradientMode.Gradient:
                return new ParticleSystem.MinMaxGradient(Copy(source.gradient));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(Copy(source.gradientMin), Copy(source.gradientMax));
            case ParticleSystemGradientMode.RandomColor:
                var randomColor = new ParticleSystem.MinMaxGradient(Copy(source.gradient));
                randomColor.mode = ParticleSystemGradientMode.RandomColor;
                return randomColor;
            default:
                return source;
        }
    }

    private static Gradient Copy(Gradient source)
    {
        if (source == null) return null;

        var result = new Gradient
        {
            mode = source.mode,
            colorSpace = source.colorSpace
        };
        result.SetKeys(source.colorKeys, source.alphaKeys);
        return result;
    }

    // 그라디언트는 색 키만 바꾸고 알파 키·보간 모드·색 공간은 그대로 둔다
    private static Gradient ShiftHue(Gradient source, float hue, float saturation)
    {
        if (source == null) return null;

        GradientColorKey[] colorKeys = source.colorKeys;
        for (int i = 0; i < colorKeys.Length; i++)
        {
            colorKeys[i].color = ShiftHue(colorKeys[i].color, hue, saturation);
        }

        var result = new Gradient
        {
            mode = source.mode,
            colorSpace = source.colorSpace
        };
        result.SetKeys(colorKeys, source.alphaKeys);
        return result;
    }

    // 색조는 대상 색조로, 채도는 원본 채도 × 대상 채도로 바꾸고 밝기는 원본 그대로 둔다. 밝기가 1을 넘는 HDR 색도 유지한다
    private static Color ShiftHue(Color source, float hue, float saturation)
    {
        Color.RGBToHSV(source, out _, out float sourceSaturation, out float value);
        Color result = Color.HSVToRGB(hue, sourceSaturation * saturation, value, true);
        result.a = source.a;
        return result;
    }
}
