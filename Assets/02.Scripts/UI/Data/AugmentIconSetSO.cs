using System;
using UnityEngine;

/// <summary>
/// 증강 카드에 데이터(AugmentationDataSO.Image) 대신 쓸 아이콘 묶음. 예: 투톤 아이콘 세트.
/// 증강 데이터는 여러 씬이 함께 쓰므로, 특정 UI에서만 다른 아이콘을 보여 줄 때 데이터를 고치지 않고 이 에셋을 카드(UI_Augmentation)에 연결한다.
/// 생성: Project 창 우클릭 → Create → Data → UI → Augment Icon Set.
/// </summary>
[CreateAssetMenu(fileName = "AugmentIconSet", menuName = "Data/UI/Augment Icon Set")]
public class AugmentIconSetSO : ScriptableObject
{
    [Serializable]
    private struct Entry
    {
        public AugmentationDataSO Augmentation;
        public Sprite Icon;
    }

    [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

    /// <summary>augmentation에 지정된 아이콘이 있으면 돌려준다.</summary>
    public bool TryGetIcon(AugmentationDataSO augmentation, out Sprite icon)
    {
        foreach (Entry entry in _entries)
        {
            if (entry.Augmentation == augmentation && entry.Icon != null)
            {
                icon = entry.Icon;
                return true;
            }
        }

        icon = null;
        return false;
    }
}
