using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Walk·Run 클립의 Animation Event(OnFootstep)를 받아 발소리를 낸다. Animator와 같은 오브젝트(Player 루트)에 붙인다.
/// 씬마다 바닥이 다르면 씬에 놓인 Player의 Footstep Key만 바꾼다.
///
/// Walk·Run은 8방향 블렌드 트리라 여러 클립이 섞이면 이벤트가 클립마다 한 번씩 들어온다.
/// 가장 비중이 큰 클립의 이벤트만 쓰고, 상태 전환 중 겹치는 이벤트는 최소 간격으로 거른다.
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerFootstep : MonoBehaviour
{
    private const int BaseLayer = 0;
    // Run 한 걸음(약 0.3초)보다 충분히 짧게 잡는다.
    private const float MinStepInterval = 0.12f;

    [Tooltip("발걸음마다 재생할 효과음 키(SoundLibrarySO). 비우면 소리를 내지 않는다.")]
    [SerializeField] private string _footstepKey;

    private readonly List<AnimatorClipInfo> _clipInfos = new List<AnimatorClipInfo>();
    private Animator _animator;
    private float _lastStepTime = float.NegativeInfinity;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    /// <summary>Walk·Run 클립의 Animation Event에서 호출된다.</summary>
    public void OnFootstep(AnimationEvent animationEvent)
    {
        if (string.IsNullOrEmpty(_footstepKey)) return;
        if (!IsHeaviestClip(animationEvent.animatorClipInfo.clip)) return;
        if (Time.time - _lastStepTime < MinStepInterval) return;

        _lastStepTime = Time.time;
        SoundManager.PlaySfx(_footstepKey);
    }

    // 현재 상태(전환 중이면 다음 상태 포함)의 블렌드 트리에서 이 클립이 가장 비중이 큰지 확인한다.
    private bool IsHeaviestClip(AnimationClip clip)
    {
        _animator.GetCurrentAnimatorClipInfo(BaseLayer, _clipInfos);
        if (TryFindHeaviest(clip, out bool isHeaviest)) return isHeaviest;

        _animator.GetNextAnimatorClipInfo(BaseLayer, _clipInfos);
        return TryFindHeaviest(clip, out isHeaviest) && isHeaviest;
    }

    // _clipInfos에 clip이 있으면 true를 돌려주고, 그중 가장 비중이 큰지를 isHeaviest로 알려준다.
    private bool TryFindHeaviest(AnimationClip clip, out bool isHeaviest)
    {
        bool contains = false;
        AnimationClip heaviest = null;
        float maxWeight = -1f;

        foreach (AnimatorClipInfo info in _clipInfos)
        {
            if (info.clip == clip)
            {
                contains = true;
            }

            if (info.weight > maxWeight)
            {
                maxWeight = info.weight;
                heaviest = info.clip;
            }
        }

        isHeaviest = heaviest == clip;
        return contains;
    }
}
