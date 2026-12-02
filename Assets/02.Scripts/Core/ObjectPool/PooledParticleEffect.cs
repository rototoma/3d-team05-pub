using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 풀에서 재사용하는 파티클 이펙트의 색조와 재생을 관리한다.
/// 처음 붙을 때 원본 색으로 ParticleHueTint를 한 번 만들어 두므로, 재사용해도 색이 누적되거나 이전 색이 남지 않는다.
/// 재생은 새로 생성했을 때와 같게 맞춘다: 남은 입자를 모두 지우고, Play On Awake인 파티클(서브 이미터 제외)만 처음부터 재생한다.
/// 프리펩에 미리 붙이지 않아도 ObjectSpawnManager.SpawnVfx가 처음 쓸 때 붙인다.
/// </summary>
public class PooledParticleEffect : MonoBehaviour
{
    private ParticleSystem[] _particles;
    private ParticleSystem[] _autoPlayParticles;
    private ParticleHueTint _tint;

    /// <summary>오브젝트에 붙은 PooledParticleEffect를 찾고, 없으면 붙인다.</summary>
    public static PooledParticleEffect GetOrAdd(GameObject target)
    {
        if (!target.TryGetComponent(out PooledParticleEffect effect))
        {
            effect = target.AddComponent<PooledParticleEffect>();
        }

        return effect;
    }

    private void Awake()
    {
        EnsureCached();
    }

    /// <summary>색조를 정하고(hasColor가 false면 원본 색) 파티클을 처음부터 다시 재생한다.</summary>
    public void Play(bool hasColor, Color color)
    {
        EnsureCached();

        if (hasColor)
        {
            _tint.Apply(color);
        }
        else
        {
            _tint.Restore();
        }

        foreach (ParticleSystem particle in _particles)
        {
            if (particle == null) continue;

            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // 서브 이미터는 따로 재생하면 제자리에서 방출되므로 부모 파티클이 방출하도록 둔다
        foreach (ParticleSystem particle in _autoPlayParticles)
        {
            if (particle == null) continue;

            particle.Play(false);
        }
    }

    private void EnsureCached()
    {
        if (_tint != null) return;

        _particles = GetComponentsInChildren<ParticleSystem>(true);
        _tint = new ParticleHueTint(_particles);

        HashSet<ParticleSystem> subEmitters = new HashSet<ParticleSystem>();
        foreach (ParticleSystem particle in _particles)
        {
            ParticleSystem.SubEmittersModule module = particle.subEmitters;
            if (!module.enabled) continue;

            for (int i = 0; i < module.subEmittersCount; i++)
            {
                ParticleSystem subEmitter = module.GetSubEmitterSystem(i);
                if (subEmitter != null)
                {
                    subEmitters.Add(subEmitter);
                }
            }
        }

        List<ParticleSystem> autoPlay = new List<ParticleSystem>();
        foreach (ParticleSystem particle in _particles)
        {
            if (particle.main.playOnAwake && !subEmitters.Contains(particle))
            {
                autoPlay.Add(particle);
            }
        }

        _autoPlayParticles = autoPlay.ToArray();
    }
}
