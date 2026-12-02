using UnityEngine;

/// <summary>
/// 맵 아래에 두는 낙하 감지 영역. 플레이어가 닿으면 피해를 주고 지정한 위치로 되돌린 뒤,
/// 일어서는 애니메이션(입력 차단)과 이펙트·사운드를 재생한다.
/// 플레이어는 CharacterController로 움직이므로 OnCollisionEnter가 아니라 트리거로 감지한다.
/// 콜라이더는 넓고 얇은 BoxCollider를 권장한다(Plane의 MeshCollider는 Convex가 아니면 트리거로 쓸 수 없다).
/// </summary>
[RequireComponent(typeof(Collider))]
public class FallRespawnZone : MonoBehaviour
{
    [Tooltip("플레이어를 옮길 위치·회전")]
    [SerializeField] private Transform _respawnPoint;

    [Tooltip("닿았을 때 받는 피해량. 무적 중이면 피해는 무시되고 이동만 한다.")]
    [SerializeField] private int _damage = 10;

    [Tooltip("이동한 순간부터 입력을 막는 시간(초). 이 동안 일어서는 애니메이션(0.9초)이 재생된다.")]
    [SerializeField] private float _inputBlockDuration = 1.5f;

    [Tooltip("이동한 순간부터 무적인 시간(초)")]
    [SerializeField] private float _invincibleDuration = 2f;

    [Header("연출 (비워 두면 재생하지 않음)")]
    [Tooltip("이동 후 플레이어 위치에 생성할 이펙트 프리팹. 재생이 끝나면 스스로 사라지도록 만든다.")]
    [SerializeField] private GameObject _respawnEffectPrefab;

    [Tooltip("이동 후 SoundManager로 재생할 효과음 키")]
    [SerializeField] private string _respawnSfxKey;

    private Collider _collider;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerStatus status = other.GetComponentInParent<PlayerStatus>();
        if (status == null) return;

        Respawn(status);
    }

    // 아주 빠르게 떨어지면(밀려나 지면을 뚫는 등) 한 번의 이동이 얇은 트리거를 건너뛰어 OnTriggerEnter가 오지 않는다.
    // 그러면 끝없이 떨어지므로, 영역 윗면보다 아래로 내려가 있으면 트리거와 같은 처리를 한다.
    private void FixedUpdate()
    {
        // Respawn Point가 없으면 OnTriggerEnter 쪽 경고로 충분하다. 여기서 매 스텝 경고를 반복하지 않는다
        if (_respawnPoint == null || _collider == null || !_collider.enabled || PlayerManager.Instance == null) return;

        Transform player = PlayerManager.Instance.Player;
        if (player == null) return;

        Bounds bounds = _collider.bounds;
        Vector3 position = player.position;
        bool isBelow = position.y < bounds.max.y;
        bool isInsideArea = position.x >= bounds.min.x && position.x <= bounds.max.x
            && position.z >= bounds.min.z && position.z <= bounds.max.z;
        if (!isBelow || !isInsideArea) return;

        if (player.TryGetComponent(out PlayerStatus status))
        {
            Respawn(status);
        }
    }

    private void Respawn(PlayerStatus status)
    {
        if (_respawnPoint == null)
        {
            Debug.LogWarning($"[{nameof(FallRespawnZone)}] Respawn Point가 할당되지 않아 플레이어를 옮기지 않습니다.", this);
            return;
        }

        Transform player = status.transform;

        // 회피·돌진 중에 떨어졌다면 동작을 먼저 끝낸다. 남은 이동이 옮긴 위치에서 이어지지 않게 하고 회피 무적도 푼다.
        if (player.TryGetComponent(out PlayerDodge dodge))
        {
            dodge.Interrupt();
        }

        if (player.TryGetComponent(out DarkStrongAttack darkStrong))
        {
            darkStrong.Interrupt();
        }

        DamageResult result = status.TakeDamage(new DamageInfo(_damage, attacker: gameObject, hitPoint: player.position));

        TeleportPlayer(player);

        if (result.IsKilled) return;

        // 낙하 피해를 먼저 준 뒤에 무적을 건다. 무적을 먼저 걸면 낙하 피해가 무시된다.
        status.GrantInvincibility(_invincibleDuration);

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.StartRespawn(_inputBlockDuration);
        }

        if (_respawnEffectPrefab != null)
        {
            Instantiate(_respawnEffectPrefab, player.position, player.rotation);
        }

        if (!string.IsNullOrEmpty(_respawnSfxKey))
        {
            SoundManager.PlaySfx(_respawnSfxKey);
        }
    }

    // CharacterController가 켜져 있으면 다음 이동 때 예전 위치로 되돌리므로, 잠깐 끄고 옮긴 뒤 다시 켠다.
    private void TeleportPlayer(Transform player)
    {
        CharacterController controller = player.GetComponent<CharacterController>();
        bool wasControllerEnabled = controller != null && controller.enabled;

        if (wasControllerEnabled)
        {
            controller.enabled = false;
        }

        player.SetPositionAndRotation(_respawnPoint.position, _respawnPoint.rotation);

        if (wasControllerEnabled)
        {
            controller.enabled = true;
        }
    }
}
