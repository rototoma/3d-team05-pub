using UnityEngine;

/// <summary>
/// 보스 투사체(BossProjectile)가 닿은 자리에서 터질 때 폭발음을 재생한다. 투사체 프리팹에 함께 붙인다.
/// 재생은 SoundManager(키 → SoundLibrarySO)에 맡긴다. 수명이 다해 사라질 때는 재생하지 않는다.
///
/// 부채꼴 탄막은 구체 수십 개가 거의 동시에 터지므로, 모든 구체가 함께 쓰는 마지막 재생 시각을 두고
/// Min Interval 안에 다시 터진 폭발은 소리를 내지 않는다. 같은 키끼리만 묶이는 것이 아니라 이 컴포넌트 전체가 함께 묶인다.
/// </summary>
[RequireComponent(typeof(BossProjectile))]
public class OrbSoundModule : MonoBehaviour
{
    private static float _lastPlayTime = float.NegativeInfinity;

    [Tooltip("폭발음 키 (SoundLibrarySO). 비워 두면 재생하지 않는다")]
    [SerializeField] private string _explodeKey = "Boss_OrbExplode";
    [Tooltip("이 시간(초) 안에 다시 터진 구체는 폭발음을 내지 않는다. 모든 구체가 함께 쓴다")]
    [Min(0f)]
    [SerializeField] private float _minInterval = 0.08f;

    private BossProjectile _projectile;

    // Domain Reload를 끈 채 플레이를 다시 시작해도 이전 플레이의 시각이 남지 않게 한다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _lastPlayTime = float.NegativeInfinity;
    }

    private void Awake()
    {
        _projectile = GetComponent<BossProjectile>();
    }

    private void OnEnable()
    {
        if (_projectile != null)
        {
            _projectile.Exploded += HandleExploded;
        }
    }

    private void OnDisable()
    {
        if (_projectile != null)
        {
            _projectile.Exploded -= HandleExploded;
        }
    }

    private void HandleExploded(Vector3 position)
    {
        if (string.IsNullOrEmpty(_explodeKey)) return;

        float now = Time.time;
        if (now - _lastPlayTime < _minInterval) return;

        _lastPlayTime = now;
        SoundManager.PlaySfx(_explodeKey);
    }
}
