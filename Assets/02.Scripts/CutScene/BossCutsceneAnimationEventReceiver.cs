using UnityEngine;

/// <summary>
/// 컷신 보스(Animator가 달린 오브젝트)에 붙여, 보스 애니메이션 클립에 박힌 Animation Event를 받는다.
/// 게임 보스용 클립(DeathMotion 등)을 Timeline에서 그대로 쓰면 BossAnimationEventRelay가 없어 "no receiver" 에러가 나므로 이 컴포넌트가 대신 받는다.
/// OnSoundEvent는 DeathImpact(무릎 충격)만 처리한다. 충격음을 SoundManager로 재생하고, 바닥 먼지 이펙트를 한 번 터뜨린다. 나머지 ID는 무시한다.
/// </summary>
public class BossCutsceneAnimationEventReceiver : MonoBehaviour
{
    private const string DeathImpactId = "DeathImpact";

    [Tooltip("ID DeathImpact: DeathMotion 클립의 무릎 충격 사운드 키. 비어 있으면 재생하지 않는다")]
    [SerializeField] private string _deathImpactKey = "Boss_DeathImpact";
    [Tooltip("무릎이 바닥에 닿을 때 한 번 터뜨릴 먼지 이펙트. 씬에 배치하고 Play On Awake는 끈다")]
    [SerializeField] private ParticleSystem _deathImpactDust;

    public void OnSoundEvent(AnimationEvent animationEvent)
    {
        if (animationEvent.stringParameter != DeathImpactId) return;

        PlayDeathImpactDust();

        if (string.IsNullOrEmpty(_deathImpactKey)) return;

        SoundManager.PlaySfx(_deathImpactKey);
    }

    // 처음부터 다시 재생해 한 번만 터지게 한다
    private void PlayDeathImpactDust()
    {
        if (_deathImpactDust == null) return;

        _deathImpactDust.Clear(true);
        _deathImpactDust.Play(true);
    }
}
