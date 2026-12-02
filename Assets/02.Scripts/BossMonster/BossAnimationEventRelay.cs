using System;
using UnityEngine;

/// <summary>
/// Animation Event는 Animator가 붙은 오브젝트의 컴포넌트에서만 호출되므로,
/// 자식 모델(Animator)에 붙여 보스 루트의 BossCombatModule로 전달한다.
/// 메서드 이름은 클립 이벤트의 Function 이름과 정확히 같아야 한다.
/// 패턴은 nameof(OnTelegraph) 등으로 클립 이벤트 시간을 읽으므로, 이름을 바꾸면 클립 이벤트도 함께 바꿔야 한다.
/// 연출(VFX 등) 타이밍은 OnFeedbackEvent 하나로 받고, 이벤트의 String 파라미터를 키로 써서 FeedbackEventRaised를 구독한 연출 컴포넌트가 구분한다.
/// </summary>
public class BossAnimationEventRelay : MonoBehaviour
{
    [SerializeField] private BossController _boss;

    /// <summary>
    /// 클립의 OnFeedbackEvent 이벤트가 호출되면 발생한다. 연출 컴포넌트가 animationEvent.stringParameter로 자기 이벤트인지 확인한다.
    /// </summary>
    public event Action<AnimationEvent> FeedbackEventRaised;

    /// <summary>
    /// 클립의 OnSoundEvent 이벤트가 호출되면 발생한다. String 파라미터가 사운드 ID다 (BossSoundModule이 키로 바꿔 재생).
    /// 사망 클립의 소리도 내야 하므로 사망 뒤에도 전달한다. 사망 뒤 어떤 소리를 낼지는 구독하는 쪽이 거른다.
    /// </summary>
    public event Action<AnimationEvent> SoundEventRaised;

    private void Awake()
    {
        if (_boss == null)
        {
            _boss = GetComponentInParent<BossController>();
        }

        if (_boss == null)
        {
            Debug.LogError($"[{nameof(BossAnimationEventRelay)}] 부모에서 BossController를 찾을 수 없습니다.", this);
            enabled = false;
        }
    }

    // AnimationEvent를 통째로 받아야 이벤트를 보낸 클립(animatorClipInfo)을 패턴이 확인할 수 있다.
    // 타 번호는 이벤트의 Int 파라미터로 넣는다.
    public void OnTelegraph(AnimationEvent animationEvent)
    {
        if (!CanRelay()) return;
        _boss.Combat.OnAnimTelegraph(animationEvent);
    }

    public void OnHit(AnimationEvent animationEvent)
    {
        if (!CanRelay()) return;
        _boss.Combat.OnAnimHit(animationEvent);
    }

    public void OnPatternEnd(AnimationEvent animationEvent)
    {
        if (!CanRelay()) return;
        _boss.Combat.OnAnimPatternEnd(animationEvent);
    }

    // 페이즈 전환 포효 중 다음 페이즈 속성으로 바뀌는 시점 (모은 힘을 터뜨리는 순간)
    public void OnPhaseShift(AnimationEvent animationEvent)
    {
        if (!enabled || _boss == null || _boss.Status.IsDead) return;
        _boss.PhaseControl.ApplyNextPhaseAttribute();
    }

    // 연출 타이밍 이벤트. 키는 이벤트의 String 파라미터에 넣는다
    public void OnFeedbackEvent(AnimationEvent animationEvent)
    {
        if (!enabled || _boss == null || _boss.Status.IsDead) return;
        FeedbackEventRaised?.Invoke(animationEvent);
    }

    // 사운드 타이밍 이벤트. 사운드 ID는 이벤트의 String 파라미터에 넣는다
    public void OnSoundEvent(AnimationEvent animationEvent)
    {
        if (!enabled || _boss == null) return;
        SoundEventRaised?.Invoke(animationEvent);
    }

    // Animation Event는 컴포넌트가 비활성이어도 호출되므로 직접 확인한다
    private bool CanRelay()
    {
        // 사망 후 재생 중이던 공격 애니메이션의 이벤트로 피해가 들어가지 않도록 막는다
        return enabled && _boss != null && _boss.Combat != null && !_boss.Status.IsDead;
    }
}
