using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 같은 오브젝트의 Volume weight를 평소에는 0으로 두고, Activate로 요청한 시간 동안만 1로 올린다(보간 없음).
/// 타이머가 돌고 있을 때 다시 호출하면 남은 시간과 비교하지 않고 새 시간으로 덮어쓴다(더 짧아도 교체).
/// 타이머는 unscaled 시간으로 줄어들어 히트스톱 등 timeScale 변화의 영향을 받지 않는다.
/// CameraController가 흔들림을 요청받을 때 함께 호출한다.
/// </summary>
[RequireComponent(typeof(Volume))]
public class VFXVolumeController : MonoBehaviour
{
    private Volume _volume;
    private float _remainingTime;

    private void Awake()
    {
        _volume = GetComponent<Volume>();
        _volume.weight = 0f;

        // 타이머가 돌 때만 Update가 돌도록 처음에는 꺼 둔다
        enabled = false;
    }

    private void Update()
    {
        _remainingTime -= Time.unscaledDeltaTime;
        if (_remainingTime > 0f) return;

        // OnDisable에서 weight를 0으로 내리고 남은 시간을 0으로 맞춘다
        enabled = false;
    }

    private void OnDisable()
    {
        _remainingTime = 0f;

        if (_volume != null)
        {
            _volume.weight = 0f;
        }
    }

    /// <summary>
    /// Volume weight를 duration초 동안 1로 둔다. 이미 켜져 있으면 남은 시간을 duration으로 덮어쓴다.
    /// </summary>
    /// <param name="duration">Volume을 켜 둘 시간(초, unscaled). 0 이하이면 무시한다</param>
    public void Activate(float duration)
    {
        if (duration <= 0f) return;
        // 꺼진 오브젝트에서는 Update가 돌지 않아 weight가 1로 남으므로 무시한다
        if (!gameObject.activeInHierarchy) return;

        _remainingTime = duration;
        enabled = true;
        _volume.weight = 1f;
    }
}
