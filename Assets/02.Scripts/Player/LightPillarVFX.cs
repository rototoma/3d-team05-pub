using System.Collections;
using UnityEngine;

/// <summary>
/// 빛 모드 Q 궤도 광선 이펙트. 바닥에 깔리는 장판과 위로 뻗는 빛기둥, 떠오르는 빛 입자로 이루어진다.
/// 원점(0,0,0)이 기둥 중심의 바닥이므로 바닥 위치에 두고 쓰고, 반경은 오브젝트의 가로(x, z) 스케일로 정한다.
/// 끝낼 때는 Release를 부른다. 입자 방출을 멈추고 기둥이 가늘어지며 사라진 뒤 스스로 파괴된다.
/// </summary>
public class LightPillarVFX : MonoBehaviour
{
    [SerializeField] private float _releaseTime = 0.25f;

    private ParticleSystem[] _particles;
    private bool _isReleasing;

    private void Awake()
    {
        _particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    /// <summary>
    /// 기둥을 서서히 걷어 내고 파괴한다. 이미 불렀다면 무시한다.
    /// 부른 뒤에는 가로 스케일을 직접 줄이므로 바깥에서 스케일을 더 건드리지 않는다.
    /// </summary>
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

        StartCoroutine(ReleaseRoutine());
    }

    private IEnumerator ReleaseRoutine()
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;
        while (elapsed < _releaseTime)
        {
            elapsed += Time.deltaTime;
            float shrink = 1f - Mathf.Clamp01(elapsed / _releaseTime);
            transform.localScale = new Vector3(start.x * shrink, start.y, start.z * shrink);
            yield return null;
        }

        Destroy(gameObject);
    }
}
