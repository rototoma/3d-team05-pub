using System;
using UnityEngine;

/// <summary>
/// 플레이어가 들어오면 알리는 구역. 튜토리얼 ReachZone 단계가 듣는다.
/// 같은 오브젝트의 Collider 범위 안에 플레이어 위치가 들어왔는지 매 프레임 확인한다.
/// 트리거 이벤트를 쓰지 않는 이유: CharacterController는 Move로 움직일 때만 트리거를 알리므로
/// 낙하 리스폰·순간이동처럼 위치를 직접 옮기면 놓친다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialTriggerZone : MonoBehaviour
{
    // 발밑 좌표는 바닥 경계에 걸칠 수 있으므로 조금 올려서 잰다.
    private static readonly Vector3 CheckOffset = new Vector3(0f, 0.5f, 0f);

    private Collider _collider;

    /// <summary>플레이어가 이 구역에 들어온 순간 호출된다.</summary>
    public event Action<TutorialTriggerZone> Entered;

    /// <summary>플레이어가 지금 구역 안에 있는지. 단계가 시작될 때 이미 들어와 있는 경우를 확인할 때 쓴다.</summary>
    public bool IsPlayerInside { get; private set; }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return;

        bool isInside = _collider.bounds.Contains(PlayerManager.Instance.Player.position + CheckOffset);
        if (isInside == IsPlayerInside) return;

        IsPlayerInside = isInside;
        if (isInside)
        {
            Entered?.Invoke(this);
        }
    }
}
