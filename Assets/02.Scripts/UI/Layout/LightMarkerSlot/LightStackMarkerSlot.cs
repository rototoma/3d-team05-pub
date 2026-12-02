using System.Collections.Generic;
using UnityEngine;

// 빛 스택 마커 한 칸. 켜짐·꺼짐 상태를 들고, 상태가 바뀌면 같은 오브젝트에 붙은 연출(LightMarkerFX)을 모두 부른다.
// - 켜짐: 아이콘이 튀며 번쩍이고, 부드러운 빛이 한 번 퍼져 나가며 사라지고, 작은 불꽃이 튄다.
//   켜져 있는 동안 뒤쪽에 노란 빛이 머물며 크기가 천천히 커졌다 작아지고, 주변에 작은 빛 알갱이가 계속 나타났다 사라진다.
// - 꺼짐(시간 경과 감소): 아이콘이 작아지며 사라졌다가 빈 칸으로 돌아오고, 노란 빛이 꺼지며 빛 알갱이가 더 나오지 않는다.
// - 폭발(빛 폭발): 수정이 조각나 회전하며 사방으로 흩어지고, 크게 번쩍이며 불꽃이 더 많이 튄다. 끝나면 꺼진 상태다.
// 연출을 빼거나 더하려면 해당 LightMarkerFX 컴포넌트를 지우거나 붙인다.
public class LightStackMarkerSlot : MonoBehaviour
{
    private readonly List<LightMarkerFX> _effects = new List<LightMarkerFX>();
    private bool _isOn;

    // 에디터에서 스크립트를 다시 불러올 때 목록은 비워지므로 이 표시도 함께 초기화되게 한다.
    [System.NonSerialized] private bool _initialized;

    private void Awake()
    {
        Initialize();
    }

    // 켜짐·꺼짐을 바꾼다. 상태가 바뀔 때만 연출이 나온다.
    public void SetOn(bool on)
    {
        Initialize();
        if (_isOn == on) return;

        _isOn = on;

        foreach (LightMarkerFX effect in _effects)
        {
            if (on)
            {
                effect.PlayOn();
            }
            else
            {
                effect.PlayOff();
            }
        }
    }

    // 연출 없이 바로 맞춘다. 켜짐이면 노란 빛과 빛 알갱이만 이어진다.
    public void Snap(bool on)
    {
        Initialize();
        _isOn = on;

        foreach (LightMarkerFX effect in _effects)
        {
            effect.Snap(on);
        }
    }

    // 빛 폭발. 켜져 있을 때만 터진다. 수정이 조각나 사방으로 흩어지고, 잠시 뒤 빈 칸이 다시 나타난다.
    public void Burst()
    {
        Initialize();
        if (!_isOn) return;

        _isOn = false;

        foreach (LightMarkerFX effect in _effects)
        {
            effect.PlayBurst();
        }
    }

    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        GetComponents(_effects);
    }
}
