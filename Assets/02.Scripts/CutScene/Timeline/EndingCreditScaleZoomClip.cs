using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// EndingCreditScaleZoomTrack에 놓는 클립. 클립 구간 동안 배율을 시작 값에서 끝 값까지 일정한 속도로 바꾼다.
/// 엔딩 크레딧 사진처럼 천천히 확대되는 연출에 쓴다.
/// </summary>
public class EndingCreditScaleZoomClip : PlayableAsset, ITimelineClipAsset
{
    // 사진은 마스크를 꽉 채우도록 맞춰져 있어서 1보다 작아지면 가장자리가 드러난다.
    private const float MinScale = 1f;

    [Tooltip("클립 시작 시점의 배율")]
    [Min(MinScale)]
    [SerializeField] private float _startScale = 1f;
    [Tooltip("클립 끝 시점의 배율")]
    [Min(MinScale)]
    [SerializeField] private float _endScale = 1.08f;

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        ScriptPlayable<EndingCreditScaleZoomBehaviour> playable = ScriptPlayable<EndingCreditScaleZoomBehaviour>.Create(graph);
        EndingCreditScaleZoomBehaviour behaviour = playable.GetBehaviour();
        behaviour.StartScale = Mathf.Max(MinScale, _startScale);
        behaviour.EndScale = Mathf.Max(MinScale, _endScale);
        return playable;
    }
}

/// <summary>클립 하나의 시작·끝 배율을 믹서에 전달한다.</summary>
public class EndingCreditScaleZoomBehaviour : PlayableBehaviour
{
    public float StartScale { get; set; } = 1f;
    public float EndScale { get; set; } = 1f;

    /// <summary>클립 안에서의 진행도(0~1)에 맞는 배율.</summary>
    public float Evaluate(Playable playable)
    {
        double duration = playable.GetDuration();
        float t = duration > 0d ? Mathf.Clamp01((float)(playable.GetTime() / duration)) : 1f;
        return Mathf.Lerp(StartScale, EndScale, t);
    }
}
