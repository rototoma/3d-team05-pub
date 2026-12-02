using System.Collections.Generic;
using UnityEngine;

public class UI_AugmentBar : MonoBehaviour
{
    [SerializeField] private UI_AugmentSlot _slotPrefab;

    private Dictionary<AugmentationDataSO, UI_AugmentSlot> _augmentSlots = new Dictionary<AugmentationDataSO, UI_AugmentSlot>();

    public void CreateSlot(AugmentationDataSO data, int count)
    {
        if (_augmentSlots.TryGetValue(data, out UI_AugmentSlot existingSlot))
        {
            existingSlot.SetStackCount(count); // 또는 기존 슬롯 재사용 방식에 맞게 처리
            return;
        }

        UI_AugmentSlot slot = Instantiate(_slotPrefab, transform);
        slot.Init(data.Image, count);
        _augmentSlots.Add(data, slot);
    }

    public void UpdateCount(AugmentationDataSO data, int count)
    {
        if (!_augmentSlots.TryGetValue(data, out UI_AugmentSlot slot)) return;

        slot.SetStackCount(count);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
