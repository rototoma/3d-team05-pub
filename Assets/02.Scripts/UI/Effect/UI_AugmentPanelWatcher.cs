using System;
using UnityEngine;

// 증강 보드가 켜지고 꺼지는 순간을 알린다. UI_AugmentBoardFX가 보드 오브젝트에 런타임에 붙인다.
// 보드를 끄고 켜는 코드(AugmentationManager, UI_AugmentationPanel)를 고치지 않고 연출을 덧붙이기 위한 것이다.
public class UI_AugmentPanelWatcher : MonoBehaviour
{
    public event Action Enabled;
    public event Action Disabled;

    private void OnEnable()
    {
        Enabled?.Invoke();
    }

    private void OnDisable()
    {
        Disabled?.Invoke();
    }
}
