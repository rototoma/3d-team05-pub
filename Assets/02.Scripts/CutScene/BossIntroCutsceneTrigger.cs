using UnityEngine;

/// <summary>
/// 플레이어가 들어오면 보스 등장 컷신을 재생하는 트리거. 한 번 발동하면 Collider를 꺼서 다시 발동하지 않는다.
/// 플레이어 판별은 PlayerManager가 가진 플레이어 Transform으로 한다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BossIntroCutsceneTrigger : MonoBehaviour
{
    [SerializeField] private BossIntroCutscene _cutscene;

    private Collider _trigger;

    private void Awake()
    {
        _trigger = GetComponent<Collider>();

        if (_cutscene == null)
        {
            Debug.LogError($"[{nameof(BossIntroCutsceneTrigger)}] BossIntroCutscene이 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!enabled) return;

        Transform player = PlayerManager.Instance != null ? PlayerManager.Instance.Player : null;
        if (player == null)
        {
            Debug.LogWarning($"[{nameof(BossIntroCutsceneTrigger)}] PlayerManager 또는 플레이어가 없어 컷신을 시작하지 않습니다.", this);
            return;
        }

        if (other.transform != player && !other.transform.IsChildOf(player)) return;

        _trigger.enabled = false;
        _cutscene.Play();
    }
}
