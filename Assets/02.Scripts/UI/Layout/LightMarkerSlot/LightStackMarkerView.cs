using System.Collections.Generic;
using UnityEngine;

// 보스 빛 스택 표시. 최대 스택 수만큼 PlaceHolder를 배치하고, 현재 스택 수만큼 앞에서부터 Marker를 켠다.
public class LightStackMarkerView : MonoBehaviour
{
    [SerializeField] private LightStackMarkerSlot _placeHolderPrefab;

    private readonly List<LightStackMarkerSlot> _slots = new List<LightStackMarkerSlot>();

    // 최대 스택 수만큼 PlaceHolder를 배치한다. 이미 있는 칸은 재사용하고 모자라거나 남는 만큼만 만들거나 지운다.
    // 모든 Marker는 꺼진 상태로 시작한다.
    public void Initialize(int maxStack)
    {
        maxStack = Mathf.Max(0, maxStack);

        while (_slots.Count > maxStack)
        {
            int last = _slots.Count - 1;
            RemoveSlot(_slots[last]);
            _slots.RemoveAt(last);
        }

        if (_slots.Count < maxStack && _placeHolderPrefab == null)
        {
            Debug.LogError($"[{nameof(LightStackMarkerView)}] PlaceHolder 프리팹이 비어있습니다.", this);
            return;
        }

        while (_slots.Count < maxStack)
        {
            _slots.Add(Instantiate(_placeHolderPrefab, transform));
        }

        ResetStack();
    }

    // 현재 스택 수를 반영한다. 최대 스택 수가 바뀌었으면(페이즈 전환 등) PlaceHolder를 다시 배치한다.
    // 칸마다 켜짐·꺼짐이 바뀔 때만 연출이 나온다.
    public void SetStack(int stack, int maxStack)
    {
        if (_slots.Count != maxStack)
        {
            Initialize(maxStack);
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].SetOn(i < stack);
        }
    }

    // 빛 폭발. 켜져 있던 칸을 모두 동시에 터뜨린다. 터진 칸은 꺼진 상태가 되므로 뒤따르는 SetStack(0)에서 감소 연출이 나오지 않는다.
    public void PlayLightBurst()
    {
        foreach (LightStackMarkerSlot slot in _slots)
        {
            slot.Burst();
        }
    }

    // 연출 없이 모든 칸을 끈다. 보스 등록·초기화·페이즈 전환 때 사용한다.
    public void ResetStack()
    {
        foreach (LightStackMarkerSlot slot in _slots)
        {
            slot.Snap(false);
        }
    }

    // Destroy는 프레임 끝에 처리되므로, 그 전까지 레이아웃에 잡히지 않도록 먼저 끄고 떼어낸다.
    private void RemoveSlot(LightStackMarkerSlot slot)
    {
        if (slot == null) return;

        slot.gameObject.SetActive(false);
        slot.transform.SetParent(null, false);
        Destroy(slot.gameObject);
    }
}
