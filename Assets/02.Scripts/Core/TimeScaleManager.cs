using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;


// 게임 시간 배율(Time.timeScale)을 바꾸는 유일한 곳. 증강 선택·런 종료 화면의 일시정지, 히트스톱, 슬로모션은 모두 여기에 요청한다.
// 씬에 배치한 인스턴스를 쓰고, 없는 씬에서는 처음 요청이 들어올 때 스스로 만든다(다른 싱글톤과 다른 점).
[DefaultExecutionOrder(-10000)]
public class TimeScaleManager : MonoBehaviourSingleton<TimeScaleManager>
{
    // Unity가 허용하는 Time.timeScale 최대값
    private const float MaxTimeScale = 100f;
    // fixedDeltaTime을 배율에 맞출 때 너무 작은 간격으로 물리가 폭주하지 않게 하는 하한 배율
    private const float MinFixedDeltaScale = 0.05f;

    /// <summary>실제 적용 배율이 바뀔 때마다 새 배율과 함께 불린다.</summary>
    public static event Action<float> ScaleChanged;

    // 게임 종료 중에는 새 오브젝트를 만들면 안 되므로 자동 생성을 막는다.
    private static bool _isQuitting;

    private readonly List<TimeScaleHandle> _handles = new List<TimeScaleHandle>();
    private float _appliedScale = 1f;
    private float _baseFixedDeltaTime = 0.02f;
    private bool _adjustFixedDeltaTime;

    /// <summary>지금 적용 중인 배율.</summary>
    public static float CurrentScale => HasInstance ? Instance._appliedScale : Time.timeScale;

    /// <summary>일시정지 요청이 하나라도 걸려 있는지. (히트스톱 0배는 포함하지 않는다)</summary>
    public static bool IsPaused => HasInstance && Instance.HasActivePause();

