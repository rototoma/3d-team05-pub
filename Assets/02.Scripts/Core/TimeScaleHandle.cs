using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// TimeScaleManager에 건 요청 하나. 해제하려면 Release()를 부른다.
/// 시간이 정해진 요청은 끝나면 스스로 해제되며, 해제된 뒤 Release()를 불러도 아무 일도 일어나지 않는다.
/// </summary>
public sealed class TimeScaleHandle
{
    private readonly float _fromScale;
    private readonly float _toScale;
    private readonly AnimationCurve _curve;

    internal TimeScaleHandle(string reason, Object owner, bool isPause, float duration, float fromScale, float toScale,
        AnimationCurve curve)
    {
        Reason = string.IsNullOrEmpty(reason) ? "(이유 없음)" : reason;
        Owner = owner;
        HasOwner = owner != null;
        IsPause = isPause;
        Duration = duration;
        _fromScale = Mathf.Max(0f, fromScale);
        _toScale = Mathf.Max(0f, toScale);
        _curve = curve;
    }

    public string Reason { get; }
    public bool IsPause { get; }
    /// <summary>아직 Manager에 걸려 있는지. 해제됐거나 시간이 끝났으면 false.</summary>
    public bool IsActive { get; internal set; }

    internal Object Owner { get; }
    internal bool HasOwner { get; }
    internal float Duration { get; }
    internal float Elapsed { get; set; }
    internal bool IsInfinite => Duration < 0f;
    internal bool IsAnimated => _curve != null || !Mathf.Approximately(_fromScale, _toScale);

    public void Release()
    {
        TimeScaleManager.Release(this);
    }

    internal static TimeScaleHandle CreateInactive(string reason)
    {
        return new TimeScaleHandle(reason, null, isPause: false, duration: -1f, 1f, 1f, null);
    }

    internal float Evaluate()
    {
        if (IsPause) return 0f;
        if (IsInfinite) return _toScale;

        float t = Mathf.Clamp01(Elapsed / Duration);
        if (_curve != null) return Mathf.Max(0f, _curve.Evaluate(t));

        float eased = t * t * (3f - 2f * t);
        return Mathf.Lerp(_fromScale, _toScale, eased);
    }

    public override string ToString()
    {
        string scale = IsPause ? "정지" : $"x{Evaluate():0.###}";
        string time = IsInfinite ? "해제 시까지" : $"{Elapsed:0.00}/{Duration:0.00}s";
        string owner = HasOwner ? (Owner != null ? Owner.name : "(파괴됨)") : "-";
        return $"{Reason} | {scale} | {time} | owner: {owner}";
    }
}
