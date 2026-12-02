using DG.Tweening;
using UnityEngine;

// 빛 스택 마커 한 칸의 연출 하나. LightStackMarkerSlot이 같은 오브젝트에 붙은 연출을 모두 찾아 상태가 바뀔 때마다 호출한다.
// 증강 선택처럼 게임이 멈춘 동안에도 연출이 끝나도록 실제 시간(unscaled)을 쓴다.
public abstract class LightMarkerFX : MonoBehaviour
{
    // 꺼진 칸이 켜질 때
    public abstract void PlayOn();

    // 켜진 칸이 시간 경과로 꺼질 때
    public abstract void PlayOff();

    // 켜진 칸이 빛 폭발로 터질 때. 끝나면 꺼진 상태다.
    public abstract void PlayBurst();

    // 연출 없이 바로 맞춘다. 켜짐이면 계속 도는 연출만 이어진다.
    public abstract void Snap(bool on);

    // 진행 중인 연출을 멈추고 크기·투명도를 쉬는 상태로 돌린다.
    public abstract void Kill();

    // 연출용으로 만든 오브젝트를 잊는다. 에디터 미리보기가 끝나고 그 오브젝트들을 지운 뒤 부른다.
    public virtual void ForgetCreatedObjects() { }

    // 실제 시간으로 돌고, 오브젝트가 꺼지면 멈췄다가 켜지면 이어진다.
    protected T Prepare<T>(T tween) where T : Tween
    {
        return tween
            .SetUpdate(true)
            .SetLink(gameObject, LinkBehaviour.PauseOnDisablePlayOnEnable);
    }

    // 실행 중에는 Destroy, 에디터 미리보기에서는 DestroyImmediate를 쓴다.
    protected static void DestroyCreated(Object target)
    {
        if (target == null) return;

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
