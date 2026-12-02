using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// CanvasGroupFadeTrack에 놓는 클립. 클립 구간 동안 목표 알파를 유지한다.
/// </summary>
public class CanvasGroupFadeClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("클립 구간 동안 유지할 알파. Ease In/Out 동안 0에서 이 값까지 변한다")]
    [Range(0f, 1f)]
    [SerializeField] private float _alpha = 1f;

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        ScriptPlayable<CanvasGroupFadeBehaviour> playable = ScriptPlayable<CanvasGroupFadeBehaviour>.Create(graph);
        playable.GetBehaviour().Alpha = _alpha;
        return playable;
    }
}

/// <summary>클립 하나의 목표 알파를 믹서에 전달한다.</summary>
public class CanvasGroupFadeBehaviour : PlayableBehaviour
{
    public float Alpha { get; set; } = 1f;
}
