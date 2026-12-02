using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// EndingCreditScaleZoomTrack의 믹서. 활성 클립들의 배율을 가중 평균해 대상의 X·Y 배율에 넣는다.
/// 활성 클립이 없으면 배율을 건드리지 않는다.
/// </summary>
public class EndingCreditScaleZoomMixer : PlayableBehaviour
{
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (playerData is not Transform target) return;

        float totalWeight = 0f;
        float weightedScale = 0f;
        int inputCount = playable.GetInputCount();
        for (int i = 0; i < inputCount; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= 0f) continue;

            ScriptPlayable<EndingCreditScaleZoomBehaviour> input = (ScriptPlayable<EndingCreditScaleZoomBehaviour>)playable.GetInput(i);
            weightedScale += weight * input.GetBehaviour().Evaluate(input);
            totalWeight += weight;
        }

        if (totalWeight <= 0f) return;

        float scale = weightedScale / totalWeight;
        target.localScale = new Vector3(scale, scale, target.localScale.z);
    }
}
