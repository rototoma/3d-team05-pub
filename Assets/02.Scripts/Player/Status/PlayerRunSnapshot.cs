using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 씬을 넘어갈 때(일반 스테이지 → 보스 스테이지) 이어 가야 하는 플레이어의 런 상태.
/// 넘어가기 직전에 PlayerManager.SaveRunState가 Saved에 담고, 다음 씬의 PlayerManager가 Start에서 꺼내 복원한 뒤 비운다.
/// </summary>
public class PlayerRunSnapshot
{
    /// <summary>다음 씬에서 복원할 상태. 없으면 null</summary>
    public static PlayerRunSnapshot Saved { get; set; }

    // 도메인 리로드를 끈 에디터에서도 이전 플레이의 상태가 남지 않게 한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Saved = null;
    }

    // PlayerStatus
    public int Level;
    public float CurrentExp;
    public float CurrentHp;

    // PlayerModeController
    public PlayerMode Mode;

    // PlayerAugmentation
    public readonly List<KeyValuePair<AugmentationDataSO, int>> Augmentations =
        new List<KeyValuePair<AugmentationDataSO, int>>();

    // 스킬 쿨타임·회피 충전은 담지 않는다. 스테이지가 바뀌면 한 번도 쓰지 않은 상태로 시작한다.
}