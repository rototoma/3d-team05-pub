using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// CanvasGroupFadeTrack의 믹서. 클립 가중치(Ease 포함) × 클립 알파를 더해 CanvasGroup.alpha에 넣는다.
/// 활성 클립이 없으면 0이 된다.
/// </summary>
public class CanvasGroupFadeMixer : PlayableBehaviour
{
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (playerData is not CanvasGroup group) return;

        float alpha = 0f;
        int inputCount = playable.GetInputCount();
        for (int i = 0; i < inputCount; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= 0f) continue;

            ScriptPlayable<CanvasGroupFadeBehaviour> input = (ScriptPlayable<CanvasGroupFadeBehaviour>)playable.GetInput(i);
            alpha += weight * input.GetBehaviour().Alpha;
        }

        group.alpha = Mathf.Clamp01(alpha);
    }
}
