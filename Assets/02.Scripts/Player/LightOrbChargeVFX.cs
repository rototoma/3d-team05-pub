using System.Collections;
using UnityEngine;

/// <summary>
/// 빛 모드 Q 시전 중 손을 머리 위로 든 오브가 발광하며 떨 때의 이펙트. 원점(0,0,0)이 오브 중심이다.
/// 오브의 자식으로 만들어 오브를 따라다닌다. 끝낼 때는 Release를 부른다. 입자 방출을 멈추고
/// 남은 입자가 사라질 때까지 기다렸다가 스스로 파괴된다.
/// </summary>
public class LightOrbChargeVFX : MonoBehaviour
{
    // Release 뒤 남은 입자를 기다리는 시간(초)
    [SerializeField] private float _releaseTime = 0.4f;

    private ParticleSystem[] _particles;
    private bool _isReleasing;

    private void Awake()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    /// <summary>방출을 멈추고 잠시 뒤 파괴한다. 이미 불렀다면 무시한다.</summary>
    public void Release()
    {
        if (_isReleasing)
        {
            return;
        }

        _isReleasing = true;
        foreach (ParticleSystem particle in _particles)
        {
            particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        Light glowLight = GetComponentInChildren<Light>();
        if (glowLight != null)
        {
            glowLight.enabled = false;
        }

        StartCoroutine(ReleaseRoutine());
    }

    private IEnumerator ReleaseRoutine()
    {
        yield return new WaitForSeconds(_releaseTime);
        Destroy(gameObject);
    }
}
