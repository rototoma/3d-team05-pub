using UnityEngine;

/// <summary>
/// 플레이어가 죽는 순간 그때의 모드(빛/어둠)에 맞는 사망 이펙트를 플레이어 몸에서 재생한다.
/// 이펙트는 플레이어 발밑에 생성되며 플레이어를 따라가지 않는다(쓰러진 자리에서 재생).
/// </summary>
[RequireComponent(typeof(PlayerStatus))]
public class PlayerDeathVFX : MonoBehaviour
{
    [SerializeField] private PlayerDeathEffect _lightEffectPrefab;
    [SerializeField] private PlayerDeathEffect _darkEffectPrefab;

    private PlayerStatus _status;
    private PlayerModeController _mode;
    private SkinnedMeshRenderer[] _skinnedRenderers;

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();
        _mode = GetComponent<PlayerModeController>();
        _skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);

        if (_lightEffectPrefab == null || _darkEffectPrefab == null)
        {
            Debug.LogWarning($"[{nameof(PlayerDeathVFX)}] 사망 이펙트 프리팹이 비어 있습니다.", this);
        }
    }

    private void OnEnable()
    {
        _status.Died += OnDied;
    }

    private void OnDisable()
    {
        _status.Died -= OnDied;
    }

    private void OnDied()
    {
        PlayerMode mode = _mode != null ? _mode.CurrentMode : PlayerMode.Light;
        PlayerDeathEffect prefab = mode == PlayerMode.Dark ? _darkEffectPrefab : _lightEffectPrefab;
        if (prefab == null) return;

        PlayerDeathEffect effect =
            Instantiate(prefab, transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        effect.Play(_skinnedRenderers);
    }
}