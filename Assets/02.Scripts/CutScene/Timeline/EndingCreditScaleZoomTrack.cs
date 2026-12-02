using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// 대상 Transform의 배율을 Timeline 클립으로 천천히 바꾸는 트랙(줌 인·아웃 연출).
/// 클립이 있는 동안은 클립의 시작→끝 배율을 따르고, 클립 밖에서는 배율을 건드리지 않는다.
/// </summary>
[TrackColor(0.55f, 0.75f, 0.95f)]
[TrackBindingType(typeof(Transform))]
[TrackClipType(typeof(EndingCreditScaleZoomClip))]
public class EndingCreditScaleZoomTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<EndingCreditScaleZoomMixer>.Create(graph, inputCount);
    }

    // 에디터에서 스크럽한 뒤 미리보기를 끄면 배율을 원래 값으로 되돌리도록 등록한다.
    public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
    {
        if (director.GetGenericBinding(this) is Transform target)
        {
            driver.AddFromName<Transform>(target.gameObject, "m_LocalScale.x");
            driver.AddFromName<Transform>(target.gameObject, "m_LocalScale.y");
            driver.AddFromName<Transform>(target.gameObject, "m_LocalScale.z");
        }

        base.GatherProperties(director, driver);
    }
}
