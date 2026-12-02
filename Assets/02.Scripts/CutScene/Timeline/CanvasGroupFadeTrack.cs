using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// CanvasGroup의 alpha를 Timeline 클립으로 조절하는 트랙.
/// 클립이 있는 동안은 클립의 알파(기본 1), 클립 밖에서는 0이 된다.
/// 클립의 Ease In / Ease Out 길이가 그대로 페이드 인·아웃 시간이 된다.
/// </summary>
[TrackColor(0.95f, 0.82f, 0.45f)]
[TrackBindingType(typeof(CanvasGroup))]
[TrackClipType(typeof(CanvasGroupFadeClip))]
public class CanvasGroupFadeTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<CanvasGroupFadeMixer>.Create(graph, inputCount);
    }

    // 에디터에서 스크럽한 뒤 미리보기를 끄면 alpha를 원래 값으로 되돌리도록 등록한다.
    public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
    {
        if (director.GetGenericBinding(this) is CanvasGroup group)
        {
            driver.AddFromName<CanvasGroup>(group.gameObject, "m_Alpha");
        }

        base.GatherProperties(director, driver);
    }
}
