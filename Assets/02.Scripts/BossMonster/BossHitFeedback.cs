using UnityEngine;

public class BossHitFeedback : MonoBehaviour
{
    [SerializeField] private BossStatus _status;
    [SerializeField] private GameObject _lightHitPrefab;
    [SerializeField] private GameObject _darkHitPrefab;
    [SerializeField] private GameObject _lightBurstPrefab;
    [SerializeField, Min(0.01f)] private float _lifetime = 5f;

    private BossLightStackModule _lightStack;
    private Collider[] _colliders;
    private Vector3 _lastHitPoint;

    private void Awake()
    {
        if (_status == null)
        {
            _status = GetComponentInParent<BossStatus>();
        }

        _lightStack = _status != null ? _status.GetComponent<BossLightStackModule>() : null;
        if (_status == null || _lightStack == null)
        {
            Debug.LogWarning($"[{nameof(BossHitFeedback)}] 보스 상태 또는 빛 스택 컴포넌트를 찾을 수 없습니다.", this);
            enabled = false;
            return;
        }

        _colliders = _status.GetComponentsInChildren<Collider>(true);
    }

    private void OnEnable()
    {
        if (_status == null || _lightStack == null) return;

        _status.OnHit += HandleDamage;
        _lightStack.OnLightBurst += HandleBurst;
    }

    private void OnDisable()
    {
        if (_status == null || _lightStack == null) return;

        _status.OnHit -= HandleDamage;
        _lightStack.OnLightBurst -= HandleBurst;
    }

    private void HandleDamage(DamageInfo damageInfo)
    {
        if (damageInfo.IsExplosion) return;

        _lastHitPoint = GetHitPoint(damageInfo);
        GameObject prefab = damageInfo.Type == DamageType.Light ? _lightHitPrefab
            : damageInfo.Type == DamageType.Dark ? _darkHitPrefab : null;
        ObjectSpawnManager.SpawnVfx(prefab, _lastHitPoint, Quaternion.identity, _lifetime);
    }

    private void HandleBurst(int consumedStack)
    {
        ObjectSpawnManager.SpawnVfx(_lightBurstPrefab, _lastHitPoint, Quaternion.identity, _lifetime);
    }

    private Vector3 GetHitPoint(DamageInfo damageInfo)
    {
        if (damageInfo.HitPoint != Vector3.zero) return damageInfo.HitPoint;
        if (damageInfo.Attacker == null) return _status.transform.position;

        Vector3 origin = damageInfo.Attacker.transform.position;
        Vector3 closest = _status.transform.position;
        float closestDistance = float.PositiveInfinity;
        foreach (Collider targetCollider in _colliders)
        {
            if (targetCollider == null || !targetCollider.enabled || !targetCollider.gameObject.activeInHierarchy) continue;
            if (targetCollider.transform.IsChildOf(transform)) continue;

            Vector3 point = targetCollider.ClosestPoint(origin);
            float distance = (point - origin).sqrMagnitude;
            if (distance < closestDistance)
            {
                closest = point;
                closestDistance = distance;
            }
        }

        return closest;
    }
}