    /// <summary>배율이 0이라 게임 시간이 흐르지 않는 상태인지. (일시정지 + 0배 요청 모두 포함)</summary>
    public static bool IsStopped => CurrentScale <= 0f;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        _baseFixedDeltaTime = Time.fixedDeltaTime;
        Apply();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Domain Reload를 끈 에디터에서도 Play마다 처음 상태로 시작한다.
        _isQuitting = false;
        Application.quitting -= OnApplicationQuitting;
        Application.quitting += OnApplicationQuitting;
    }

    private static void OnApplicationQuitting()
    {
        _isQuitting = true;
    }

    protected override void OnDestroy()
    {
        // 요청이 걸린 채 Manager가 사라지면(씬 전환 등) 멈추거나 느려진 배율이 다음 씬에 남지 않게 되돌린다.
        if (Instance == this && !Mathf.Approximately(Time.timeScale, 1f))
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDeltaTime;
        }

        base.OnDestroy();
    }

    // 씬에 Manager를 두지 않은 씬(테스트·UI 씬 등)에서도 요청이 무시되지 않도록, 처음 요청할 때 만든다.
    private static bool EnsureInstance()
    {
        if (HasInstance) return true;
        if (!Application.isPlaying || _isQuitting) return false;

        new GameObject("@TimeScaleManager (Auto)").AddComponent<TimeScaleManager>();
        return HasInstance;
    }

    /// <summary>해제할 때까지 게임 시간을 멈춘다. (증강 선택, 일시정지 메뉴, 런 종료 화면 등)</summary>
    public static TimeScaleHandle Pause(Object owner, string reason)
    {
        return Register(new TimeScaleHandle(reason, owner, isPause: true, duration: -1f, 0f, 0f, null));
    }

    /// <summary>해제할 때까지 scale 배율을 건다. (보스 연출 슬로모션 등 끝나는 시점을 호출자가 정할 때)</summary>
    public static TimeScaleHandle Hold(float scale, Object owner, string reason)
    {
        return Register(new TimeScaleHandle(reason, owner, isPause: false, duration: -1f, scale, scale, null));
    }

    /// <summary>실제 시간 duration초 동안 scale 배율을 걸고 스스로 해제된다. (히트스톱, 짧은 슬로모션)</summary>
    public static TimeScaleHandle HoldFor(float scale, float duration, Object owner, string reason)
    {
        if (!IsValidDuration(duration, reason)) return TimeScaleHandle.CreateInactive(reason);

        return Register(new TimeScaleHandle(reason, owner, isPause: false, duration, scale, scale, null));
    }

    /// <summary>실제 시간 duration초에 걸쳐 from에서 to로 부드럽게 바꾼 뒤 스스로 해제된다. (재개 연출 등)</summary>
    public static TimeScaleHandle Ramp(float from, float to, float duration, Object owner, string reason)
    {
        if (!IsValidDuration(duration, reason)) return TimeScaleHandle.CreateInactive(reason);

        return Register(new TimeScaleHandle(reason, owner, isPause: false, duration, from, to, null));
    }

    /// <summary>
    /// 실제 시간 duration초 동안 곡선대로 배율을 바꾼 뒤 스스로 해제된다.
    /// 곡선의 가로축은 0~1(진행률), 세로축은 배율이다. (들어갔다 나오는 보스 등장 슬로모션 등)
    /// </summary>
    public static TimeScaleHandle Animate(AnimationCurve curve, float duration, Object owner, string reason)
    {
        if (curve == null)
        {
            Debug.LogWarning($"[{nameof(TimeScaleManager)}] '{reason}' 요청의 곡선이 비어 있어 무시합니다.");
            return TimeScaleHandle.CreateInactive(reason);
        }

        if (!IsValidDuration(duration, reason)) return TimeScaleHandle.CreateInactive(reason);

        return Register(new TimeScaleHandle(reason, owner, isPause: false, duration, 1f, 1f, curve));
    }

    /// <summary>요청 하나를 해제한다. 이미 해제됐거나 Manager가 없으면 아무것도 하지 않는다.</summary>
    public static void Release(TimeScaleHandle handle)
    {
        if (handle == null || !handle.IsActive) return;

        handle.IsActive = false;
        if (!HasInstance) return;

        if (Instance._handles.Remove(handle))
        {
            Instance.Apply();
        }
    }

    /// <summary>owner가 건 요청을 모두 해제한다.</summary>
    public static void ReleaseAllOwnedBy(Object owner)
    {
        if (!HasInstance || owner == null) return;

        bool isRemoved = false;
        List<TimeScaleHandle> handles = Instance._handles;
        for (int i = handles.Count - 1; i >= 0; i--)
        {
            if (handles[i].Owner != owner) continue;

            handles[i].IsActive = false;
            handles.RemoveAt(i);
            isRemoved = true;
        }

        if (isRemoved) Instance.Apply();
    }

    /// <summary>모든 요청을 해제해 1배로 되돌린다. 런 종료 후 타이틀 복귀처럼 상태를 통째로 초기화할 때만 쓴다.</summary>
    public static void ReleaseAll()
    {
        if (!HasInstance) return;

        foreach (TimeScaleHandle handle in Instance._handles)
        {
            handle.IsActive = false;
        }

        Instance._handles.Clear();
        Instance.Apply();
    }

    private static TimeScaleHandle Register(TimeScaleHandle handle)
    {
        if (!EnsureInstance())
        {
            Debug.LogWarning($"[{nameof(TimeScaleManager)}] TimeScaleManager를 만들 수 없어(게임 종료 중 등) '{handle.Reason}' 요청을 무시합니다.");
            return handle;
        }

        handle.IsActive = true;
        Instance._handles.Add(handle);
        // 요청한 순간 바로 적용한다. 같은 프레임 뒤에 도는 코드도 바뀐 배율을 본다.
        Instance.Apply();
        return handle;
    }

    private static bool IsValidDuration(float duration, string reason)
    {
        if (duration > 0f) return true;

        Debug.LogWarning($"[{nameof(TimeScaleManager)}] '{reason}' 요청의 시간({duration})이 0 이하라 무시합니다.");
        return false;
    }

    private void Update()
    {
        RestoreIfChangedExternally();
        Tick(Time.unscaledDeltaTime);
    }

    private void Tick(float deltaTime)
    {
        bool isPaused = HasActivePause();
        bool isChanged = false;

        for (int i = _handles.Count - 1; i >= 0; i--)
        {
            TimeScaleHandle handle = _handles[i];

            // owner가 파괴됐으면(씬 전환 포함) 요청도 함께 없앤다.
            if (handle.HasOwner && handle.Owner == null)
            {
                handle.IsActive = false;
                _handles.RemoveAt(i);
                isChanged = true;
                continue;
            }

            // 무기한 요청은 타이머가 없고, 일시정지 중에는 시간이 정해진 요청의 타이머도 멈춘다.
            if (handle.IsInfinite || isPaused) continue;

            handle.Elapsed += deltaTime;
            if (handle.Elapsed >= handle.Duration)
            {
                handle.IsActive = false;
                _handles.RemoveAt(i);
                isChanged = true;
            }
            else if (handle.IsAnimated)
            {
                isChanged = true;
            }
        }

        if (isChanged) Apply();
    }

    // Manager를 거치지 않고 Time.timeScale을 바꾼 코드가 있으면 알리고 되돌린다.
    private void RestoreIfChangedExternally()
    {
        if (Mathf.Approximately(Time.timeScale, _appliedScale)) return;

        Debug.LogWarning($"[{nameof(TimeScaleManager)}] Time.timeScale이 Manager 밖에서 {Time.timeScale}(으)로 바뀌었습니다. " +
                         $"TimeScaleManager에 요청하세요. {_appliedScale}(으)로 되돌립니다.");
        Apply();
    }

    private bool HasActivePause()
    {
        foreach (TimeScaleHandle handle in _handles)
        {
            if (handle.IsPause) return true;
        }

        return false;
    }

    private float ComputeScale()
    {
        if (_handles.Count == 0) return 1f;

        float scale = float.MaxValue;
        foreach (TimeScaleHandle handle in _handles)
        {
            if (handle.IsPause) return 0f;

            scale = Mathf.Min(scale, handle.Evaluate());
        }

        return Mathf.Clamp(scale, 0f, MaxTimeScale);
    }

    private void Apply()
    {
        float scale = ComputeScale();
        bool isChanged = !Mathf.Approximately(scale, _appliedScale);

        _appliedScale = scale;
        Time.timeScale = scale;

        bool isSlowed = scale > 0f && scale < 1f;
        Time.fixedDeltaTime = _adjustFixedDeltaTime && isSlowed
            ? _baseFixedDeltaTime * Mathf.Max(scale, MinFixedDeltaScale)
            : _baseFixedDeltaTime;
    }
}